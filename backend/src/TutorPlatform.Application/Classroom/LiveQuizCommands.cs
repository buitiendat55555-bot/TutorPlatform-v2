using Mediator;
using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Application.Ai.Structured;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// <c>POST /api/classroom/sessions/{id}/live-quiz</c>: gia sư của buổi (trong cửa sổ giờ) bắt đầu kiểm tra nhanh. Nguồn: lời giảng
/// <see cref="LiveQuizRules.LectureWindow"/> gần nhất; chưa có thì tài liệu + bảng trắng của buổi (lớp nhóm: bảng trắng + mọi lời
/// giảng). AI soạn <see cref="LiveQuizRules.QuestionCount"/> câu (dùng chung prompt/schema/validator của quiz học liệu); quiz được
/// lưu thành học liệu của gia sư rồi phát <c>LiveQuizStarted</c> (không kèm đáp án) cho cả phòng.
/// </summary>
public sealed record StartLiveQuizCommand(Guid SessionId) : ICommand<Result<LiveQuizDto>>;

public sealed class StartLiveQuizCommandHandler(
    ClassroomAccess access,
    LectureExcerpts lectures,
    SessionSourceCollector collector,
    ILiveQuizStore store,
    IGuestInviteStore guests,
    AiPreconditions preconditions,
    AiQuotaService quota,
    IAiConcurrencyGate gate,
    StructuredGenerator generator,
    IPromptLibrary prompts,
    AiSettings settings,
    IAppDbContext db,
    IRealtimePublisher realtime,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<StartLiveQuizCommand, Result<LiveQuizDto>>
{
    public async ValueTask<Result<LiveQuizDto>> Handle(
        StartLiveQuizCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var session = await access.FindForMemberAsync(command.SessionId, userId, cancellationToken);
        if (session is null)
        {
            return ClassroomErrors.SessionNotFound;
        }

        if (session.TutorUserId != userId)
        {
            return ClassroomErrors.LiveQuizTutorOnly;
        }

        if (!session.IsAvailable)
        {
            return ClassroomErrors.SessionUnavailable;
        }

        if (!access.IsWithinWindow(session, time.GetUtcNow()))
        {
            return ClassroomErrors.OutsideWindow;
        }

        if (await preconditions.CheckChatAsync(cancellationToken) is { } unavailable)
        {
            return unavailable;
        }

        if (!store.TryBeginGenerating(session.SessionId, time.GetUtcNow()))
        {
            return ClassroomErrors.LiveQuizActive;
        }

        var started = false;
        try
        {
            var result = await GenerateAndStartAsync(session, userId, cancellationToken);
            started = result.IsSuccess;
            return result;
        }
        finally
        {
            if (!started)
            {
                store.CancelGenerating(session.SessionId);
            }
        }
    }

    private async Task<Result<LiveQuizDto>> GenerateAndStartAsync(
        ClassroomSessionInfo session,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var (sources, sourceKind) = await CollectAsync(session, userId, cancellationToken);
        if (sources.IsFailure)
        {
            return sources.Error;
        }

        if (sources.Value.Count == 0)
        {
            return ClassroomErrors.LiveQuizNoSource;
        }

        if (await quota.TryReserveGenerateAsync(userId, cancellationToken) is { } exceeded)
        {
            return exceeded;
        }

        var lease = await gate.AcquireAsync(userId, cancellationToken);
        if (lease.IsFailure)
        {
            await quota.RefundGenerateAsync(userId, CancellationToken.None);
            return lease.Error;
        }

        Result<StructuredResult<QuizDto>> generated;
        var prompt = prompts.Get(PromptIds.Quiz);
        using (lease.Value)
        {
            generated = await generator.GenerateAsync(
                [
                    new ChatMessage(ChatRole.System, prompt.Content),
                    new ChatMessage(
                        ChatRole.User,
                        StudyJobs.QuizMessage(
                            sources.Value,
                            string.Empty,
                            LiveQuizRules.QuestionCount,
                            StudyDifficulty.Medium
                        )
                    ),
                ],
                StudyJobs.QuizSpec(sources.Value.Count, LiveQuizRules.QuestionCount),
                cancellationToken,
                // Chế độ demo nhanh (AI:LiveQuiz:FastDemo): model 3B; null = model chat mặc định.
                settings.LiveQuizModel
            );
        }

        if (generated.IsFailure)
        {
            if (AiErrors.IsMachineFault(generated.Error))
            {
                await quota.RefundGenerateAsync(userId, CancellationToken.None);
            }

            return generated.Error;
        }

        var quiz = new QuizDto([
            .. generated.Value.Value.Questions.Take(LiveQuizRules.QuestionCount),
        ]);
        var now = time.GetUtcNow();
        var names = await access.NamesAsync(session, cancellationToken);
        var students = session.StudentIds.ToDictionary(
            id => id,
            id => names.TryGetValue(id, out var name) ? name : string.Empty
        );
        var run = new LiveQuizRun(
            Guid.NewGuid(),
            session.SessionId,
            sourceKind,
            now + LiveQuizRules.Countdown,
            quiz.Questions,
            students
        );

        // Lưu thành học liệu của gia sư (xem lại/giao lại sau buổi) — đồng thời là lần lưu để sự kiện được phát (R2).
        db.Add(
            StudyItem.Create(
                userId,
                StudyItemKind.Quiz,
                session.IsGroup ? null : session.BookingId,
                sources.Value.DocumentIds,
                StudyContentService.Title(Messages.ClassroomLiveQuizTitle, session.SubjectName),
                StudyItemMapper.Serialize(quiz),
                prompt.Label,
                settings.ChatModel,
                now
            )
        );
        // Đợt 16: khách đang xem lớp (mã QR) có tên trên bảng xếp hạng và nhận câu hỏi qua hub khách.
        foreach (var guest in guests.GuestsOf(session.SessionId, now))
        {
            run.AddGuest(guest.GuestId, guest.Name + GuestRules.GuestSuffix);
        }

        store.Start(run);
        var startedSnapshot = run.Snapshot(Guid.Empty, viewerIsTutor: false, now);
        realtime.ToGroup(
            RealtimeGroups.ClassroomSession(session.SessionId),
            RealtimeEvents.LiveQuizStarted,
            startedSnapshot
        );
        // Đợt 18: chỉ khách của lời mời còn hiệu lực (khách bị thu hồi/hết hạn không nhận câu hỏi).
        if (guests.GuestGroup(session.SessionId, now) is { } guestGroup)
        {
            realtime.ToGroup(
                guestGroup,
                RealtimeEvents.GuestLiveQuizStarted,
                GuestLeaderboard.ForGuests(startedSnapshot)
            );
        }
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // Lưu lỗi ⇒ sự kiện bắt đầu không được phát (R2): gỡ lượt ẩn (không thì gia sư bị 409 "đang có quiz" ~83 giây
            // trong khi học viên không thấy gì) và hoàn hạn mức (Đợt 9, code-review).
            store.Abort(run);
            await quota.RefundGenerateAsync(userId, CancellationToken.None);
            throw;
        }

        await quota.AddOutputTokensAsync(
            userId,
            generated.Value.OutputTokens,
            CancellationToken.None
        );
        return run.Snapshot(userId, viewerIsTutor: true, now);
    }

    private async Task<(Result<StudySources> Sources, string Kind)> CollectAsync(
        ClassroomSessionInfo session,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var lecture = await lectures.SinceAsync(
            session.SessionId,
            LiveQuizRules.LectureWindow,
            LiveQuizRules.MaxLectureChars,
            cancellationToken
        );
        if (lecture.Trim().Length > 0)
        {
            return (
                new StudySources([
                    new StudySourceBlock(
                        1,
                        null,
                        Messages.AiLectureSourceTitle,
                        null,
                        lecture,
                        InjectionHeuristics.IsSuspicious(lecture)
                    ),
                ]),
                LiveQuizSources.Lecture
            );
        }

        var materials = session.IsGroup
            ? await collector.CollectGroupClassAsync(session.SessionId, cancellationToken)
            : await collector.CollectAsync(
                userId,
                session.BookingId,
                null,
                session.SessionId,
                true,
                null,
                cancellationToken
            );
        return (materials, LiveQuizSources.Materials);
    }
}

