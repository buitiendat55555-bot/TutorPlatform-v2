using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using TutorPlatform.Application.Ai.Matching;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Configurations;

namespace TutorPlatform.Infrastructure.Ai.Matching;

/// <summary>Kho embedding hồ sơ gia sư trên PostgreSQL + pgvector. Mọi câu lệnh là DML, không đổi schema.</summary>
public sealed class PgTutorEmbeddingStore(AppDbContext db) : ITutorEmbeddingStore
{
    public async Task<IReadOnlyList<Guid>> ClaimStaleAsync(
        int batchSize,
        DateTimeOffset now,
        DateTimeOffset leaseUntil,
        CancellationToken cancellationToken
    ) =>
        await db
            .Database.SqlQuery<Guid>(
                $"""
                UPDATE tutor_profiles
                SET embedding_claimed_until = {leaseUntil}
                WHERE id IN (
                    SELECT id FROM tutor_profiles
                    WHERE embedding_stale
                      AND (embedding_claimed_until IS NULL OR embedding_claimed_until < {now})
                    ORDER BY created_at
                    LIMIT {batchSize}
                    FOR UPDATE SKIP LOCKED
                )
                RETURNING id AS "Value"
                """
            )
            .ToListAsync(cancellationToken);

    public async Task CompleteAsync(
        Guid tutorProfileId,
        DateTimeOffset leaseUntil,
        CancellationToken cancellationToken
    ) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE tutor_profiles
            SET embedding_stale = false, embedding_claimed_until = NULL
            WHERE id = {tutorProfileId} AND embedding_claimed_until = {leaseUntil}
            """,
            cancellationToken
        );

    public async Task ReleaseAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken
    )
    {
        if (ids.Count == 0)
        {
            return;
        }

        var array = ids.ToArray();
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE tutor_profiles SET embedding_stale = true, embedding_claimed_until = NULL WHERE id = ANY({array})",
            cancellationToken
        );
    }

    public async Task<StoredTutorEmbedding?> GetAsync(
        Guid tutorProfileId,
        CancellationToken cancellationToken
    ) =>
        await db
            .TutorProfileEmbeddings.AsNoTracking()
            .Where(e => e.TutorProfileId == tutorProfileId)
            .Select(e => new StoredTutorEmbedding(e.ContentHash, e.Model))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task UpsertAsync(
        Guid tutorProfileId,
        string contentHash,
        string model,
        float[] vector,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var row = await db.TutorProfileEmbeddings.FirstOrDefaultAsync(
            e => e.TutorProfileId == tutorProfileId,
            cancellationToken
        );
        if (row is null)
        {
            row = new TutorProfileEmbedding(tutorProfileId, contentHash, model, now);
            db.TutorProfileEmbeddings.Add(row);
        }
        else
        {
            row.Refresh(contentHash, model, now);
        }

        db.Entry(row).Property(TutorProfileEmbeddingConfiguration.EmbeddingProperty).CurrentValue =
            new Vector(vector);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        finally
        {
            db.Entry(row).State = EntityState.Detached;
        }
    }

    public async Task DeleteAsync(Guid tutorProfileId, CancellationToken cancellationToken) =>
        await db
            .TutorProfileEmbeddings.Where(e => e.TutorProfileId == tutorProfileId)
            .ExecuteDeleteAsync(cancellationToken);
}

/// <summary>
/// Tìm vector trong tập ứng viên đã lọc cứng bằng SQL, sắp theo khoảng cách cosine (<c>&lt;=&gt;</c>, chỉ mục HNSW) với
/// <c>hnsw.iterative_scan = relaxed_order</c> để bộ lọc không làm hụt kết quả; hoà thì điểm đánh giá cao hơn trước.
/// </summary>
public sealed class PgVectorTutorSearch(AppDbContext db) : ITutorVectorSearch
{
    public async Task<IReadOnlyList<TutorVectorHit>> SearchAsync(
        IQueryable<Guid> candidateIds,
        float[] queryEmbedding,
        int limit,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(candidateIds);
        ArgumentNullException.ThrowIfNull(queryEmbedding);
        var query = new Vector(queryEmbedding);
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "SET LOCAL hnsw.ef_search = 64",
                cancellationToken
            );
            await db.Database.ExecuteSqlRawAsync(
                "SET LOCAL hnsw.iterative_scan = relaxed_order",
                cancellationToken
            );
            var rows = await (
                from e in db.TutorProfileEmbeddings.AsNoTracking()
                where candidateIds.Contains(e.TutorProfileId)
                join p in db.TutorProfiles on e.TutorProfileId equals p.Id
                let distance = EF.Property<Vector>(
                        e,
                        TutorProfileEmbeddingConfiguration.EmbeddingProperty
                    )
                    .CosineDistance(query)
                orderby distance, p.RatingAverage descending, p.Id
                select new { e.TutorProfileId, Distance = distance }
            )
                .Take(limit)
                .ToListAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return (IReadOnlyList<TutorVectorHit>)
                [.. rows.Select(r => new TutorVectorHit(r.TutorProfileId, r.Distance))];
        });
    }
}
