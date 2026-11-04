using FluentValidation;
using Mediator;
using TutorPlatform.Application.Admin.Users.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Admin.Users.ListUsers;

/// <summary>Danh sách người dùng cho quản trị: phân trang, tìm theo email/họ tên, lọc theo vai trò.</summary>
public sealed record ListUsersQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize,
    string? Search = null,
    string? Role = null
) : IQuery<Result<PagedResult<UserSummaryDto>>>;

/// <summary>Một dòng trong danh sách người dùng (không có hash mật khẩu, security stamp...).</summary>
public sealed record UserSummaryDto(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    bool EmailConfirmed,
    bool IsLocked,
    DateTimeOffset CreatedAt
);

public sealed class ListUsersQueryValidator : AbstractValidator<ListUsersQuery>
{
    public const int SearchMaxLength = 100;

    public ListUsersQueryValidator()
    {
        RuleFor(x => x.Search)
            .MaximumLength(SearchMaxLength)
            .WithMessage(AuthValidationRules.Format(Messages.SearchMaxLength, SearchMaxLength));
        RuleFor(x => x.Role)
            .Must(role =>
                string.IsNullOrWhiteSpace(role)
                || ListUsersQueryHandler.CanonicalRole(role) is not null
            )
            .WithMessage(
                AuthValidationRules.Format(Messages.RoleOneOf, string.Join(", ", Roles.All))
            );
    }
}

public sealed class ListUsersQueryHandler(IUserReadService users)
    : IQueryHandler<ListUsersQuery, Result<PagedResult<UserSummaryDto>>>
{
    public async ValueTask<Result<PagedResult<UserSummaryDto>>> Handle(
        ListUsersQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);

        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var role = string.IsNullOrWhiteSpace(query.Role) ? null : CanonicalRole(query.Role);

        return await users.ListAsync(
            new UserListCriteria(search, role),
            new PageRequest(query.Page, query.PageSize),
            cancellationToken
        );
    }

    /// <summary>Tên vai trò chuẩn khớp (không phân biệt hoa thường, bỏ khoảng trắng), hoặc <c>null</c>.</summary>
    internal static string? CanonicalRole(string role) =>
        Roles.All.FirstOrDefault(r =>
            string.Equals(r, role.Trim(), StringComparison.OrdinalIgnoreCase)
        );
}
