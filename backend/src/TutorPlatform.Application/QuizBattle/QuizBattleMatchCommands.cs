using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

// REST của Quiz Battle: tạo phòng, vào bằng mã, ghép nhanh. Chỉ học viên (policy Student ở Api). Trận chỉ chạy qua hub;
// các lệnh này chỉ ghi vòng đời "Waiting" + người chơi. Suất người chơi chiếm bằng unique (match_id, seat) nên hai người
// vào song song không thể cùng ngồi một ghế.

public sealed class CreateMatchRequestValidator : AbstractValidator<CreateMatchRequest>
{
    public CreateMatchRequestValidator() =>
        RuleFor(x => x.SubjectKey)
            .Must(k => QuizBattleSubjects.Normalize(k).Valid)
            .WithMessage(Messages.QuizBattleSubjectKeyInvalid);
}

public sealed class QuickMatchRequestValidator : AbstractValidator<QuickMatchRequest>
{
    public QuickMatchRequestValidator() =>
        RuleFor(x => x.SubjectKey)
            .Must(k => QuizBattleSubjects.Normalize(k).Valid)
            .WithMessage(Messages.QuizBattleSubjectKeyInvalid);
}

public sealed class JoinMatchRequestValidator : AbstractValidator<JoinMatchRequest>
{
    public JoinMatchRequestValidator() =>
        RuleFor(x => x.Code)
            .Must(c => QuizBattleCodes.Normalize(c) is not null)
            .WithMessage(Messages.QuizBattleCodeInvalid);
}

// ---------- Tạo phòng ----------

public sealed record CreateMatchCommand(CreateMatchRequest Body) : ICommand<Result<MatchTicketDto>>;

public sealed class CreateMatchCommandValidator : AbstractValidator<CreateMatchCommand>
{
    public CreateMatchCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new CreateMatchRequestValidator());
}

public sealed class CreateMatchCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    IQuizBattleUserLock userLock,
    QuizBattleEngine engine,
    IUserDirectory users,
    ICurrentUser currentUser,
    QuizBattleSettings settings,
    TimeProvider time
) : ICommandHandler<CreateMatchCommand, Result<MatchTicketDto>>
{
    public async ValueTask<Result<MatchTicketDto>> Handle(
        CreateMatchCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var (subject, _) = QuizBattleSubjects.Normalize(command.Body.SubjectKey);
        var created = await MatchFactory.CreateAsync(
            db,
            executor,
            unitOfWork,
            userLock,
            engine,
            settings,
            time,
            userId,
            subject,
            isPublic: false,
            cancellationToken
        );
        return created.IsFailure
            ? created.Error
            : await MatchTickets.BuildAsync(
                db,
                executor,
                users,
                created.Value,
                userId,
                cancellationToken
            );
    }
}

/// <summary>Tạo trận + chỗ của chủ phòng (dùng chung cho tạo phòng riêng và ghép nhanh khi chưa có phòng chờ).</summary>
internal static class MatchFactory
{
    public static async Task<Result<QuizBattleMatch>> CreateAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        IUnitOfWork unitOfWork,
        IQuizBattleUserLock userLock,
        QuizBattleEngine engine,
        QuizBattleSettings settings,
        TimeProvider time,
        Guid userId,
        string? subjectKey,
        bool isPublic,
        CancellationToken cancellationToken
    )
    {
        var now = time.GetUtcNow();
        await QuizBattleHousekeeping.ExpireStaleAsync(
            db,
            executor,
            settings,
            engine,
            now,
            cancellationToken
        );
        if (
            await QuizBattleHousekeeping.CountOpenAsync(db, executor, userId, cancellationToken)
            >= settings.MaxOpenMatchesPerUser
        )
        {
            return QuizBattleErrors.TooManyOpenMatches;
        }

        var available = await executor.CountAsync(
            db.QuizBattleQuestions.Where(q =>
                q.IsActive && (subjectKey == null || q.SubjectKey == subjectKey)
            ),
            cancellationToken
        );
        if (available < settings.QuestionCount)
        {
            return QuizBattleErrors.NotEnoughQuestions;
        }

        // Mã trùng cực hiếm (32^6 ≈ 1 tỉ): thử lại vài lần; mỗi lần là một giao dịch riêng vì lần lỗi bị rollback.
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var code = QuizBattleCodes.NewCode();
            if (
                await executor.AnyAsync(
                    db.QuizBattleMatches.Where(m => m.Code == code),
                    cancellationToken
                )
            )
            {
                continue;
            }

            var result = await unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    // Khoá theo người chơi rồi kiểm lại trần trận đang mở trong giao dịch (chống race kiểm-rồi-chèn).
                    await userLock.LockAsync(userId, ct);
                    if (
                        await QuizBattleHousekeeping.CountOpenAsync(db, executor, userId, ct)
                        >= settings.MaxOpenMatchesPerUser
                    )
                    {
                        return Result<QuizBattleMatch>.Failure(QuizBattleErrors.TooManyOpenMatches);
                    }

                    QuizBattleMatch match;
                    try
                    {
                        match = QuizBattleMatch.Create(
                            code,
                            userId,
                            subjectKey,
                            isPublic,
                            settings.QuestionCount,
                            now
                        );
                        db.Add(match);
                        db.Add(
                            QuizBattleParticipant.Create(
                                match.Id,
                                userId,
                                QuizBattleParticipant.HostSeat,
                                now
                            )
                        );
                    }
                    catch (DomainException ex)
                    {
                        return Result<QuizBattleMatch>.Failure(QuizBattleErrors.FromDomain(ex));
                    }

                    try
                    {
                        await db.SaveChangesAsync(ct);
                    }
                    catch (UniqueConstraintViolationException)
                    {
                        return Result<QuizBattleMatch>.Failure(QuizBattleErrors.CodeCollision);
                    }

                    return Result<QuizBattleMatch>.Success(match);
                },
                cancellationToken
            );
            if (result.IsSuccess || result.Error.Code != QuizBattleErrors.CodeCollision.Code)
            {
                return result;
            }
        }

        return QuizBattleErrors.CodeCollision;
    }
}

