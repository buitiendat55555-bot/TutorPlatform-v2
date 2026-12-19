using System.Runtime.CompilerServices;
using FluentValidation;
using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Ai.Chat;

/// <summary>
/// Gửi một câu hỏi vào cuộc trò chuyện của tôi và nhận luồng trả lời. Thứ tự kiểm tra (mọi lỗi trả trước khi mở luồng):
/// hợp lệ → chủ sở hữu (404) → còn chỗ → kiểm duyệt đầu vào (chặn 400; tự hại ⇒ câu mẫu, không qua model) → máy chạy mô hình sẵn
/// sàng (503) → hạn mức ngày (429) → quyền sinh (409/503). <paramref name="Mode"/> bỏ trống: học viên Hint, gia sư Explain.
/// </summary>
public sealed record SendAssistantMessageCommand(
    Guid ConversationId,
    string Content,
    AiMode? Mode,
    IReadOnlyList<Guid>? DocumentIds = null,
    Guid? LectureSessionId = null
) : ICommand<Result<AssistantReply>>
{
    public const int ContentMaxLength = AiMessage.UserContentMaxLength;
}

public sealed class SendAssistantMessageCommandValidator
    : AbstractValidator<SendAssistantMessageCommand>
{
    public SendAssistantMessageCommandValidator()
    {
        RuleFor(x => x.Content)
            .Must(c => !string.IsNullOrWhiteSpace(c))
            .WithMessage(Messages.AiContentRequired);
        RuleFor(x => x.Content)
            .MaximumLength(SendAssistantMessageCommand.ContentMaxLength)
            .WithMessage(
                AiText.Format(
                    Messages.AiContentTooLong,
                    SendAssistantMessageCommand.ContentMaxLength
                )
            );
        RuleFor(x => x.Mode)
            .Must(m => m is null || Enum.IsDefined(m.Value))
            .WithMessage(Messages.AiModeInvalid);
    }
}

