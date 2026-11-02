using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace TutorPlatform.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Đăng ký dịch vụ hạ tầng (EF Core, Identity, dịch vụ ngoài) — bổ sung từ giai đoạn 1.</summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services;
    }
}
