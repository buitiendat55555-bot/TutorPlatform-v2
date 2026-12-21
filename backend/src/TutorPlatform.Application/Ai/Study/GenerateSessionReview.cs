using System.Diagnostics;
using System.Text;
using System.Text.Json;
using FluentValidation;
using Mediator;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Ai.Text;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>Kết quả "Tạo bài ôn từ buổi này": bộ thẻ luôn có, quiz có thể <c>null</c> nếu model không soạn đạt.</summary>
public sealed record SessionReviewDto(StudyItemDto Flashcards, StudyItemDto? Quiz, long DurationMs);

/// <summary>
/// Đợt 7 — bài ôn sau buổi học: từ lời giảng đã chép (Whisper) + bản tóm tắt tự động của buổi, AI cục bộ soạn
/// <see cref="Cards"/> thẻ ghi nhớ rồi <see cref="Questions"/> câu trắc nghiệm. <paramref name="SessionId"/> là buổi 1-1
/// hoặc lớp nhóm. Chỉ học viên của buổi (khác ⇒ 404 như không tồn tại); buổi chưa hết giờ ⇒ 409; chưa có lời giảng
/// lẫn tóm tắt ⇒ 400. Hai mục lưu như flashcard/quiz thường nên mở bằng màn sẵn có.
/// </summary>
public sealed record GenerateSessionReviewCommand(Guid SessionId)
    : ICommand<Result<SessionReviewDto>>
{
    public const int Cards = 8;
    public const int Questions = 4;
}

public sealed class GenerateSessionReviewCommandValidator
    : AbstractValidator<GenerateSessionReviewCommand>
{
    public GenerateSessionReviewCommandValidator() =>
        RuleFor(x => x.SessionId)
            .NotEqual(Guid.Empty)
            .WithMessage(Messages.AiReviewSessionRequired);
}

public sealed class GenerateSessionReviewCommandHandler(
    ICurrentUser currentUser,
    SessionReviewBuilder builder
) : ICommandHandler<GenerateSessionReviewCommand, Result<SessionReviewDto>>
{
    public async ValueTask<Result<SessionReviewDto>> Handle(
        GenerateSessionReviewCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var plan = await builder.PrepareAsync(userId, command.SessionId, cancellationToken);
        return plan.IsFailure
            ? plan.Error
            : await builder.GenerateAsync(plan.Value, null, cancellationToken);
    }
}

/// <summary>Nguồn đã gom cho một bài ôn (người học, buổi, chủ đề) — chuẩn bị lúc nhận yêu cầu, soạn sau (Đợt 8: chạy nền).</summary>
public sealed record SessionReviewPlan(
    Guid UserId,
    Guid SessionId,
    Guid? BookingId,
    string Topic,
    StudySources Sources
);

