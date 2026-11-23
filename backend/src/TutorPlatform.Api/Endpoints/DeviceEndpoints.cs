using Mediator;
using Microsoft.AspNetCore.Mvc;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Notifications;

namespace TutorPlatform.Api.Endpoints;

/// <summary>Yêu cầu đăng ký token push của thiết bị (FCM).</summary>
public sealed record PushTokenRequest(string? Token, string? Platform);

/// <summary>Yêu cầu gỡ token push của thiết bị.</summary>
public sealed record PushTokenRemoveRequest(string? Token);

/// <summary><c>/api/devices</c>: token push của thiết bị của chính người dùng đang đăng nhập (mọi vai trò).</summary>
public sealed class DeviceEndpoints : IEndpointGroup
{
    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/devices").WithTags("Devices").RequireAuthorization();

        group
            .MapPut(
                "/push-token",
                async (PushTokenRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new RegisterPushTokenCommand(request.Token, request.Platform),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("RegisterPushToken")
            .RequireRateLimiting(RateLimiting.PushTokenPolicy)
            .WithSummary(
                "Đăng ký/làm mới token FCM của thiết bị (platform: android|ios; token 1–4096 ký tự). Idempotent; token đã thuộc"
                    + " tài khoản khác sẽ chuyển sang tài khoản hiện tại. Tối đa 20 thiết bị/người (cũ nhất bị bỏ)."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapDelete(
                "/push-token",
                async (
                    [FromBody(
                        EmptyBodyBehavior = Microsoft
                            .AspNetCore
                            .Mvc
                            .ModelBinding
                            .EmptyBodyBehavior
                            .Allow
                    )]
                        PushTokenRemoveRequest? request,
                    string? token,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new UnregisterPushTokenCommand(request?.Token ?? token),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("UnregisterPushToken")
            .RequireRateLimiting(RateLimiting.PushTokenPolicy)
            .WithSummary(
                "Gỡ token FCM của thiết bị (body {token} hoặc ?token=). Chỉ gỡ được token của mình; không có ⇒ vẫn 204."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}
