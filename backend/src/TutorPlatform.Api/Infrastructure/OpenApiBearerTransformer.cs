using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Thêm security scheme <c>Bearer</c> (JWT trong header Authorization) vào tài liệu OpenAPI để Scalar
/// và client sinh từ OpenAPI biết cách gửi access token.
/// </summary>
public sealed class OpenApiBearerTransformer : IOpenApiDocumentTransformer
{
    public const string SchemeName = "Bearer";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(document);

        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "Access token JWT (hạn 15 phút) lấy từ /api/auth/login.",
        };

        return Task.CompletedTask;
    }
}