/// <summary>
/// Lõi bài ôn dùng chung cho yêu cầu chờ trực tiếp (Đợt 7) và việc chạy nền có tiến trình (Đợt 8):
/// <see cref="PrepareAsync"/> kiểm quyền + gom lời giảng/tóm tắt (nhanh, lỗi trả ngay cho người bấm);
/// <see cref="GenerateAsync"/> soạn thẻ rồi quiz, báo từng bước qua <c>progress</c>.
/// </summary>
public sealed class SessionReviewBuilder(
    IAppDbContext db,
    IQueryExecutor executor,
    ClassroomAccess access,
    SessionSourceCollector collector,
    StudyContentService service,
    AiSettings settings,
    TimeProvider time
)
{
    /// <summary>Trần chữ của bản tóm tắt đưa vào nguồn (lời giảng đã có trần riêng).</summary>
    public const int MaxSummaryChars = 1500;

    public async Task<Result<SessionReviewPlan>> PrepareAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken
    )
    {
        var session = await access.FindForMemberAsync(sessionId, userId, cancellationToken);
        if (session is null || !session.StudentIds.Contains(userId))
        {
            return ClassroomErrors.SessionNotFound;
        }

        if (session.EndsAt > time.GetUtcNow())
        {
            return AiErrors.ReviewNotEnded;
        }

        StudySources raw;
        Guid? bookingId = session.IsGroup ? null : session.BookingId;
        if (session.IsGroup)
        {
            raw = await collector.CollectGroupClassAsync(session.SessionId, cancellationToken);
        }
        else
        {
            var collected = await collector.CollectAsync(
                userId,
                session.BookingId,
                null,
                session.SessionId,
                true,
                null,
                cancellationToken
            );
            if (collected.IsFailure)
            {
                return collected.Error;
            }

            raw = collected.Value;
        }

        // Bài ôn bám lời giảng + tóm tắt; tài liệu/bảng trắng chỉ đi kèm khi đã có lời giảng.
        var hasLecture = raw.Blocks.Any(b => b.Title == Messages.AiLectureSourceTitle);
        var summary = await SummaryTextAsync(userId, session, cancellationToken);
        if (!hasLecture && summary.Length == 0)
        {
            return AiErrors.ReviewNoLecture;
        }

        var blocks = new List<StudySourceBlock>();
        if (summary.Length > 0)
        {
            blocks.Add(
                new StudySourceBlock(
                    0,
                    null,
                    Messages.AiReviewSummarySourceTitle,
                    null,
                    summary,
                    InjectionHeuristics.IsSuspicious(summary)
                )
            );
        }

        if (hasLecture)
        {
            blocks.AddRange(raw.Blocks);
        }

        return new SessionReviewPlan(
            userId,
            session.SessionId,
            bookingId,
            session.GroupTitle ?? session.SubjectName,
            new StudySources([.. blocks.Select((b, i) => b with { Index = i + 1 })])
        );
    }

    public async Task<Result<SessionReviewDto>> GenerateAsync(
        SessionReviewPlan plan,
        Action<SessionReviewStep>? progress,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(plan);
        var sources = plan.Sources;
        var started = Stopwatch.GetTimestamp();
        // Chế độ demo nhanh (AI:Review:FastDemo): model 3B; null = model chat mặc định.
        var model = settings.SessionReviewModel;

        progress?.Invoke(SessionReviewStep.Flashcards);
        var cards = await service.GenerateAsync(
            plan.UserId,
            new GenerationPlan<FlashcardDeckDto>(
                StudyItemKind.Flashcards,
                plan.BookingId,
                sources.DocumentIds,
                StudyContentService.Title(Messages.AiReviewTitleFlashcards, plan.Topic),
                PromptIds.Flashcards,
                StudyJobs.FlashcardsMessage(
                    sources,
                    string.Empty,
                    GenerateSessionReviewCommand.Cards
                ),
                StudyJobs.FlashcardsSpec(sources.Count, GenerateSessionReviewCommand.Cards),
                d =>
                    MathTerms.Normalize(
                        new FlashcardDeckDto([.. d.Cards.Take(GenerateSessionReviewCommand.Cards)])
                    ),
                model
            ),
            cancellationToken
        );
        if (cards.IsFailure)
        {
            return cards.Error;
        }

        // Quiz là phần thêm: hết lượt, model bận hay soạn sai vẫn trả bộ thẻ đã lưu.
        progress?.Invoke(SessionReviewStep.Quiz);
        var quiz = await service.GenerateAsync(
            plan.UserId,
            new GenerationPlan<QuizDto>(
                StudyItemKind.Quiz,
                plan.BookingId,
                sources.DocumentIds,
                StudyContentService.Title(Messages.AiReviewTitleQuiz, plan.Topic),
                PromptIds.Quiz,
                StudyJobs.QuizMessage(
                    sources,
                    string.Empty,
                    GenerateSessionReviewCommand.Questions,
                    StudyDifficulty.Medium
                ),
                StudyJobs.QuizSpec(sources.Count, GenerateSessionReviewCommand.Questions),
                q =>
                    MathTerms.Normalize(
                        new QuizDto([.. q.Questions.Take(GenerateSessionReviewCommand.Questions)])
                    ),
                model
            ),
            cancellationToken
        );

        return new SessionReviewDto(
            cards.Value,
            quiz.IsSuccess ? quiz.Value : null,
            (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds
        );
    }

    /// <summary>
    /// Bản tóm tắt của buổi thuộc người gọi, dạng chữ thường: bản <b>sớm nhất</b> tạo trong cửa sổ tự tóm tắt
    /// [giờ kết thúc, giờ kết thúc + <see cref="AutoSummarizeLecturesCommandHandler.Lookback"/>]. Trước đây lấy bản mới nhất
    /// tạo sau giờ kết thúc ⇒ lịch định kỳ (cùng booking) hay lớp nhóm trùng tên tuần sau bị lấy nhầm tóm tắt (Đợt 9).
    /// </summary>
    private async Task<string> SummaryTextAsync(
        Guid userId,
        ClassroomSessionInfo session,
        CancellationToken cancellationToken
    )
    {
        var items = db.StudyItems.Where(i =>
            i.OwnerId == userId
            && i.Kind == StudyItemKind.Summary
            && i.CreatedAt >= session.EndsAt
            && i.CreatedAt <= session.EndsAt + AutoSummarizeLecturesCommandHandler.Lookback
        );
        if (session.IsGroup)
        {
            var title = StudyContentService.Title(Messages.AiStudyTitleSummary, session.GroupTitle);
            items = items.Where(i => i.BookingId == null && i.Title == title);
        }
        else
        {
            items = items.Where(i => i.BookingId == session.BookingId);
        }

        var payload = await executor.FirstOrDefaultAsync(
            items.OrderBy(i => i.CreatedAt).Select(i => i.Payload),
            cancellationToken
        );
        return payload is null ? string.Empty : RenderSummary(payload);
    }

    /// <summary>Ý chính + thuật ngữ của tóm tắt thành đoạn chữ (bỏ bài tập về nhà — không phải kiến thức để ôn).</summary>
    public static string RenderSummary(string payload)
    {
        SummaryDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<SummaryDto>(payload, StudyItemMapper.Json);
        }
        catch (JsonException)
        {
            return string.Empty;
        }

        if (dto is null)
        {
            return string.Empty;
        }

        var text = new StringBuilder();
        foreach (var point in dto.KeyPoints ?? [])
        {
            text.Append("- ").AppendLine(point.Trim());
        }

        foreach (var term in dto.Terms ?? [])
        {
            text.Append("- ").Append(term.Term.Trim()).Append(": ").AppendLine(term.Meaning.Trim());
        }

        var result = text.ToString().Trim();
        return result.Length <= MaxSummaryChars ? result : result[..MaxSummaryChars];
    }
}
