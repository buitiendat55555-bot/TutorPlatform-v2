using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TutorPlatform.Api.Endpoints;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Common;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Endpoint chỉ tồn tại trong test (đăng ký qua DI ở <see cref="ApiFactory"/>), dùng để kiểm tra
/// xử lý lỗi toàn cục và phân quyền. Không nằm trong code production.
/// </summary>
public sealed class TestEndpoints : IEndpointGroup
{
    public const string Prefix = "/__test";
    public const string SecuredPrefix = "/__test-secured";
    public const string SecretMessage = "chuoi-bi-mat-noi-bo-khong-duoc-lo";
    public const string DomainErrorCode = "tutor.invalid_status";
    public const string DomainErrorMessage =
        "Chỉ hồ sơ đang chờ duyệt mới được duyệt hoặc từ chối.";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(Prefix).AllowAnonymous().ExcludeFromDescription();

        group.MapGet("/throw", IResult () => throw new InvalidOperationException(SecretMessage));

        group.MapGet(
            "/throw-domain",
            IResult () => throw new DomainException(DomainErrorCode, DomainErrorMessage)
        );

        group.MapGet(
            "/throw-concurrency",
            IResult () => throw new ConcurrencyConflictException("xmin lệch")
        );

        group.MapGet(
            "/throw-transient",
            IResult () => throw new TransientDatabaseConflictException("40P01")
        );

        group.MapGet(
            "/client-info",
            (HttpContext http) =>
                TypedResults.Ok(
                    new
                    {
                        ip = http.Connection.RemoteIpAddress?.ToString(),
                        scheme = http.Request.Scheme,
                    }
                )
        );

        group.MapPost("/echo", (EchoRequest request) => TypedResults.Ok(request));

        group.MapGet(
            "/result/not-found",
            () =>
                Result
                    .Failure(Error.NotFound("tutor_not_found", "Không tìm thấy gia sư."))
                    .ToHttpResult()
        );

        group.MapGet(
            "/result/validation",
            () =>
                Result
                    .Failure(
                        Error.Validation(
                            new Dictionary<string, string[]> { ["email"] = ["Email không hợp lệ."] }
                        )
                    )
                    .ToHttpResult()
        );

        // Không AllowAnonymous: kiểm tra FallbackPolicy và policy theo vai trò.
        var secured = app.MapGroup(SecuredPrefix).ExcludeFromDescription();
        secured.MapGet("/any", () => TypedResults.Ok());
        secured.MapGet("/admin", () => TypedResults.Ok()).RequireAuthorization(Policies.Admin);
        secured.MapGet("/tutor", () => TypedResults.Ok()).RequireAuthorization(Policies.Tutor);
        secured.MapGet("/student", () => TypedResults.Ok()).RequireAuthorization(Policies.Student);
    }

    public sealed record EchoRequest(string Name, int Age);
}
