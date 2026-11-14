namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>Thông tin công khai tối thiểu của một tài khoản (đọc từ bảng <c>users</c> của Identity).</summary>
public sealed class DirectoryUser
{
    public Guid Id { get; init; }

    public string FullName { get; init; } = string.Empty;

    /// <summary>Khoá file ảnh đại diện; <c>null</c> khi chưa có (dùng <c>AvatarUrls.For</c> để ra URL).</summary>
    public string? AvatarKey { get; init; }

    /// <summary>Email — chỉ dùng nội bộ (gửi mail, admin), không đưa ra API công khai.</summary>
    public string Email { get; init; } = string.Empty;

    /// <summary>
    /// Tài khoản bị admin khoá (vô thời hạn) — ẩn khỏi dữ liệu công khai. Khoá tạm 15 phút do nhập sai mật khẩu
    /// không tính, để người lạ không thể ẩn hồ sơ gia sư bằng cách cố tình đăng nhập sai.
    /// </summary>
    public bool IsDisabled { get; init; }
}

/// <summary>
/// Đọc họ tên/email người dùng mà không để Application phụ thuộc Identity (D14, ADR 0003). Infrastructure cài bằng
/// bảng <c>users</c> trong cùng DbContext nên <see cref="Users"/> ghép (join) được với các tập của
/// <see cref="IAppDbContext"/> trong một câu SQL.
/// </summary>
public interface IUserDirectory
{
    /// <summary>Tập người dùng dạng truy vấn được (lọc/ghép/chiếu), thực thi qua <see cref="IQueryExecutor"/>.</summary>
    IQueryable<DirectoryUser> Users { get; }

    /// <summary>Id các tài khoản có vai trò <paramref name="role"/> và không bị admin khoá (vd. mọi Admin để báo khiếu nại).</summary>
    Task<IReadOnlyList<Guid>> GetActiveIdsInRoleAsync(
        string role,
        CancellationToken cancellationToken = default
    );

    /// <summary>Tra nhiều người dùng theo id (id không tồn tại thì không có trong kết quả).</summary>
    Task<IReadOnlyDictionary<Guid, DirectoryUser>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default
    );
}
