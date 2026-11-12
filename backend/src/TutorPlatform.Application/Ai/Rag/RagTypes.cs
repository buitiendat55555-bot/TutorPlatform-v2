namespace TutorPlatform.Application.Ai.Rag;

/// <summary>Một đoạn tài liệu truy xuất được, kèm khoảng cách cosine tới câu hỏi.</summary>
public sealed record RetrievedChunk(
    Guid ChunkId,
    Guid DocumentId,
    string Title,
    int? Page,
    string? Section,
    string Content,
    bool Suspicious,
    double Distance
);

/// <summary>
/// Truy vấn vector trên tập tài liệu ĐÃ được lọc quyền (cài ở Infrastructure bằng pgvector HNSW cosine). Chỉ tìm trong
/// <paramref name="allowedDocumentIds"/> — lọc xảy ra trong truy vấn, trước khi lấy top-k.
/// </summary>
public interface IRagRetriever
{
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        IReadOnlyCollection<Guid> allowedDocumentIds,
        float[] queryEmbedding,
        string queryText,
        RagSearchOptions options,
        CancellationToken cancellationToken = default
    );
}

public sealed record RagSearchOptions(int TopK, int Candidates, double MaxDistance, bool Hybrid);

/// <summary>Kết quả truy xuất cho một câu hỏi.</summary>
/// <param name="ScopeHasDocuments">Người hỏi có tài liệu sẵn sàng trong phạm vi (kể cả khi không đoạn nào liên quan).</param>
public sealed record RagResult(bool ScopeHasDocuments, IReadOnlyList<RetrievedChunk> Chunks)
{
    public static RagResult None { get; } = new(false, []);
}
