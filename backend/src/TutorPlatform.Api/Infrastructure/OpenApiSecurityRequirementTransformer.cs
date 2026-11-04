using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Đánh dấu yêu cầu Bearer cho operation cần đăng nhập. FallbackPolicy bắt đăng nhập mọi endpoint, nên mọi operation
/// không có <see cref="IAllowAnonymous"/> đều cần token.
/// </summary>
public sealed class OpenApiSecurityRequirementTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(context);

        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAllowAnonymous>().Any())
        {
            return Task.CompletedTask;
        }

        operation.Security ??= [];
        operation.Security.Add(
            new OpenApiSecurityRequirement
            {
                [
                    new OpenApiSecuritySchemeReference(
                        OpenApiBearerTransformer.SchemeName,
                        context.Document
                    )
                ] = [],
            }
        );
        return Task.CompletedTask;
    }
}
