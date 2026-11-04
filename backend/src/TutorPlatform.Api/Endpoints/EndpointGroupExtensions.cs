using System.Reflection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace TutorPlatform.Api.Endpoints;

public static class EndpointGroupExtensions
{
    /// <summary>Đăng ký (singleton) mọi lớp cụ thể cài <see cref="IEndpointGroup"/> trong assembly.</summary>
    public static IServiceCollection AddEndpointGroups(
        this IServiceCollection services,
        Assembly assembly
    )
    {
        ArgumentNullException.ThrowIfNull(assembly);

        var descriptors = assembly
            .DefinedTypes.Where(t =>
                t is { IsAbstract: false, IsInterface: false }
                && t.IsAssignableTo(typeof(IEndpointGroup))
            )
            .Select(t => ServiceDescriptor.Singleton(typeof(IEndpointGroup), t));

        services.TryAddEnumerable(descriptors);
        return services;
    }

    /// <summary>Map mọi <see cref="IEndpointGroup"/> đã đăng ký trong DI.</summary>
    public static WebApplication MapEndpointGroups(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        foreach (var group in app.Services.GetServices<IEndpointGroup>())
        {
            group.Map(app);
        }

        return app;
    }
}
