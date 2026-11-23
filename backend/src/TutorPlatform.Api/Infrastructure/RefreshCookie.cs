using Microsoft.Extensions.Options;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Auth.Logout;
using TutorPlatform.Application.Auth.RefreshToken;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Cấu hình <c>Auth:RefreshCookie</c>: giao refresh token cho WEB qua cookie HttpOnly thay vì body (ADR 0017).
/// Mặc định TẮT. Mobile và client không gửi <c>X-Client: web</c> luôn dùng body như cũ.
/// </summary>
public sealed class RefreshCookieOptions
{
    public const string SectionName = "Auth:RefreshCookie";

    public bool Enabled { get; set; }

    public string Name { get; set; } = "tp_rt";

    /// <summary><c>Lax</c> (mặc định), <c>Strict</c> hoặc <c>None</c> (cross-site; bắt buộc Secure).</summary>
    public string SameSite { get; set; } = "Lax";

    /// <summary>Đường dẫn hẹp: trình duyệt chỉ gửi cookie tới <c>/api/auth/*</c>.</summary>
    public string Path { get; set; } = "/api/auth";

    public string? Domain { get; set; }

    /// <summary>Để trống = tự động: Secure ở mọi môi trường trừ Development/Testing.</summary>
    public bool? Secure { get; set; }
}

public sealed class RefreshCookieOptionsValidator(
    IConfiguration configuration,
    IHostEnvironment env
) : IValidateOptions<RefreshCookieOptions>
{
    public ValidateOptionsResult Validate(string? name, RefreshCookieOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var errors = new List<string>();
        if (
            !Enum.TryParse<SameSiteMode>(options.SameSite, true, out var sameSite)
            || sameSite == SameSiteMode.Unspecified
        )
        {
            errors.Add("Auth:RefreshCookie:SameSite phải là Lax, Strict hoặc None.");
        }

        if (sameSite == SameSiteMode.None && !RefreshCookieService.IsSecure(options, env))
        {
            errors.Add(
                "Auth:RefreshCookie:SameSite=None bắt buộc cookie Secure (đặt Auth:RefreshCookie:Secure=true)."
            );
        }

        if (
            string.IsNullOrWhiteSpace(options.Name)
            || options.Name.Any(c => c <= ' ' || ";=,\"\\".Contains(c))
        )
        {
            errors.Add("Auth:RefreshCookie:Name không hợp lệ.");
        }

        if (!options.Path.StartsWith('/'))
        {
            errors.Add("Auth:RefreshCookie:Path phải bắt đầu bằng '/'.");
        }

        var origins = RefreshCookieService.ReadOrigins(configuration);
        if (origins.Count == 0 || origins.Contains("*"))
        {
            errors.Add(
                "Auth:RefreshCookie:Enabled=true yêu cầu Cors:AllowedOrigins liệt kê rõ từng origin (không để trống, không dùng '*')."
            );
        }

        return errors.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(errors);
    }
}

/// <summary>Đọc/ghi/xoá cookie refresh token và kiểm tra yêu cầu có phải từ web được phép (CSRF).</summary>
public sealed class RefreshCookieService
{
    public const string ClientHeader = "X-Client";
    public const string WebClient = "web";

    private readonly RefreshCookieOptions _options;
    private readonly bool _secure;
    private readonly SameSiteMode _sameSite;
    private readonly HashSet<string> _origins;

    public RefreshCookieService(
        IOptions<RefreshCookieOptions> options,
        IConfiguration configuration,
        IHostEnvironment env
    )
    {
        _options = options.Value;
        _secure = IsSecure(_options, env);
        _sameSite = Enum.TryParse<SameSiteMode>(_options.SameSite, true, out var mode)
            ? mode
            : SameSiteMode.Lax;
        _origins = ReadOrigins(configuration);
    }

    public static bool IsSecure(RefreshCookieOptions options, IHostEnvironment env) =>
        options.Secure
        ?? !(
            env.IsDevelopment()
            || env.IsEnvironment(ApiServiceCollectionExtensions.TestingEnvironment)
        );

    public static HashSet<string> ReadOrigins(IConfiguration configuration) =>
        (
            configuration.GetSection(ApiServiceCollectionExtensions.CorsOriginsKey).Get<string[]>()
            ?? []
        )
            .Select(NormalizeOrigin)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static string NormalizeOrigin(string origin) => origin.Trim().TrimEnd('/');

    public bool Enabled => _options.Enabled;

    /// <summary>Bật cờ VÀ client tự nhận là web. Mobile/không header → false → hành vi cũ (body).</summary>
    public bool IsWebRequest(HttpContext http) =>
        _options.Enabled
        && string.Equals(
            http.Request.Headers[ClientHeader].ToString(),
            WebClient,
            StringComparison.OrdinalIgnoreCase
        );

    /// <summary>Origin có trong <c>Cors:AllowedOrigins</c> (so khớp chính xác, không có ký tự đại diện).</summary>
    public bool IsAllowedOrigin(string origin) => _origins.Contains(NormalizeOrigin(origin));

    public string? Read(HttpContext http) =>
        http.Request.Cookies.TryGetValue(_options.Name, out var value)
        && !string.IsNullOrWhiteSpace(value)
            ? value
            : null;