/// <summary>
/// Hub <c>AnswerLiveQuiz</c>: học viên trong phòng trả lời câu đang mở (một lần mỗi câu). Điểm theo luật Quiz Battle (đúng 100 +
/// thưởng tốc độ ≤ 50). Trả kết quả cho người trả lời và bảng điểm để hub phát <c>LiveQuizScoresChanged</c>.
/// </summary>
public sealed record AnswerLiveQuizCommand(
    Guid SessionId,
    string ConnectionId,
    Guid QuizId,
    int QuestionIndex,
    int Choice
) : ICommand<Result<LiveQuizAnswerOutcome>>;

public sealed class AnswerLiveQuizCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore rooms,
    ILiveQuizStore store,
    TimeProvider time
) : ICommandHandler<AnswerLiveQuizCommand, Result<LiveQuizAnswerOutcome>>
{
    public async ValueTask<Result<LiveQuizAnswerOutcome>> Handle(
        AnswerLiveQuizCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.LiveQuiz,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var userId = member.Value.UserId;
        if (rooms.TutorOf(command.SessionId) == userId)
        {
            return ClassroomErrors.LiveQuizStudentsOnly;
        }

        var now = time.GetUtcNow();
        var run = store.Get(command.SessionId, now);
        if (run is null || run.QuizId != command.QuizId)
        {
            return ClassroomErrors.LiveQuizNotFound;
        }

        var outcome = run.Answer(userId, command.QuestionIndex, command.Choice, now);
        return outcome.Status switch
        {
            LiveQuizAnswerStatus.Accepted => outcome,
            LiveQuizAnswerStatus.AlreadyAnswered => ClassroomErrors.LiveQuizAlreadyAnswered,
            LiveQuizAnswerStatus.InvalidChoice => ClassroomErrors.LiveQuizInvalidChoice,
            LiveQuizAnswerStatus.NotOpen => ClassroomErrors.LiveQuizNotOpen,
            _ => ClassroomErrors.LiveQuizNotFound,
        };
    }
}

