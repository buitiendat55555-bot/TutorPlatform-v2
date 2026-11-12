using Microsoft.AspNetCore.HttpOverrides;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Đọc <c>X-Forwarded-For</c>/<c>X-Forwarded-Proto</c> khi API chạy sau reverse proxy (Render, Cloudflare Tunnel) để
/// <c>RemoteIpAddress</c> là IP thật của client (rate limit theo IP, <c>vnp_IpAddr</c>, log) và scheme là https.
/// Chỉ bật khi <c>ForwardedHeaders:Enabled=true</c>.
/// RỦI RO: không biết trước IP của proxy nên không giới hạn <c>KnownProxies</c>/<c>KnownIPNetworks</c>; thay vào đó
/// <c>ForwardLimit=1</c> chỉ tin mục CUỐI CÙNG trong <c>X-Forwarded-For</c> (do proxy ngay trước API ghi thêm). Client
/// giả mạo header chỉ chèn được các mục phía trước, không đổi được mục cuối. Nếu API bị truy cập TRỰC TIẾP (không qua
/// proxy) thì header giả mạo có hiệu lực — chỉ bật cờ này ở môi trường mà mọi request đều đi qua proxy.
/// </summary>
public static class ForwardedHeadersSetup
{
    public const string EnabledKey = "ForwardedHeaders:Enabled";

    public static IServiceCollection AddConfiguredForwardedHeaders(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        if (!configuration.GetValue<bool>(EnabledKey))
        {
            return services;
        }

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders =
                ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.ForwardLimit = 1;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });
        return services;
    }

    public static IApplicationBuilder UseConfiguredForwardedHeaders(this WebApplication app) =>
        app.Configuration.GetValue<bool>(EnabledKey) ? app.UseForwardedHeaders() : app;
}
