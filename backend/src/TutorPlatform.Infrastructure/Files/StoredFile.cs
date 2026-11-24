namespace TutorPlatform.Infrastructure.Files;

/// <summary>Một tệp lưu trong PostgreSQL (<c>Storage:Provider=Database</c>): bền vững qua lần khởi động lại của host có đĩa tạm.</summary>
public sealed class StoredFile
{
    public const int KeyMaxLength = 80;

    /// <summary>Khoá do kho sinh: <c>{category}/{guid32}{ext}</c>.</summary>
    public string Key { get; set; } = string.Empty;

    public byte[] Content { get; set; } = [];

    public DateTimeOffset CreatedAt { get; set; }
}
