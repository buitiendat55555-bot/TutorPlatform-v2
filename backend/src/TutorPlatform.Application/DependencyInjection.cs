using Microsoft.Extensions.DependencyInjection;

namespace TutorPlatform.Application;

public static class DependencyInjection
{
    /// <summary>Đăng ký dịch vụ của lớp Application (handler, validator) — bổ sung từ giai đoạn 1.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        return services;
    }
}
