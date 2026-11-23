using System.Security.Cryptography;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.QuizBattle;

namespace TutorPlatform.Application.QuizBattle;

/// <summary>Chọn câu hỏi cho một trận: ngẫu nhiên, mỗi câu tối đa một lần (không lặp trong trận).</summary>
public static class QuizBattleQuestionSelector
{
    /// <summary>
    /// Lấy tối đa <paramref name="count"/> phần tử khác nhau (theo vị trí) từ <paramref name="pool"/> bằng Fisher–Yates
    /// một phần. Trả ít hơn <paramref name="count"/> khi <paramref name="pool"/> không đủ.
    /// </summary>
    public static IReadOnlyList<T> Pick<T>(IReadOnlyList<T> pool, int count, Random random)
    {
        ArgumentNullException.ThrowIfNull(pool);
        ArgumentNullException.ThrowIfNull(random);
        var take = Math.Clamp(count, 0, pool.Count);
        var items = pool.ToArray();
        for (var i = 0; i < take; i++)
        {
            var j = random.Next(i, items.Length);
            (items[i], items[j]) = (items[j], items[i]);
        }

        return items[..take];
    }
}

/// <summary>Sinh mã phòng 6 ký tự từ bảng chữ cái không có ký tự dễ nhầm, bằng bộ sinh số ngẫu nhiên mật mã.</summary>
public static class QuizBattleCodes
{
    public static string NewCode() =>
        string.Create(
            QuizBattleMatch.CodeLength,
            0,
            static (span, _) =>
            {
                for (var i = 0; i < span.Length; i++)
                {
                    span[i] = QuizBattleMatch.CodeAlphabet[
                        RandomNumberGenerator.GetInt32(QuizBattleMatch.CodeAlphabet.Length)
                    ];
                }
            }
        );

    /// <summary>Chuẩn hoá mã người dùng nhập (bỏ khoảng trắng, chữ hoa); <c>null</c> nếu không đúng dạng.</summary>
    public static string? Normalize(string? input)
    {
        var code = input?.Trim().ToUpperInvariant();
        return QuizBattleMatch.IsValidCode(code) ? code : null;
    }
}

internal static class QuizBattleSubjects
{
    /// <summary>Khoá môn: rỗng ⇒ <c>null</c> (trộn mọi môn), còn lại chữ thường; <c>valid=false</c> khi sai dạng.</summary>
    public static (string? Key, bool Valid) Normalize(string? input)
    {
        var key = input?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(key))
        {
            return (null, true);
        }

        return QuizBattleQuestion.IsValidKey(key) ? (key, true) : (null, false);
    }
}

internal static class QuizBattleHousekeeping
{
    /// <summary>
    /// Dọn lười: phòng chờ / trận đang chơi quá <see cref="QuizBattleSettings.StaleAfter"/> ⇒ <c>Abandoned</c> (hết hạn),
    /// để chúng không chiếm mãi suất "trận đang mở" của người chơi (kể cả khi server khởi động lại giữa trận).
    /// </summary>
    public static async Task ExpireStaleAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        QuizBattleSettings settings,
        QuizBattleEngine engine,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var cutoff = now - settings.StaleAfter;
        var stale = await executor.ToListAsync(
            db.QuizBattleMatches.Where(m =>
                    (m.Status == QuizBattleStatus.Waiting && m.CreatedAt < cutoff)
                    || (m.Status == QuizBattleStatus.InProgress && m.StartedAt < cutoff)
                )
                .OrderBy(m => m.CreatedAt)
                .Take(100),
            cancellationToken
        );
        if (stale.Count == 0)
        {
            return;
        }

        foreach (var match in stale)
        {
            match.Abandon(now, QuizBattleEndReason.Expired);
        }

        await db.SaveChangesAsync(cancellationToken);

        // Phòng còn trong bộ nhớ của engine (trận đang chơi/chờ có kết nối): đóng phòng, huỷ hẹn giờ và báo client
        // MatchFinished (Abandoned/Expired) — nếu không phòng treo mãi và client không biết trận đã bị đóng.
        await engine.CloseExpiredAsync([.. stale.Select(m => m.Id)]);
    }

    /// <summary>Số trận đang mở (chờ/đang chơi) mà <paramref name="userId"/> tham gia.</summary>
    public static Task<int> CountOpenAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        Guid userId,
        CancellationToken cancellationToken
    ) =>
        executor.CountAsync(
            db.QuizBattleParticipants.Where(p =>
                p.UserId == userId
                && db.QuizBattleMatches.Any(m =>
                    m.Id == p.MatchId
                    && (
                        m.Status == QuizBattleStatus.Waiting
                        || m.Status == QuizBattleStatus.InProgress
                    )
                )
            ),
            cancellationToken
        );
}

internal static class QuizBattleMapping
{
    public static string NameOf(IReadOnlyDictionary<Guid, DirectoryUser> users, Guid id) =>
        users.TryGetValue(id, out var u) ? u.FullName : string.Empty;

    public static MatchFinishedDto ToFinished(
        QuizBattleMatch match,
        IReadOnlyList<QuizBattleParticipant> participants,
        IReadOnlyDictionary<Guid, DirectoryUser> users
    )
    {
        var winner = participants.FirstOrDefault(p => p.IsWinner);
        var status = match.Status;
        return new MatchFinishedDto(
            match.Id,
            status,
            match.EndReason ?? QuizBattleEndReason.ServerError,
            winner?.UserId,
            status == QuizBattleStatus.Finished && winner is null,
            [
                .. participants
                    .OrderBy(p => p.Seat)
                    .Select(p => new PlayerFinalDto(
                        p.UserId,
                        NameOf(users, p.UserId),
                        p.Score,
                        p.CorrectCount,
                        p.Rank ?? 1,
                        p.IsWinner
                    )),
            ]
        );
    }
}