/// <summary>Chiếm ghế 2 của một trận chờ (nguyên tử nhờ unique) và báo chủ phòng sau khi commit.</summary>
internal static class MatchSeating
{
    public static Task<Result<QuizBattleMatch>> JoinAsync(
        IAppDbContext db,
        IQuizBattleUserLock userLock,
        IQueryExecutor executor,
        QuizBattleSettings settings,
        IUnitOfWork unitOfWork,
        IRealtimePublisher publisher,
        IUserDirectory users,
        QuizBattleMatch match,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    ) =>
        unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                // Khoá theo người chơi rồi kiểm lại trần trận đang mở TRONG giao dịch: kiểm ngoài giao dịch để hai yêu
                // cầu song song cùng đọc "còn suất" rồi cùng chèn.
                await userLock.LockAsync(userId, ct);
                if (
                    await QuizBattleHousekeeping.CountOpenAsync(db, executor, userId, ct)
                    >= settings.MaxOpenMatchesPerUser
                )
                {
                    return Result<QuizBattleMatch>.Failure(QuizBattleErrors.TooManyOpenMatches);
                }

                db.Add(
                    QuizBattleParticipant.Create(
                        match.Id,
                        userId,
                        QuizBattleParticipant.GuestSeat,
                        now
                    )
                );
                try
                {
                    await db.SaveChangesAsync(ct);
                }
                catch (UniqueConstraintViolationException)
                {
                    // Hai người cùng giành ghế 2 (hoặc cùng người vào hai lần): người đến sau bị từ chối.
                    return Result<QuizBattleMatch>.Failure(QuizBattleErrors.MatchFull);
                }

                var directory = await users.GetByIdsAsync([userId], ct);
                publisher.ToUser(
                    match.HostUserId,
                    RealtimeEvents.OpponentJoined,
                    new OpponentJoinedDto(
                        match.Id,
                        userId,
                        QuizBattleMapping.NameOf(directory, userId)
                    )
                );
                return Result<QuizBattleMatch>.Success(match);
            },
            cancellationToken
        );
}

internal static class MatchTickets
{
    public static async Task<Result<MatchTicketDto>> BuildAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        IUserDirectory users,
        QuizBattleMatch match,
        Guid viewerId,
        CancellationToken cancellationToken
    )
    {
        var others = await executor.ToListAsync(
            db.QuizBattleParticipants.Where(p => p.MatchId == match.Id && p.UserId != viewerId)
                .Select(p => p.UserId),
            cancellationToken
        );
        BattlePlayerRefDto? opponent = null;
        if (others.Count > 0)
        {
            var directory = await users.GetByIdsAsync(others, cancellationToken);
            opponent = new BattlePlayerRefDto(
                others[0],
                QuizBattleMapping.NameOf(directory, others[0])
            );
        }

        return new MatchTicketDto(
            match.Id,
            match.Code,
            match.SubjectKey,
            match.QuestionCount,
            match.Status,
            match.HostUserId == viewerId,
            opponent,
            match.CreatedAt
        );
    }
}

// ---------- Vào bằng mã ----------

public sealed record JoinMatchCommand(JoinMatchRequest Body) : ICommand<Result<MatchTicketDto>>;

public sealed class JoinMatchCommandValidator : AbstractValidator<JoinMatchCommand>
{
    public JoinMatchCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new JoinMatchRequestValidator());
}

