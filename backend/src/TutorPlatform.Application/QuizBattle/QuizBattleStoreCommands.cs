using Mediator;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

// Lệnh NỘI BỘ của QuizBattleEngine (không có endpoint): người gọi là engine, đã kiểm quyền trước đó bằng LoadQuizBattleMatchQuery
// (chỉ người chơi của trận mới đọc được). Mỗi lệnh chạy trong scope DI riêng do ScopedQuizBattleMatchStore mở.

/// <summary>Đọc trận cho người chơi; <c>null</c> khi không có trận hoặc không phải người chơi (chống IDOR).</summary>
public sealed record LoadQuizBattleMatchQuery(Guid MatchId, Guid UserId)
    : IQuery<QuizBattleMatchSnapshot?>;

public sealed class LoadQuizBattleMatchQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users
) : IQueryHandler<LoadQuizBattleMatchQuery, QuizBattleMatchSnapshot?>
{
    public async ValueTask<QuizBattleMatchSnapshot?> Handle(
        LoadQuizBattleMatchQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var participants = await executor.ToListAsync(
            db.QuizBattleParticipants.Where(p => p.MatchId == query.MatchId).OrderBy(p => p.Seat),
            cancellationToken
        );
        if (participants.All(p => p.UserId != query.UserId))
        {
            return null;
        }

        var match = await executor.FirstOrDefaultAsync(
            db.QuizBattleMatches.Where(m => m.Id == query.MatchId),
            cancellationToken
        );
        if (match is null)
        {
            return null;
        }

        var names = await users.GetByIdsAsync(
            [.. participants.Select(p => p.UserId)],
            cancellationToken
        );
        var finished = match.Status is QuizBattleStatus.Finished or QuizBattleStatus.Abandoned;
        return new QuizBattleMatchSnapshot(
            match.Id,
            match.Code,
            match.SubjectKey,
            match.QuestionCount,
            match.Status,
            [
                .. participants.Select(p => new SnapshotPlayer(
                    p.UserId,
                    QuizBattleMapping.NameOf(names, p.UserId),
                    p.Score
                )),
            ],
            finished ? QuizBattleMapping.ToFinished(match, participants, names) : null
        );
    }
}

/// <summary>Chọn câu hỏi và chuyển trận <c>Waiting → InProgress</c> (cần đủ hai người chơi).</summary>
public sealed record StartQuizBattleMatchCommand(Guid MatchId)
    : ICommand<Result<IReadOnlyList<QuizBattlePlayQuestion>>>;

