namespace TutorPlatform.Infrastructure.Identity;

/// <summary>
/// Refresh token (bảng <c>refresh_tokens</c>). Chỉ lưu SHA-256 của token, không lưu token gốc.
/// Các token sinh ra do xoay vòng cùng <see cref="FamilyId"/>: phát hiện dùng lại token đã xoay thì thu hồi cả chuỗi.
/// </summary>
public class RefreshToken
{
    /// <summary>SHA-256 dạng hex (64 ký tự); để dư phòng đổi cách mã hoá.</summary>
    public const int TokenHashMaxLength = 128;

    /// <summary>Đủ cho địa chỉ IPv6 dạng chữ.</summary>
    public const int IpMaxLength = 45;

    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid UserId { get; set; }

    public required string TokenHash { get; set; }

    public Guid FamilyId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    /// <summary>Token mới thay thế token này khi xoay vòng.</summary>
    public Guid? ReplacedByTokenId { get; set; }

    public string? CreatedByIp { get; set; }
}
