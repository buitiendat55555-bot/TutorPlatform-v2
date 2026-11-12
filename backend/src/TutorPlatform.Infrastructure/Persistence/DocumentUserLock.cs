using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Ai.Documents;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary><c>pg_advisory_xact_lock</c> theo khoá băm từ id người dùng (tiền tố tách khỏi các khoá advisory khác).</summary>
public sealed class DocumentUserLock(AppDbContext db) : IDocumentUserLock
{
    public async Task LockAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "IDocumentUserLock.LockAsync phải chạy trong giao dịch (IUnitOfWork.ExecuteInTransactionAsync)."
            );
        }

        var key = $"ai-document:user:{userId}";
        await db.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
            cancellationToken
        );
    }
}
