using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

// ---------- Lịch sử của tôi ----------

/// <summary>Trận của chính người gọi (kể cả đang chờ/đang chơi), mới nhất trước.</summary>
public sealed record GetMyMatchesQuery(int Page = 1, int PageSize = PageRequest.DefaultPageSize)
    : IQuery<Result<PagedResult<MyMatchDto>>>;

public sealed class GetMyMatchesQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ICurrentUser currentUser
) : IQueryHandler<GetMyMatchesQuery, Result<PagedResult<MyMatchDto>>>
{
    public async ValueTask<Result<PagedResult<MyMatchDto>>> Handle(
        GetMyMatchesQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var mine =
            from p in db.QuizBattleParticipants
            join m in db.QuizBattleMatches on p.MatchId equals m.Id
            where p.UserId == userId
            orderby m.CreatedAt descending, m.Id descending
            select new MineRow(
                m.Id,
                m.Code,
                m.SubjectKey,
                m.Status,
                m.EndReason,
                m.CreatedAt,
                m.FinishedAt,
                p.Score,
                p.IsWinner
            );
        var page = await mine.ToPagedResultAsync(
            new PageRequest(query.Page, query.PageSize),
            executor,
            cancellationToken
        );

        var ids = page.Items.Select(r => r.MatchId).ToList();
        var opponents =
            ids.Count == 0
                ? []
                : await executor.ToListAsync(
                    db.QuizBattleParticipants.Where(p =>
                            ids.Contains(p.MatchId) && p.UserId != userId
                        )
                        .Select(p => new OpponentRow(p.MatchId, p.UserId, p.Score, p.IsWinner)),
                    cancellationToken
                );
        var names = await users.GetByIdsAsync(
            [.. opponents.Select(o => o.UserId).Distinct()],
            cancellationToken
        );
        var byMatch = opponents.ToDictionary(o => o.MatchId);

        var items = page
            .Items.Select(r =>
            {
                byMatch.TryGetValue(r.MatchId, out var opp);
                return new MyMatchDto(
                    r.MatchId,
                    r.Code,
                    r.SubjectKey,
                    r.Status,
                    r.EndReason,
                    r.CreatedAt,
                    r.FinishedAt,
                    opp is null
                        ? null
                        : new BattlePlayerRefDto(
                            opp.UserId,
                            QuizBattleMapping.NameOf(names, opp.UserId)
                        ),
                    r.Score,
                    opp?.Score,
                    OutcomeOf(r, opp)
                );
            })
            .ToList();
        return new PagedResult<MyMatchDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    internal static BattleOutcome? OutcomeOf(MineRow mine, OpponentRow? opponent)
    {
        if (mine.Status is QuizBattleStatus.Waiting or QuizBattleStatus.InProgress)
        {
            return null;
        }

        if (mine.IsWinner)
        {
            return BattleOutcome.Win;
        }

        if (opponent is { IsWinner: true })
        {
            return BattleOutcome.Loss;
        }

        // Không ai thắng: hoà khi trận đã chơi hết; trận hết hạn/lỗi server không có kết cục.
        return mine.Status == QuizBattleStatus.Finished ? BattleOutcome.Draw : null;
    }

    internal sealed record MineRow(
        Guid MatchId,
        string Code,
        string? SubjectKey,
        QuizBattleStatus Status,
        QuizBattleEndReason? EndReason,
        DateTimeOffset CreatedAt,
        DateTimeOffset? FinishedAt,
        int Score,
        bool IsWinner
    );

    internal sealed record OpponentRow(Guid MatchId, Guid UserId, int Score, bool IsWinner);
}

// ---------- Bảng xếp hạng ----------

public sealed record GetLeaderboardQuery(
    string? Period = "all",
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<LeaderboardEntryDto>>>;

public sealed class GetLeaderboardQueryValidator : AbstractValidator<GetLeaderboardQuery>
{
    public GetLeaderboardQueryValidator() =>
        RuleFor(x => x.Period)
            .Must(p => p is null or "week" or "all")
            .WithMessage(Messages.QuizBattleInvalidPeriod);
}

/// <summary>
/// Xếp theo số trận thắng giảm dần, rồi tổng điểm. Chỉ tính trận <c>Finished</c> (chơi hết các câu), nên trận bỏ dở/hết
/// hạn không thể bị lợi dụng để nâng hạng. <c>week</c> = 7 ngày gần nhất theo giờ kết thúc. Không lộ email/id người khác.
/// </summary>
public sealed class GetLeaderboardQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IUserDirectory users,
    ICurrentUser currentUser,
    TimeProvider time
) : IQueryHandler<GetLeaderboardQuery, Result<PagedResult<LeaderboardEntryDto>>>
{
    public static readonly TimeSpan Week = TimeSpan.FromDays(7);

    public async ValueTask<Result<PagedResult<LeaderboardEntryDto>>> Handle(
        GetLeaderboardQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } me)
        {
            return AuthErrors.Unauthenticated;
        }

        var since = query.Period == "week" ? time.GetUtcNow() - Week : DateTimeOffset.UnixEpoch;
        var rows =
            from p in db.QuizBattleParticipants
            join m in db.QuizBattleMatches on p.MatchId equals m.Id
            where m.Status == QuizBattleStatus.Finished && m.FinishedAt >= since
            group p by p.UserId into g
            orderby g.Count(x => x.IsWinner) descending, g.Sum(x => (long)x.Score) descending, g.Key
            select new Row(g.Key, g.Count(x => x.IsWinner), g.Count(), g.Sum(x => (long)x.Score));

        var request = new PageRequest(query.Page, query.PageSize);
        var page = await rows.ToPagedResultAsync(request, executor, cancellationToken);
        var names = await users.GetByIdsAsync(
            [.. page.Items.Select(r => r.UserId)],
            cancellationToken
        );
        var items = page
            .Items.Select(
                (r, i) =>
                    new LeaderboardEntryDto(
                        request.Skip + i + 1,
                        QuizBattleMapping.NameOf(names, r.UserId),
                        r.Wins,
                        r.Matches,
                        r.TotalScore,
                        r.UserId == me
                    )
            )
            .ToList();
        return new PagedResult<LeaderboardEntryDto>(
            items,
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }

    private sealed record Row(Guid UserId, int Wins, int Matches, long TotalScore);
}