/// <summary>
/// Hub <c>GetLiveQuiz</c>: trạng thái lần kiểm tra gần nhất của phòng cho người gọi (vào muộn, nối lại, xem đáp án câu vừa
/// đóng). Không có ⇒ <c>null</c>.
/// </summary>
public sealed record GetLiveQuizQuery(Guid SessionId, string ConnectionId)
    : IQuery<Result<LiveQuizDto?>>;

public sealed class GetLiveQuizQueryHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore rooms,
    ILiveQuizStore store,
    TimeProvider time
) : IQueryHandler<GetLiveQuizQuery, Result<LiveQuizDto?>>
{
    public async ValueTask<Result<LiveQuizDto?>> Handle(
        GetLiveQuizQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var member = await guard.RequireAsync(
            query.SessionId,
            query.ConnectionId,
            ClassroomEventKind.LiveQuiz,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var now = time.GetUtcNow();
        var userId = member.Value.UserId;
        return store
            .Get(query.SessionId, now)
            ?.Snapshot(userId, rooms.TutorOf(query.SessionId) == userId, now);
    }
}

/// <summary>Hub <c>StopLiveQuiz</c>: gia sư dừng sớm; cả phòng nhận <c>LiveQuizEnded</c>.</summary>
public sealed record StopLiveQuizCommand(Guid SessionId, string ConnectionId)
    : ICommand<Result<LiveQuizEndedDto>>;

public sealed class StopLiveQuizCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore rooms,
    ILiveQuizStore store,
    TimeProvider time
) : ICommandHandler<StopLiveQuizCommand, Result<LiveQuizEndedDto>>
{
    public async ValueTask<Result<LiveQuizEndedDto>> Handle(
        StopLiveQuizCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Control,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        if (rooms.TutorOf(command.SessionId) != member.Value.UserId)
        {
            return ClassroomErrors.LiveQuizTutorOnly;
        }

        var now = time.GetUtcNow();
        var run = store.Get(command.SessionId, now);
        if (run is null || !run.Stop(now))
        {
            return ClassroomErrors.LiveQuizNotFound;
        }

        return new LiveQuizEndedDto(run.QuizId, command.SessionId, now);
    }
}