    public void Append(HttpContext http, string refreshToken, DateTimeOffset expiresAt) =>
        http.Response.Cookies.Append(_options.Name, refreshToken, Build(expiresAt));

    public void Delete(HttpContext http) =>
        http.Response.Cookies.Delete(_options.Name, Build(null));

    private CookieOptions Build(DateTimeOffset? expiresAt) =>
        new()
        {
            HttpOnly = true,
            Secure = _secure,
            SameSite = _sameSite,
            Path = _options.Path,
            Domain = string.IsNullOrWhiteSpace(_options.Domain) ? null : _options.Domain,
            Expires = expiresAt,
            IsEssential = true,
        };
}

public enum RefreshCookieKind
{
    /// <summary>Login/Google: trả refresh token mới → chuyển vào cookie.</summary>
    Issue,

    /// <summary>Refresh: đọc token từ cookie nếu body trống, xoay vòng cập nhật cookie.</summary>
    Refresh,

    /// <summary>Logout: đọc token từ cookie nếu body trống, luôn xoá cookie.</summary>
    Logout,
}

/// <summary>
/// Endpoint filter bọc các endpoint auth có thể dùng cookie. Chỉ hoạt động khi <see cref="RefreshCookieService.IsWebRequest"/>;
/// ngoài ra chuyển thẳng (mobile/tắt cờ giữ nguyên hành vi). Chống CSRF: header tuỳ chỉnh <c>X-Client</c> (buộc preflight
/// CORS) + <c>Origin</c> phải nằm trong <c>Cors:AllowedOrigins</c>; khi DÙNG cookie để xác thực (refresh/logout body
/// trống) thì <c>Origin</c> là bắt buộc.
/// </summary>
public sealed class RefreshCookieFilter(RefreshCookieService cookies, RefreshCookieKind kind)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var http = context.HttpContext;
        if (!cookies.IsWebRequest(http))
        {
            return await next(context);
        }

        var origin = http.Request.Headers.Origin.ToString();
        if (origin.Length > 0 && !cookies.IsAllowedOrigin(origin))
        {
            return AuthErrors.CookieRequestRejected.ToProblem();
        }

        if (kind != RefreshCookieKind.Issue)
        {
            var bodyToken = BodyToken(context);
            if (string.IsNullOrWhiteSpace(bodyToken))
            {
                if (origin.Length == 0)
                {
                    return AuthErrors.CookieRequestRejected.ToProblem();
                }

                var fromCookie = cookies.Read(http) ?? string.Empty;
                context.Arguments[TokenArgumentIndex(context)] =
                    kind == RefreshCookieKind.Refresh
                        ? new RefreshTokenCommand(fromCookie)
                        : new LogoutCommand(fromCookie);
            }
        }

        var result = await next(context);

        switch (kind)
        {
            case RefreshCookieKind.Logout:
                cookies.Delete(http);
                break;
            case RefreshCookieKind.Issue
            or RefreshCookieKind.Refresh
                when result is IValueHttpResult { Value: AuthResponse auth }:
                cookies.Append(http, auth.RefreshToken, auth.RefreshTokenExpiresAt);
                // Refresh token không đi qua JavaScript: body để trống (JS không cần và không nên thấy).
                return TypedResults.Ok(auth with { RefreshToken = string.Empty });
            case RefreshCookieKind.Refresh
                when result
                    is IStatusCodeHttpResult { StatusCode: StatusCodes.Status401Unauthorized }:
                cookies.Delete(http); // cookie đã chết: đừng để nó nằm lại
                break;
        }

        return result;
    }

    private static int TokenArgumentIndex(EndpointFilterInvocationContext context)
    {
        for (var i = 0; i < context.Arguments.Count; i++)
        {
            if (context.Arguments[i] is RefreshTokenCommand or LogoutCommand or null)
            {
                return i;
            }
        }

        throw new InvalidOperationException("Endpoint không có tham số body refresh token.");
    }

    private static string? BodyToken(EndpointFilterInvocationContext context) =>
        context.Arguments[TokenArgumentIndex(context)] switch
        {
            RefreshTokenCommand r => r.RefreshToken,
            LogoutCommand l => l.RefreshToken,
            _ => null,
        };
}

public static class RefreshCookieExtensions
{
    public static IServiceCollection AddRefreshCookie(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services
            .AddOptions<RefreshCookieOptions>()
            .Bind(configuration.GetSection(RefreshCookieOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<
            IValidateOptions<RefreshCookieOptions>,
            RefreshCookieOptionsValidator
        >();
        services.AddSingleton<RefreshCookieService>();
        return services;
    }

    public static RouteHandlerBuilder WithRefreshCookie(
        this RouteHandlerBuilder builder,
        RefreshCookieKind kind
    ) =>
        builder.AddEndpointFilterFactory(
            (factoryContext, next) =>
            {
                var filter = new RefreshCookieFilter(
                    factoryContext.ApplicationServices.GetRequiredService<RefreshCookieService>(),
                    kind
                );
                return invocationContext => filter.InvokeAsync(invocationContext, next);
            }
        );
}
