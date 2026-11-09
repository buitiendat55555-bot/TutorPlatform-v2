namespace TutorPlatform.Application.Ai.Matching;

/// <summary>Một hồ sơ trong kết quả tìm vector: khoảng cách cosine (nhỏ hơn = gần hơn).</summary>
public sealed record TutorVectorHit(Guid TutorProfileId, double Distance);

/// <summary>Bản ghi embedding đã lưu: băm văn bản nguồn + model đã dùng.</summary>
public sealed record StoredTutorEmbedding(string ContentHash, string Model);

/// <summary>
/// Kho embedding hồ sơ gia sư (pgvector). Application không biết kiểu vector: Infrastructure cài bằng EF Core + pgvector.
/// </summary>
public interface ITutorEmbeddingStore
{
    /// <summary>
    /// Nhận tối đa <paramref name="batchSize"/> hồ sơ đang <c>embedding_stale</c> bằng một câu <c>UPDATE … FOR UPDATE SKIP LOCKED
    /// RETURNING id</c> (xoá cờ ngay): nhiều worker/tiến trình không giành cùng hồ sơ. Hồ sơ sửa lại sau khi nhận sẽ được đặt cờ lại.
    /// </summary>
    Task<IReadOnlyList<Guid>> ClaimStaleAsync(int batchSize, CancellationToken cancellationToken);

    /// <summary>Đặt lại cờ chờ đồng bộ (lỗi tạm hoặc Ollama tắt) để lần sau thử lại.</summary>
    Task ReleaseAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    Task<StoredTutorEmbedding?> GetAsync(Guid tutorProfileId, CancellationToken cancellationToken);

    Task UpsertAsync(
        Guid tutorProfileId,
        string contentHash,
        string model,
        float[] vector,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );

    Task DeleteAsync(Guid tutorProfileId, CancellationToken cancellationToken);
}

/// <summary>Tìm gia sư gần một vector truy vấn trong tập ứng viên đã lọc cứng (SQL), dùng chỉ mục HNSW cosine.</summary>
public interface ITutorVectorSearch
{
    /// <summary>
    /// Các hồ sơ trong <paramref name="candidateIds"/> có embedding, sắp theo khoảng cách cosine tăng dần, hoà thì điểm đánh giá
    /// cao hơn trước, rồi id; tối đa <paramref name="limit"/>.
    /// </summary>
    Task<IReadOnlyList<TutorVectorHit>> SearchAsync(
        IQueryable<Guid> candidateIds,
        float[] queryEmbedding,
        int limit,
        CancellationToken cancellationToken
    );
}