public sealed class StartQuizBattleMatchCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    TimeProvider time
) : ICommandHandler<StartQuizBattleMatchCommand, Result<IReadOnlyList<QuizBattlePlayQuestion>>>
{
    public async ValueTask<Result<IReadOnlyList<QuizBattlePlayQuestion>>> Handle(
        StartQuizBattleMatchCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var match = await executor.FirstOrDefaultAsync(
            db.QuizBattleMatches.Where(m => m.Id == command.MatchId),
            cancellationToken
        );
        if (match is null)
        {
            return QuizBattleErrors.MatchNotFound;
        }

        if (match.Status == QuizBattleStatus.InProgress)
        {
            return QuizBattleErrors.AlreadyStarted;
        }

        if (match.Status != QuizBattleStatus.Waiting)
        {
            return QuizBattleErrors.MatchUnavailable;
        }

        var players = await executor.CountAsync(
            db.QuizBattleParticipants.Where(p => p.MatchId == match.Id),
            cancellationToken
        );
        if (players != 2)
        {
            return QuizBattleErrors.MatchUnavailable;
        }

        var subject = match.SubjectKey;
        var ids = await executor.ToListAsync(
            db.QuizBattleQuestions.Where(q =>
                    q.IsActive && (subject == null || q.SubjectKey == subject)
                )
                .Select(q => q.Id),
            cancellationToken
        );
        var picked = QuizBattleQuestionSelector.Pick(ids, match.QuestionCount, Random.Shared);
        if (picked.Count < match.QuestionCount)
        {
            return QuizBattleErrors.NotEnoughQuestions;
        }

        var pickedIds = picked.ToArray();
        var rows = await executor.ToListAsync(
            db.QuizBattleQuestions.Where(q => pickedIds.Contains(q.Id)),
            cancellationToken
        );
        var byId = rows.ToDictionary(q => q.Id);
        IReadOnlyList<QuizBattlePlayQuestion> ordered =
        [
            .. picked
                .Where(byId.ContainsKey)
                .Select(id =>
                {
                    var q = byId[id];
                    return new QuizBattlePlayQuestion(
                        q.Id,
                        q.Text,
                        q.Options,
                        q.CorrectIndex,
                        q.Explanation
                    );
                }),
        ];
        if (ordered.Count < match.QuestionCount)
        {
            // Câu vừa bị xoá giữa hai truy vấn: coi như thiếu câu, để người chơi thử lại.
            return QuizBattleErrors.NotEnoughQuestions;
        }

        match.Start(time.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        return Result<IReadOnlyList<QuizBattlePlayQuestion>>.Success(ordered);
    }
}

/// <summary>
/// Ghi kết quả cuối của trận trong MỘT giao dịch: trạng thái trận, điểm/hạng/người thắng của từng người, đáp án từng câu, và
/// (khi chơi hết các câu) XP + huy hiệu. Idempotent: trận đã kết thúc thì trả lại kết quả đã lưu, không ghi lại.
/// </summary>
public sealed record CompleteQuizBattleMatchCommand(QuizBattleOutcome Outcome)
    : ICommand<Result<MatchFinishedDto>>;

public sealed class CompleteQuizBattleMatchCommandHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    IUserDirectory users,
    IGamificationService gamification,
    QuizBattleSettings settings,
    TimeProvider time
) : ICommandHandler<CompleteQuizBattleMatchCommand, Result<MatchFinishedDto>>
{
    public async ValueTask<Result<MatchFinishedDto>> Handle(
        CompleteQuizBattleMatchCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var outcome = command.Outcome;
        var match = await executor.FirstOrDefaultAsync(
            db.QuizBattleMatches.Where(m => m.Id == outcome.MatchId),
            cancellationToken
        );
        if (match is null)
        {
            return QuizBattleErrors.MatchNotFound;
        }

        var participants = await executor.ToListAsync(
            db.QuizBattleParticipants.Where(p => p.MatchId == match.Id).OrderBy(p => p.Seat),
            cancellationToken
        );
        var names = await users.GetByIdsAsync(
            [.. participants.Select(p => p.UserId)],
            cancellationToken
        );
        if (match.Status is QuizBattleStatus.Finished or QuizBattleStatus.Abandoned)
        {
            return QuizBattleMapping.ToFinished(match, participants, names);
        }

        var ids = participants.Select(p => p.UserId).ToHashSet();
        if (
            outcome.Players.Any(p => !ids.Contains(p.UserId))
            || outcome.Answers.Any(a => !ids.Contains(a.UserId))
            || (outcome.WinnerUserId is { } w && !ids.Contains(w))
        )
        {
            return QuizBattleErrors.MatchNotFound;
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var now = time.GetUtcNow();
                var completed = outcome.Reason == QuizBattleEndReason.Completed;
                try
                {
                    if (completed)
                    {
                        match.Finish(now);
                    }
                    else
                    {
                        match.Abandon(now, outcome.Reason);
                    }

                    var scores = participants
                        .Select(p =>
                            outcome.Players.FirstOrDefault(o => o.UserId == p.UserId)?.Score ?? 0
                        )
                        .ToList();
                    foreach (var p in participants)
                    {
                        var o = outcome.Players.FirstOrDefault(x => x.UserId == p.UserId);
                        var isWinner = outcome.WinnerUserId == p.UserId;
                        // Bỏ dở có người thắng chỉ định: người thắng hạng 1, người kia hạng 2 bất kể điểm đang có.
                        var rank =
                            !completed && outcome.WinnerUserId is not null
                                ? (isWinner ? 1 : 2)
                                : QuizBattleScoring.Rank(o?.Score ?? 0, scores);
                        p.SetResult(o?.Score ?? 0, o?.CorrectCount ?? 0, rank, isWinner);
                    }

                    foreach (var a in outcome.Answers)
                    {
                        db.Add(
                            QuizBattleAnswer.Create(
                                match.Id,
                                a.UserId,
                                a.QuestionIndex,
                                a.QuestionId,
                                a.Choice,
                                a.IsCorrect,
                                a.Points,
                                a.ElapsedMs,
                                now
                            )
                        );
                    }
                }
                catch (DomainException ex)
                {
                    return Result<MatchFinishedDto>.Failure(QuizBattleErrors.FromDomain(ex));
                }

                if (completed)
                {
                    var eligible = await EligibleForXpAsync(match, participants, now, ct);
                    foreach (var p in participants.Where(p => eligible.Contains(p.UserId)))
                    {
                        await gamification.AwardAsync(
                            p.UserId,
                            XpKind.QuizBattlePlayed,
                            match.Id,
                            ct
                        );
                    }

                    if (
                        participants.FirstOrDefault(p => p.IsWinner) is { } winner
                        && eligible.Contains(winner.UserId)
                    )
                    {
                        await gamification.AwardAsync(
                            winner.UserId,
                            XpKind.QuizBattleWon,
                            match.Id,
                            ct
                        );
                    }
                }

                await db.SaveChangesAsync(ct);
                return Result<MatchFinishedDto>.Success(
                    QuizBattleMapping.ToFinished(match, participants, names)
                );
            },
            cancellationToken
        );
    }

    /// <summary>Múi giờ Việt Nam (UTC+7, không đổi giờ) — ranh giới "ngày" của trần XP.</summary>
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    /// <summary>
    /// Những người chơi của trận vừa chơi hết được cộng XP: chống cày XP. Một người bị loại khi đã nhận XP của
    /// <see cref="QuizBattleSettings.MaxXpMatchesPerDay"/> trận trong ngày (giờ VN); cả hai bị loại khi cặp này đã chơi
    /// <see cref="QuizBattleSettings.MaxXpMatchesPerPairPerDay"/> trận hoàn tất trong ngày. Trận vẫn lưu và vào bảng xếp hạng.
    /// </summary>
    private async Task<HashSet<Guid>> EligibleForXpAsync(
        QuizBattleMatch match,
        List<QuizBattleParticipant> participants,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var local = now.ToOffset(VietnamOffset);
        var dayStart = new DateTimeOffset(local.Date, VietnamOffset).ToUniversalTime();
        var eligible = participants.Select(p => p.UserId).ToHashSet();

        if (participants.Count == 2)
        {
            var a = participants[0].UserId;
            var b = participants[1].UserId;
            var pairToday = await executor.CountAsync(
                db.QuizBattleMatches.Where(m =>
                    m.Id != match.Id
                    && m.Status == QuizBattleStatus.Finished
                    && m.FinishedAt >= dayStart
                    && db.QuizBattleParticipants.Any(p => p.MatchId == m.Id && p.UserId == a)
                    && db.QuizBattleParticipants.Any(p => p.MatchId == m.Id && p.UserId == b)
                ),
                cancellationToken
            );
            if (pairToday >= settings.MaxXpMatchesPerPairPerDay)
            {
                return [];
            }
        }

        foreach (var userId in participants.Select(p => p.UserId))
        {
            var playedToday = await executor.CountAsync(
                db.XpEvents.Where(e =>
                    e.UserId == userId
                    && e.Kind == XpKind.QuizBattlePlayed
                    && e.CreatedAt >= dayStart
                ),
                cancellationToken
            );
            if (playedToday >= settings.MaxXpMatchesPerDay)
            {
                eligible.Remove(userId);
            }
        }

        return eligible;
    }
}

/// <summary>
/// <see cref="IQuizBattleMatchStore"/> cho engine singleton: mở scope DI mới cho mỗi lệnh (DbContext scoped) rồi gửi
/// lệnh nội bộ qua mediator.
/// </summary>
public sealed class ScopedQuizBattleMatchStore(IServiceScopeFactory scopes) : IQuizBattleMatchStore
{
    public async Task<QuizBattleMatchSnapshot?> LoadAsync(
        Guid matchId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new LoadQuizBattleMatchQuery(matchId, userId), cancellationToken);
    }

    public async Task<Result<IReadOnlyList<QuizBattlePlayQuestion>>> StartAsync(
        Guid matchId,
        CancellationToken cancellationToken
    )
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new StartQuizBattleMatchCommand(matchId), cancellationToken);
    }

    public async Task<Result<MatchFinishedDto>> CompleteAsync(
        QuizBattleOutcome outcome,
        CancellationToken cancellationToken
    )
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new CompleteQuizBattleMatchCommand(outcome), cancellationToken);
    }
}