// ---------- Danh sách môn chơi được ----------

/// <summary>Môn có đủ câu hỏi (≥ số câu mỗi trận) để mở phòng, kèm số câu sẵn có.</summary>
public sealed record ListQuizBattleSubjectsQuery
    : IQuery<Result<IReadOnlyList<QuizBattleSubjectDto>>>;

public sealed class ListQuizBattleSubjectsQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    QuizBattleSettings settings
) : IQueryHandler<ListQuizBattleSubjectsQuery, Result<IReadOnlyList<QuizBattleSubjectDto>>>
{
    public async ValueTask<Result<IReadOnlyList<QuizBattleSubjectDto>>> Handle(
        ListQuizBattleSubjectsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var counts = await executor.ToListAsync(
            db.QuizBattleQuestions.Where(q => q.IsActive)
                .GroupBy(q => q.SubjectKey)
                .Select(g => new { Key = g.Key, Count = g.Count() }),
            cancellationToken
        );
        var playable = counts.Where(c => c.Count >= settings.QuestionCount).ToList();
        var keys = playable.Select(c => c.Key).ToList();
        var names = await executor.ToListAsync(
            db.Subjects.Where(s => keys.Contains(s.Slug)).Select(s => new { s.Slug, s.Name }),
            cancellationToken
        );
        var nameByKey = names.ToDictionary(n => n.Slug, n => n.Name);
        return playable
            .Select(c => new QuizBattleSubjectDto(
                c.Key,
                nameByKey.GetValueOrDefault(c.Key, c.Key),
                c.Count
            ))
            .OrderBy(s => s.Name, StringComparer.CurrentCulture)
            .ToList();
    }
}
