using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Configurations;

namespace TutorPlatform.Infrastructure.Ai.Documents;

/// <summary>Ghi đoạn + embedding: thay thế toàn bộ đoạn của tài liệu trong một giao dịch (idempotent).</summary>
public sealed class PgVectorDocumentChunkStore(AppDbContext db) : IDocumentChunkStore
{
    public async Task ReplaceAsync(
        Guid documentId,
        Guid ownerId,
        Guid? bookingId,
        IReadOnlyList<ChunkToStore> chunks,
        DateTimeOffset now,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(chunks);
        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);
            // Tài liệu bị xoá trong lúc đang xử lý: bỏ qua, không tạo đoạn mồ côi.
            var exists = await db.LearningDocuments.AnyAsync(
                d => d.Id == documentId,
                cancellationToken
            );
            if (!exists)
            {
                return;
            }

            await db
                .DocumentChunks.Where(c => c.DocumentId == documentId)
                .ExecuteDeleteAsync(cancellationToken);
            foreach (var item in chunks)
            {
                var chunk = new DocumentChunk(
                    documentId,
                    ownerId,
                    bookingId,
                    item.Chunk.Ordinal,
                    item.Chunk.Page,
                    item.Chunk.Section,
                    item.Chunk.Text,
                    item.Suspicious,
                    now
                );
                db.DocumentChunks.Add(chunk);
                db.Entry(chunk)
                    .Property(DocumentChunkConfiguration.EmbeddingProperty)
                    .CurrentValue = new Vector(item.Embedding);
            }

            // Chỉ lưu đoạn mới ở đây; thay đổi khác của DbContext (trạng thái tài liệu) do bên gọi lưu sau.
            await db.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        });
    }
}

/// <summary>
/// Nhận việc nền bằng <c>UPDATE … WHERE id IN (SELECT … FOR UPDATE SKIP LOCKED) RETURNING id</c>: nhiều worker/tiến trình
/// không giành cùng một tài liệu. Cũng nhận lại tài liệu <c>Processing</c> quá cũ (worker chết giữa chừng).
/// </summary>
public sealed class PgDocumentClaimer(AppDbContext db) : IDocumentClaimer
{
    public async Task<IReadOnlyList<Guid>> ClaimAsync(
        int batchSize,
        DateTimeOffset now,
        TimeSpan staleAfter,
        CancellationToken cancellationToken = default
    )
    {
        var staleBefore = now - staleAfter;
        var pending = nameof(DocumentStatus.Pending);
        var processing = nameof(DocumentStatus.Processing);
        var failed = nameof(DocumentStatus.Failed);
        var maxAttempts = LearningDocument.MaxAttempts;
        const string failedCode = "ai.document_processing_failed";
        // Tài liệu Processing quá cũ (worker chết giữa chừng, có thể do chính nó làm sập tiến trình) tính một lần lỗi; quá
        // MaxAttempts thì Failed thay vì nhận lại mãi. Chỉ trả những tài liệu thực sự được nhận (không trả cái vừa Failed).
        return await db
            .Database.SqlQuery<Guid>(
                $"""
                WITH picked AS (
                    SELECT id FROM learning_documents
                    WHERE (status = {pending} AND next_attempt_at <= {now})
                       OR (status = {processing} AND processing_started_at < {staleBefore})
                    ORDER BY created_at
                    LIMIT {batchSize}
                    FOR UPDATE SKIP LOCKED
                ), updated AS (
                    UPDATE learning_documents d
                    SET attempts = CASE WHEN d.status = {processing} THEN d.attempts + 1 ELSE d.attempts END,
                        status = CASE WHEN d.status = {processing} AND d.attempts + 1 >= {maxAttempts}
                                      THEN {failed} ELSE {processing} END,
                        error_code = CASE WHEN d.status = {processing} AND d.attempts + 1 >= {maxAttempts}
                                          THEN {failedCode} ELSE d.error_code END,
                        processed_at = CASE WHEN d.status = {processing} AND d.attempts + 1 >= {maxAttempts}
                                            THEN {now} ELSE d.processed_at END,
                        processing_started_at = CASE WHEN d.status = {processing} AND d.attempts + 1 >= {maxAttempts}
                                                     THEN NULL ELSE {now} END
                    FROM picked
                    WHERE d.id = picked.id
                    RETURNING d.id, d.status
                )
                SELECT id AS "Value" FROM updated WHERE status = {processing}
                """
            )
            .ToListAsync(cancellationToken);
    }
}

/// <summary>
/// Truy xuất pgvector: chỉ trong tập tài liệu đã được lọc quyền (<c>document_id = ANY(@allowed)</c>), sắp theo khoảng cách
/// cosine (<c>&lt;=&gt;</c>, dùng chỉ mục HNSW) với <c>hnsw.iterative_scan = relaxed_order</c> để bộ lọc không làm hụt kết quả.
/// </summary>
public sealed class PgVectorRetriever(AppDbContext db) : IRagRetriever
{
    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        IReadOnlyCollection<Guid> allowedDocumentIds,
        float[] queryEmbedding,
        string queryText,
        RagSearchOptions options,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(allowedDocumentIds);
        ArgumentNullException.ThrowIfNull(queryEmbedding);
        ArgumentNullException.ThrowIfNull(options);
        if (allowedDocumentIds.Count == 0)
        {
            return [];
        }

        var allowed = allowedDocumentIds.ToArray();
        var query = new Vector(queryEmbedding);
        var strategy = db.Database.CreateExecutionStrategy();
        var rows = await strategy.ExecuteAsync(async () =>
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
            var list = await db
                .DocumentChunks.AsNoTracking()
                .Where(c => allowed.Contains(c.DocumentId))
                .OrderBy(c =>
                    EF.Property<Vector>(c, DocumentChunkConfiguration.EmbeddingProperty)
                        .CosineDistance(query)
                )
                .Select(c => new
                {
                    c.Id,
                    c.DocumentId,
                    c.Page,
                    c.Section,
                    c.Content,
                    c.Suspicious,
                    Distance = EF.Property<Vector>(c, DocumentChunkConfiguration.EmbeddingProperty)
                        .CosineDistance(query),
                })
                .Take(Math.Max(options.Candidates, options.TopK))
                .ToListAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return list;
        });

        var near = rows.Where(r => r.Distance <= options.MaxDistance)
            .OrderBy(r => r.Distance)
            .Take(options.TopK)
            .ToList();
        if (near.Count == 0)
        {
            return [];
        }

        var documentIds = near.Select(r => r.DocumentId).Distinct().ToList();
        var titles = await db
            .LearningDocuments.AsNoTracking()
            .Where(d => documentIds.Contains(d.Id))
            .ToDictionaryAsync(d => d.Id, d => d.Title, cancellationToken);
        return near.Select(r => new RetrievedChunk(
                r.Id,
                r.DocumentId,
                titles.GetValueOrDefault(r.DocumentId, string.Empty),
                r.Page,
                r.Section,
                r.Content,
                r.Suspicious,
                r.Distance
            ))
            .ToList();
    }
}
