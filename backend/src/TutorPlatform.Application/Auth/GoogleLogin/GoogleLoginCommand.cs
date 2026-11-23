using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Auth.Register;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Auth.GoogleLogin;

/// <summary>
/// Đăng nhập bằng Google ID token lấy từ Google Sign-In ở web/mobile. <see cref="Role"/> (Student/Tutor, mặc định
/// Student) chỉ dùng khi tạo tài khoản mới; tài khoản đã có giữ nguyên vai trò.
/// </summary>
public sealed record GoogleLoginCommand(string IdToken, string? Role)
    : ICommand<Result<AuthResponse>>;

public sealed class GoogleLoginCommandValidator : AbstractValidator<GoogleLoginCommand>
{
    /// <summary>Google ID token thường ~1–1,5 KB; chặn chuỗi quá dài trước khi xử lý.</summary>
    public const int IdTokenMaxLength = AuthValidationRules.GoogleIdTokenMaxLength;

    public GoogleLoginCommandValidator()
    {
        RuleFor(x => x.IdToken)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage(Messages.GoogleIdTokenRequired)
            .MaximumLength(IdTokenMaxLength)
            .WithMessage(Messages.GoogleIdTokenInvalid);
        RuleFor(x => x.Role)
            .Must(r =>
                string.IsNullOrWhiteSpace(r) || RegisterCommandHandler.NormalizeRole(r) is not null
            )
            .WithMessage(Messages.RoleSelfRegistrable);
    }
}

public sealed class GoogleLoginCommandHandler(
    IGoogleTokenVerifier googleTokenVerifier,
    IIdentityService identityService,
    ITokenService tokenService,
    IAccessTokenInvalidator accessTokens,
    IAppDbContext dbContext,
    IUnitOfWork unitOfWork
) : ICommandHandler<GoogleLoginCommand, Result<AuthResponse>>
{
    public async ValueTask<Result<AuthResponse>> Handle(
        GoogleLoginCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        if (!googleTokenVerifier.IsEnabled)
        {
            return AuthErrors.GoogleDisabled;
        }

        var google = await googleTokenVerifier.VerifyAsync(command.IdToken, cancellationToken);

        // Chỉ tin email mà Google đã xác minh: email chưa xác minh có thể là của người khác → không được dùng để
        // tạo/liên kết tài khoản.
        if (
            google is not { EmailVerified: true }
            || string.IsNullOrWhiteSpace(google.Email)
            || string.IsNullOrWhiteSpace(google.Subject)
        )
        {
            return AuthErrors.InvalidGoogleToken;
        }

        var resolved = await unitOfWork.ExecuteInTransactionAsync(
            ct => ResolveUserAsync(google, command.Role, ct),
            cancellationToken
        );
        if (resolved.IsFailure)
        {
            return resolved.Error;
        }

        var user = resolved.Value;

        // Liên kết có thể đã đổi security stamp (xoá mật khẩu chưa chứng minh): xoá đệm kiểm tra thu hồi SAU commit để
        // token cũ bị từ chối và token mới (stamp mới) được chấp nhận ngay, không phải chờ hết hạn đệm.
        accessTokens.Invalidate(user.Id);
        var accessToken = tokenService.CreateAccessToken(user);
        var refreshToken = await tokenService.IssueRefreshTokenAsync(user.Id, cancellationToken);
        return AuthResponse.Create(accessToken, refreshToken, user);
    }

    /// <summary>Tìm theo login Google (sub) → theo email (liên kết) → tạo mới. Chạy trong giao dịch.</summary>
    private async Task<Result<UserAccount>> ResolveUserAsync(
        GoogleUserInfo google,
        string? requestedRole,
        CancellationToken ct
    )
    {
        var login = ExternalLogin.Google(google.Subject);

        // 1. Đã liên kết: nhận diện theo sub (ổn định kể cả khi người dùng đổi email Google).
        var linked = await identityService.FindByLoginAsync(login.Provider, login.ProviderKey, ct);
        if (linked is not null)
        {
            // Chỉ khoá của admin chặn Google; khoá tạm do nhập sai mật khẩu (ai biết email cũng gây ra được) thì không
            // — Google đã xác thực người dùng, không liên quan tới mật khẩu.
            return linked.IsLockedByAdmin
                ? AuthErrors.LockedOut
                : Result<UserAccount>.Success(linked);
        }

        // 2. Có tài khoản cùng email: Google đã xác minh người này sở hữu email → liên kết.
        var existing = await identityService.FindByEmailAsync(google.Email.Trim(), ct);
        if (existing is not null)
        {
            if (existing.IsLockedByAdmin)
            {
                return AuthErrors.LockedOut;
            }

            if (!existing.EmailConfirmed)
            {
                // Chống chiếm tài khoản đăng ký trước (pre-account takeover): ai cũng có thể đăng ký bằng email của
                // người khác với mật khẩu của mình rồi bỏ đó (không xác nhận được). Nếu chỉ đánh dấu xác nhận rồi
                // liên kết, mật khẩu của kẻ đó sẽ đăng nhập được vào tài khoản giờ thuộc chủ email thật. Vì vậy:
                // xác nhận email (Google đã xác minh) đồng thời XOÁ mật khẩu chưa được chứng minh và đổi security
                // stamp; chủ email muốn dùng mật khẩu thì đặt qua "quên mật khẩu".
                existing = await identityService.ConfirmEmailAndRemovePasswordAsync(
                    existing.Id,
                    ct
                );
            }

            var added = await identityService.AddLoginAsync(existing.Id, login, ct);
            return added.IsSuccess ? Result<UserAccount>.Success(existing) : added.Error;
        }

        // 3. Người dùng mới: email đã xác nhận, không mật khẩu; hồ sơ học viên cùng giao dịch như đăng ký thường.
        var role = string.IsNullOrWhiteSpace(requestedRole)
            ? Roles.Student
            : RegisterCommandHandler.NormalizeRole(requestedRole)
                ?? throw new InvalidOperationException("Vai trò phải được kiểm tra bởi validator.");

        var created = await identityService.CreateExternalUserAsync(
            new NewExternalUserAccount(google.Email.Trim(), FullNameOf(google), role, login),
            ct
        );
        if (created.IsSuccess && role == Roles.Student)
        {
            dbContext.Add(StudentProfile.Create(created.Value.Id));
            await dbContext.SaveChangesAsync(ct);
        }

        return created;
    }

    private static string FullNameOf(GoogleUserInfo google)
    {
        // Tên Google cũng do người dùng tự đặt: không hợp lệ theo quy tắc tên hiển thị (link, ký tự điều khiển...)
        // thì dùng phần trước @ của email.
        var name = AuthValidationRules.IsValidFullName(google.Name)
            ? google.Name!.Trim()
            : google.Email.Trim().Split('@')[0];
        return name.Length > RegisterCommandValidator.FullNameMaxLength
            ? name[..RegisterCommandValidator.FullNameMaxLength]
            : name;
    }
}