public sealed class JoinMatchCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    IQuizBattleUserLock userLock,
    QuizBattleEngine engine,
    IUserDirectory users,
    IRealtimePublisher publisher,
    ICurrentUser currentUser,
    QuizBattleSettings settings,
    TimeProvider time
) : ICommandHandler<JoinMatchCommand, Result<MatchTicketDto>>
{
    public async ValueTask<Result<MatchTicketDto>> Handle(
        JoinMatchCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var code = QuizBattleCodes.Normalize(command.Body.Code);
        var now = time.GetUtcNow();
        await QuizBattleHousekeeping.ExpireStaleAsync(
            db,
            executor,
            settings,
            engine,
            now,
            cancellationToken
        );
        var match = await executor.FirstOrDefaultAsync(
            db.QuizBattleMatches.Where(m => m.Code == code),
            cancellationToken
        );
        if (match is null)
        {
            return QuizBattleErrors.MatchNotFound;
        }

        if (match.HostUserId == userId)
        {
            return QuizBattleErrors.CannotJoinOwn;
        }

        var members = await executor.ToListAsync(
            db.QuizBattleParticipants.Where(p => p.MatchId == match.Id).Select(p => p.UserId),
            cancellationToken
        );
        if (members.Contains(userId))
        {
            // Vào lại bằng mã khi đã ở trong phòng: trả vé hiện tại (idempotent).
            return await MatchTickets.BuildAsync(
                db,
                executor,
                users,
                match,
                userId,
                cancellationToken
            );
        }

        if (match.Status != QuizBattleStatus.Waiting)
        {
            return QuizBattleErrors.MatchUnavailable;
        }

        if (members.Count >= 2)
        {
            return QuizBattleErrors.MatchFull;
        }

        if (
            await QuizBattleHousekeeping.CountOpenAsync(db, executor, userId, cancellationToken)
            >= settings.MaxOpenMatchesPerUser
        )
        {
            return QuizBattleErrors.TooManyOpenMatches;
        }

        var joined = await MatchSeating.JoinAsync(
            db,
            userLock,
            executor,
            settings,
            unitOfWork,
            publisher,
            users,
            match,
            userId,
            now,
            cancellationToken
        );
        return joined.IsFailure
            ? joined.Error
            : await MatchTickets.BuildAsync(db, executor, users, match, userId, cancellationToken);
    }
}

// ---------- Ghép nhanh ----------

public sealed record QuickMatchCommand(QuickMatchRequest Body) : ICommand<Result<MatchTicketDto>>;

public sealed class QuickMatchCommandValidator : AbstractValidator<QuickMatchCommand>
{
    public QuickMatchCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new QuickMatchRequestValidator());
}

/// <summary>
/// Ghép nhanh: tìm phòng chờ công khai (do ghép nhanh tạo) cùng môn, cũ nhất trước, chưa có người thứ hai và không phải
/// của mình; chiếm ghế 2 nguyên tử. Không có phòng nào ⇒ tạo phòng công khai mới và chờ (người sau sẽ ghép vào).
/// </summary>
public sealed class QuickMatchCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    IQuizBattleUserLock userLock,
    QuizBattleEngine engine,
    IUserDirectory users,
    IRealtimePublisher publisher,
    ICurrentUser currentUser,
    QuizBattleSettings settings,
    TimeProvider time
) : ICommandHandler<QuickMatchCommand, Result<MatchTicketDto>>
{
    private const int Candidates = 5;

    public async ValueTask<Result<MatchTicketDto>> Handle(
        QuickMatchCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var (subject, _) = QuizBattleSubjects.Normalize(command.Body.SubjectKey);
        var now = time.GetUtcNow();
        await QuizBattleHousekeeping.ExpireStaleAsync(
            db,
            executor,
            settings,
            engine,
            now,
            cancellationToken
        );
        if (
            await QuizBattleHousekeeping.CountOpenAsync(db, executor, userId, cancellationToken)
            >= settings.MaxOpenMatchesPerUser
        )
        {
            return QuizBattleErrors.TooManyOpenMatches;
        }

        var cutoff = now - settings.StaleAfter;
        var candidates = await executor.ToListAsync(
            db.QuizBattleMatches.Where(m =>
                    m.IsPublic
                    && m.Status == QuizBattleStatus.Waiting
                    && m.CreatedAt >= cutoff
                    && m.HostUserId != userId
                    && m.SubjectKey == subject
                    && !db.QuizBattleParticipants.Any(p =>
                        p.MatchId == m.Id && p.Seat == QuizBattleParticipant.GuestSeat
                    )
                )
                .OrderBy(m => m.CreatedAt)
                .Take(Candidates),
            cancellationToken
        );
        foreach (var candidate in candidates)
        {
            var joined = await MatchSeating.JoinAsync(
                db,
                userLock,
                executor,
                settings,
                unitOfWork,
                publisher,
                users,
                candidate,
                userId,
                now,
                cancellationToken
            );
            if (joined.IsSuccess)
            {
                return await MatchTickets.BuildAsync(
                    db,
                    executor,
                    users,
                    candidate,
                    userId,
                    cancellationToken
                );
            }

            if (joined.Error.Code != QuizBattleErrors.MatchFull.Code)
            {
                return joined.Error;
            }
        }

        var created = await MatchFactory.CreateAsync(
            db,
            executor,
            unitOfWork,
            userLock,
            engine,
            settings,
            time,
            userId,
            subject,
            isPublic: true,
            cancellationToken
        );
        return created.IsFailure
            ? created.Error
            : await MatchTickets.BuildAsync(
                db,
                executor,
                users,
                created.Value,
                userId,
                cancellationToken
            );
    }
}
