namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>Người dùng của request hiện tại (lấy từ claim của access token, không nhận id từ client).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Id người dùng (claim <c>sub</c>); <c>null</c> khi chưa đăng nhập.</summary>
    Guid? UserId { get; }

    string? Email { get; }

    IReadOnlyCollection<string> Roles { get; }

    bool IsInRole(string role);
}
