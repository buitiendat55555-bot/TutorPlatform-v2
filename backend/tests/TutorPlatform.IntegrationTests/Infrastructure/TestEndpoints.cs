using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using TutorPlatform.Api.Endpoints;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Endpoint chỉ tồn tại trong test (đăng ký qua DI ở <see cref="ApiFactory"/>), dùng để kiểm tra
/// xử lý lỗi toàn cục. Không nằm trong code production.
/// </summary>
public sealed class TestEndpoints : IEndpointGroup
{
    public const string Prefix = "/__test";
    public const string SecretMessage = "chuoi-bi-mat-noi-bo-khong-duoc-lo";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(Prefix).AllowAnonymous().ExcludeFromDescription();

        group.MapGet("/throw", IResult () => throw new InvalidOperationException(SecretMessage));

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
    }

    public sealed record EchoRequest(string Name, int Age);
}