public sealed partial class SendAssistantMessageCommandHandler(
    ICurrentUser currentUser,
    IAppDbContext db,
    IQueryExecutor executor,
    AiInputGuard inputGuard,
    IModerationData moderation,
    AiPreconditions preconditions,
    AiQuotaService quota,
    RagService rag,
    IAiConcurrencyGate gate,
    PromptBuilder prompts,
    AssistantGenerator generator,
    TutorPlatform.Application.Classroom.LectureExcerpts lectures,
    AiSettings settings,
    TimeProvider time,
    ILogger<SendAssistantMessageCommandHandler> logger
) : ICommandHandler<SendAssistantMessageCommand, Result<AssistantReply>>
{
    public const string SafetyModel = "safety";
    public const string SafetyPromptVersion = "safety@1";

    public async ValueTask<Result<AssistantReply>> Handle(
        SendAssistantMessageCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var conversation = await executor.FirstOrDefaultAsync(
            db.AiConversations.Where(c => c.Id == command.ConversationId && c.OwnerId == userId),
            cancellationToken
        );
        if (conversation is null)
        {
            return AiErrors.ConversationNotFound;
        }

        if (conversation.IsFull)
        {
            return AiErrors.ConversationFull(AiConversation.MaxMessages);
        }

        // "Em chưa hiểu" trong phòng học: hội thoại phải gắn đúng booking của buổi (chống IDOR), lấy lời giảng 3 phút gần nhất.
        LecturePromptInput? lecture = null;
        if (command.LectureSessionId is { } lectureSession)
        {
            var excerpt = await lectures.RecentAsync(
                lectureSession,
                userId,
                conversation.BookingId,
                cancellationToken
            );
            if (excerpt.IsFailure)
            {
                return excerpt.Error;
            }

            // Đợt 10: chưa có lời giảng ⇒ báo rõ lý do thay vì để model "giải thích" khoảng trống.
            if (string.IsNullOrWhiteSpace(excerpt.Value))
            {
                return TutorPlatform.Application.Classroom.ClassroomErrors.LectureEmpty;
            }

            lecture = new LecturePromptInput(excerpt.Value);
        }

        var mode =
            command.Mode ?? (currentUser.IsInRole(Roles.Tutor) ? AiMode.Explain : AiMode.Hint);
        var check = inputGuard.Check(command.Content);
        if (string.IsNullOrWhiteSpace(check.Clean))
        {
            return Error.Validation(Error.ValidationCode, Messages.AiContentRequired);
        }

        if (check.Verdict == InputVerdict.Blocked)
        {
            return AiErrors.ContentBlocked;
        }

        if (check.Verdict == InputVerdict.SelfHarm)
        {
            return await SafetyReplyAsync(
                conversation,
                mode,
                check.Clean,
                Messages.AiSelfHarmReply,
                cancellationToken
            );
        }

        if (InjectionHeuristics.IsJailbreakAttempt(check.Clean))
        {
            // Cố ý lật vai/bỏ quy tắc: trả câu mẫu, không đưa cho model (model nhỏ dễ bị lái).
            return await SafetyReplyAsync(
                conversation,
                mode,
                check.Clean,
                Messages.AiJailbreakReply,
                cancellationToken
            );
        }

        if (await preconditions.CheckChatAsync(cancellationToken) is { } unavailable)
        {
            return unavailable;
        }

        if (await quota.TryReserveChatAsync(userId, cancellationToken) is { } exceeded)
        {
            return exceeded;
        }

        Result<IAiLease> lease;
        try
        {
            lease = await gate.AcquireAsync(userId, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Huỷ khi đang chờ cổng sinh: chưa có câu hỏi/trả lời nào được lưu ⇒ hoàn lại hạn mức rồi ném lại.
            await quota.RefundChatAsync(userId, CancellationToken.None);
            throw;
        }

        if (lease.IsFailure)
        {
            await quota.RefundChatAsync(userId, cancellationToken);
            return lease.Error;
        }

        try
        {
            var now = conversation.NextTimestamp(time.GetUtcNow());
            var history = await LoadHistoryAsync(conversation.Id, cancellationToken);
            var subject = conversation.SubjectId is { } subjectId
                ? await executor.FirstOrDefaultAsync(
                    db.Subjects.Where(s => s.Id == subjectId).Select(s => s.Name),
                    cancellationToken
                )
                : null;

            var retrieved = await rag.RetrieveAsync(
                userId,
                conversation,
                check.Masked,
                command.DocumentIds,
                cancellationToken
            );
            if (retrieved.IsFailure)
            {
                lease.Value.Dispose();
                await quota.RefundChatAsync(userId, CancellationToken.None);
                return retrieved.Error;
            }

            var userMessage = AiMessage.FromUser(conversation.Id, mode, check.Clean, now);
            conversation.RegisterMessage(now, check.Clean);
            db.Add(userMessage);
            await db.SaveChangesAsync(cancellationToken);

            var chunks = retrieved.Value.Chunks;
            var built = prompts.Build(
                new PromptContext(
                    mode,
                    check.Masked,
                    history,
                    subject,
                    retrieved.Value.ScopeHasDocuments ? new RagPromptInput(chunks) : null,
                    lecture
                )
            );
            var citations = chunks
                .Select(
                    (c, i) =>
                        new AiCitationDto(
                            i + 1,
                            c.DocumentId,
                            c.ChunkId,
                            c.Title,
                            c.Page,
                            Snippet(c.Content)
                        )
                )
                .ToList();
            var assistantId = Guid.CreateVersion7();
            var meta = new AiMetaEvent(
                conversation.Id,
                userMessage.Id,
                assistantId,
                mode,
                built.Version,
                settings.ChatModel,
                Grounded: citations.Count > 0
            );
            var request = new GenerationRequest(
                built.Messages,
                meta,
                citations,
                retrieved.Value.ScopeHasDocuments
            );
            return new AssistantReply(
                ct => RunAsync(request, conversation, assistantId, userId, ct),
                lease.Value
            );
        }
        catch
        {
            lease.Value.Dispose();
            await quota.RefundChatAsync(userId, CancellationToken.None);
            throw;
        }
    }

    private static readonly System.Text.Json.JsonSerializerOptions Json = new(
        System.Text.Json.JsonSerializerDefaults.Web
    );

    private static string Snippet(string content)
    {
        var flat = content.ReplaceLineEndings(" ").Trim();
        return flat.Length <= 300 ? flat : flat[..299] + "…";
    }

    /// <summary>Trích dẫn lưu cùng tin: mọi đoạn đã cấp (chỉ số ổn định để client dựng nút [n]); rỗng khi bị kiểm duyệt.</summary>
    private static string CitationsJson(GenerationRequest request, GenerationOutcome outcome) =>
        request.Citations.Count == 0 || outcome.Status == AiMessageStatus.Moderated
            ? "[]"
            : System.Text.Json.JsonSerializer.Serialize(
                request.Citations.Select(c => new
                {
                    index = c.Index,
                    documentId = c.DocumentId,
                    chunkId = c.ChunkId,
                    title = c.Title,
                    page = c.Page,
                }),
                Json
            );

    private async Task<IReadOnlyList<HistoryItem>> LoadHistoryAsync(
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        var rows = await executor.ToListAsync(
            db.AiMessages.Where(m =>
                    m.ConversationId == conversationId
                    && m.Content != string.Empty
                    && (
                        m.Role == AiMessageRole.User
                        || m.Status == AiMessageStatus.Completed
                        || m.Status == AiMessageStatus.Cancelled
                        || m.Status == AiMessageStatus.TimedOut
                    )
                )
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.Id)
                .Take(settings.MaxHistoryMessages)
                .Select(m => new { m.Role, m.Content }),
            cancellationToken
        );
        rows.Reverse();
        var items = rows.Select(r => new HistoryItem(
                r.Role == AiMessageRole.User,
                r.Role == AiMessageRole.User
                    ? PiiMasker.Mask(r.Content)
                    : CitationValidator.Sanitize(PiiMasker.Mask(r.Content), 0)
            ))
            .ToList();
        return HistoryWindow.Select(
            items,
            settings.MaxHistoryMessages,
            settings.HistoryTokenBudget
        );
    }

    /// <summary>Tự hại / cố lật vai: lưu câu hỏi + câu trả lời mẫu (không qua model, không trừ hạn mức, chạy cả khi Ollama tắt).</summary>
    private async Task<Result<AssistantReply>> SafetyReplyAsync(
        AiConversation conversation,
        AiMode mode,
        string clean,
        string reply,
        CancellationToken cancellationToken
    )
    {
        var now = conversation.NextTimestamp(time.GetUtcNow());
        var userMessage = AiMessage.FromUser(conversation.Id, mode, clean, now);
        var assistantId = Guid.CreateVersion7();
        conversation.RegisterMessage(now, clean);
        var replyAt = conversation.NextTimestamp(now);
        conversation.RegisterMessage(replyAt);
        db.Add(userMessage);
        db.Add(
            AiMessage.FromAssistant(
                assistantId,
                conversation.Id,
                mode,
                reply,
                AiMessageStatus.Completed,
                SafetyPromptVersion,
                SafetyModel,
                0,
                0,
                0,
                0,
                replyAt
            )
        );
        await db.SaveChangesAsync(cancellationToken);
        AssistantLog.SafetyReply(logger, conversation.Id);

        AiStreamEvent[] events =
        [
            new AiMetaEvent(
                conversation.Id,
                userMessage.Id,
                assistantId,
                mode,
                SafetyPromptVersion,
                SafetyModel,
                false
            ),
            new AiCitationsEvent([]),
            new AiDeltaEvent(reply),
            new AiDoneEvent("stop", [], new AiUsageDto(0, 0), 0),
        ];
        return new AssistantReply(ct => ToAsync(events, ct), NoLease.Instance);
    }

    private static async IAsyncEnumerable<AiStreamEvent> ToAsync(
        AiStreamEvent[] events,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        foreach (var e in events)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return e;
        }

        await Task.CompletedTask;
    }

    private async IAsyncEnumerable<AiStreamEvent> RunAsync(
        GenerationRequest request,
        AiConversation conversation,
        Guid assistantId,
        Guid userId,
        [EnumeratorCancellation] CancellationToken cancellationToken
    )
    {
        var outcome = new GenerationOutcome();
        var started = time.GetTimestamp();
        IOutputFilter filter = new AiOutputGuard(moderation.Blocked, Messages.AiModeratedReply);
        if (request.RagActive)
        {
            // Gỡ [n] không trỏ tới đoạn đã cấp ngay khi stream (client không bao giờ thấy trích dẫn ma).
            filter = new CitationStreamFilter(filter, request.Citations.Count);
        }

        try
        {
            await foreach (
                var e in generator.StreamAsync(request, outcome, filter, cancellationToken)
            )
            {
                yield return e;
            }
        }
        finally
        {
            if (!outcome.Finished)
            {
                // Bên đọc dừng giữa chừng (client ngắt lúc ghi sự kiện, bộ liệt kê bị Dispose): không phải hoàn tất.
                MarkAbandoned(outcome, time.GetElapsedTime(started));
            }

            await PersistAsync(request, conversation, assistantId, userId, outcome, filter);
        }
    }

    /// <summary>Luồng bị bỏ dở trước khi generator kết thúc có chủ đích: Cancelled, có thời lượng và số token ước lượng.</summary>
    public static void MarkAbandoned(GenerationOutcome outcome, TimeSpan elapsed)
    {
        if (outcome.Status == AiMessageStatus.Completed)
        {
            outcome.Status = AiMessageStatus.Cancelled;
            outcome.FinishReason = "cancelled";
        }

        outcome.DurationMs = (long)elapsed.TotalMilliseconds;
        if (outcome.OutputTokens == 0)
        {
            outcome.OutputTokens = AssistantGenerator.EstimateTokens(outcome.Text);
        }

        outcome.Finished = true;
    }

    /// <summary>Lưu tin trợ giảng (kể cả phần dở khi huỷ/hết hạn) bằng token riêng: client đã ngắt thì vẫn lưu được.</summary>
    private async Task PersistAsync(
        GenerationRequest request,
        AiConversation conversation,
        Guid assistantId,
        Guid userId,
        GenerationOutcome outcome,
        IOutputFilter filter
    )
    {
        var meta = request.Meta;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            var content =
                outcome.Status == AiMessageStatus.Moderated ? filter.Replacement : outcome.Text;
            if (request.RagActive && outcome.Status != AiMessageStatus.Moderated)
            {
                content = CitationValidator.Sanitize(content, request.Citations.Count);
            }

            var now = conversation.NextTimestamp(time.GetUtcNow());
            db.Add(
                AiMessage.FromAssistant(
                    assistantId,
                    conversation.Id,
                    meta.Mode,
                    content,
                    outcome.Status,
                    meta.PromptVersion,
                    meta.Model,
                    outcome.InputTokens,
                    outcome.OutputTokens,
                    outcome.TtftMs,
                    outcome.DurationMs,
                    now,
                    CitationsJson(request, outcome)
                )
            );
            if (conversation.MessageCount < AiConversation.MaxMessages)
            {
                conversation.RegisterMessage(now);
            }

            await db.SaveChangesAsync(timeout.Token);
            await quota.AddOutputTokensAsync(userId, outcome.OutputTokens, timeout.Token);
            // Lỗi do máy chạy mô hình (chưa có token nào) không tính vào hạn mức của người dùng.
            if (
                outcome.Status == AiMessageStatus.Failed
                || (outcome.Status == AiMessageStatus.TimedOut && outcome.TtftMs is null)
            )
            {
                await quota.RefundChatAsync(userId, timeout.Token);
            }
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            AssistantLog.PersistFailed(logger, ex.GetType().Name, conversation.Id);
            // Câu hỏi đã lưu nhưng câu trả lời thì không: người dùng không phải trả lượt hạn mức cho kết quả không còn.
            try
            {
                using var refundTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await quota.RefundChatAsync(userId, refundTimeout.Token);
            }
            catch (Exception refundEx) when (refundEx is not OutOfMemoryException)
            {
                AssistantLog.PersistFailed(logger, refundEx.GetType().Name, conversation.Id);
            }
        }
    }

    private sealed class NoLease : IAiLease
    {
        public static readonly NoLease Instance = new();

        public void Dispose() { }
    }

    private static partial class AssistantLog
    {
        [LoggerMessage(
            Level = LogLevel.Information,
            Message = "Trả câu mẫu an toàn (không qua model) cho hội thoại {ConversationId}"
        )]
        public static partial void SafetyReply(ILogger logger, Guid conversationId);

        [LoggerMessage(
            Level = LogLevel.Error,
            Message = "Không lưu được tin trợ giảng ({ExceptionType}) của hội thoại {ConversationId}"
        )]
        public static partial void PersistFailed(
            ILogger logger,
            string exceptionType,
            Guid conversationId
        );
    }
}
