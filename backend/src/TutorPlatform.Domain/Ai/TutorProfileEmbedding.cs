namespace TutorPlatform.Domain.Ai;

/// <summary>
/// Vector embedding của một hồ sơ gia sư để gợi ý theo mô tả nhu cầu (A15). Vector là thuộc tính bóng (<c>Embedding</c>,
/// <c>vector(768)</c>) do Infrastructure quản lý. <see cref="ContentHash"/> là SHA-256 của văn bản nguồn công khai: văn bản
/// không đổi thì không embed lại. Chỉ hồ sơ <c>Approved</c> có bản ghi; bị từ chối/nộp lại thì bản ghi bị xoá.
/// </summary>
public sealed class TutorProfileEmbedding
{
    public const int ModelMaxLength = 100;
    public const int HashLength = 64;

    private TutorProfileEmbedding() { }

    public TutorProfileEmbedding(
        Guid tutorProfileId,
        string contentHash,
        string model,
        DateTimeOffset updatedAt
    )
    {
        TutorProfileId = tutorProfileId;
        Refresh(contentHash, model, updatedAt);
    }

    public Guid TutorProfileId { get; private set; }

    public string ContentHash { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; private set; }

    public void Refresh(string contentHash, string model, DateTimeOffset updatedAt)
    {
        ContentHash = contentHash;
        Model = model.Length > ModelMaxLength ? model[..ModelMaxLength] : model;
        UpdatedAt = updatedAt.ToUniversalTime();
    }
}
