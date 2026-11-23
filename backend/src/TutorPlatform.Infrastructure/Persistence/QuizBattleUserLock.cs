using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.QuizBattle;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary><c>pg_advisory_xact_lock</c> theo khoá băm từ id người dùng (tiền tố tách khỏi các khoá advisory khác).</summary>
public sealed class QuizBattleUserLock(AppDbContext db) : IQuizBattleUserLock
{
    public async Task LockAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "IQuizBattleUserLock.LockAsync phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }

        var key = $"quiz-battle:user:{userId}";
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }
}
