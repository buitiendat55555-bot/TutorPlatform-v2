using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Auth.ConfirmEmail;
using TutorPlatform.Application.Auth.ForgotPassword;
using TutorPlatform.Application.Auth.GoogleLogin;
using TutorPlatform.Application.Auth.Login;
using TutorPlatform.Application.Auth.Logout;
using TutorPlatform.Application.Auth.RefreshToken;
using TutorPlatform.Application.Auth.Register;
using TutorPlatform.Application.Auth.ResendConfirmation;
using TutorPlatform.Application.Auth.ResetPassword;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// <c>/api/auth</c>: đăng ký, xác nhận email, đăng nhập (mật khẩu, Google), làm mới token, đăng xuất, quên/đặt lại
/// mật khẩu.
/// </summary>
public sealed class AuthEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth")
            .WithTags("Auth")
            .WithMaxRequestBodySize(RequestBodyLimit.AuthMaxBodyBytes);

        group
            .MapPost(
                "/register",
                async (RegisterCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult(user =>
                        TypedResults.Created(UserEndpoints.MePath, user)
                    )
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithName("Register")
            .WithSummary("Đăng ký tài khoản (Student/Tutor); gửi email xác nhận, không trả token.")
            .Produces<RegisteredUserDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/confirm-email",
                async (ConfirmEmailCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult()
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithName("ConfirmEmail")
            .WithSummary(
                "Xác nhận email bằng userId + token trong link + mật khẩu đã đặt lúc đăng ký (sai token hoặc mật khẩu: "
                    + "cùng 400 auth.invalid_token; sai mật khẩu tính vào khoá tài khoản)."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/resend-confirmation",
                async (ResendConfirmationCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult(() =>
                        TypedResults.Accepted((string?)null)
                    )
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithName("ResendConfirmation")
            .WithSummary("Gửi lại email xác nhận (luôn 202, không lộ email đã đăng ký hay chưa).")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/login",
                async (LoginCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult()
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithRefreshCookie(RefreshCookieKind.Issue)
            .WithName("Login")
            .WithSummary("Đăng nhập bằng email + mật khẩu.")
            .Produces<AuthResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/google",
                async (GoogleLoginCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult()
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithRefreshCookie(RefreshCookieKind.Issue)
            .WithName("GoogleLogin")
            .WithSummary(
                "Đăng nhập bằng Google ID token; tự tạo tài khoản (Student/Tutor) hoặc liên kết theo email đã xác minh."
            )
            .Produces<AuthResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/refresh",
                async (RefreshTokenCommand? command, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(command ?? new RefreshTokenCommand(string.Empty), ct)
                    ).ToHttpResult()
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.RefreshPolicy)
            .WithRefreshCookie(RefreshCookieKind.Refresh)
            .WithName("RefreshToken")
            .WithSummary("Đổi refresh token lấy cặp token mới (token cũ bị thu hồi).")
            .Produces<AuthResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/forgot-password",
                async (ForgotPasswordCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult(() =>
                        TypedResults.Accepted((string?)null)
                    )
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithName("ForgotPassword")
            .WithSummary(
                "Gửi email đặt lại mật khẩu, kể cả tài khoản chưa xác nhận (luôn 202, không lộ email đã đăng ký hay chưa)."
            )
            .Produces(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/reset-password",
                async (ResetPasswordCommand command, ISender sender, CancellationToken ct) =>
                    (await sender.Send(command, ct)).ToHttpResult()
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithName("ResetPassword")
            .WithSummary(
                "Đặt lại mật khẩu bằng userId + token trong link; xác nhận email và thu hồi mọi refresh token của tài khoản."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/logout",
                async (LogoutCommand? command, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(command ?? new LogoutCommand(string.Empty), ct)
                    ).ToHttpResult()
            )
            .RequireAuthorization()
            .WithRefreshCookie(RefreshCookieKind.Logout)
            .WithName("Logout")
            .WithSummary(
                "Đăng xuất: thu hồi phiên chứa refresh token (kể cả token cũ đã xoay) của người dùng hiện tại."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }
}
