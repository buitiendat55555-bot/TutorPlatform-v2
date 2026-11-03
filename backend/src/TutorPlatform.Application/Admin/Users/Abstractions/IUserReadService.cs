using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Common.Paging;

namespace TutorPlatform.Application.Admin.Users.Abstractions;

/// <summary>Điều kiện lọc danh sách người dùng đã chuẩn hoá (chuỗi rỗng → <c>null</c>, vai trò đúng tên chuẩn).</summary>
/// <param name="Search">Khớp một phần email hoặc họ tên, không phân biệt hoa thường.</param>
/// <param name="Role">Tên vai trò chuẩn (<c>Domain.Users.Roles</c>).</param>
public sealed record UserListCriteria(string? Search, string? Role);

/// <summary>
/// Truy vấn đọc trên bảng tài khoản (Identity nằm ở Infrastructure nên Application không thấy <c>users</c> qua
/// <c>IAppDbContext</c>). Cài bằng một truy vấn EF duy nhất, lấy luôn vai trò (không N+1).
/// </summary>
public interface IUserReadService
{
    /// <summary>Danh sách người dùng mới nhất trước (<c>createdAt</c> giảm dần).</summary>
    Task<PagedResult<UserSummaryDto>> ListAsync(
        UserListCriteria criteria,
        PageRequest page,
        CancellationToken cancellationToken = default
    );
}
