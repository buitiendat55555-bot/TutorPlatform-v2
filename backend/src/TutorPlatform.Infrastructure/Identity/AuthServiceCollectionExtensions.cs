using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using TutorPlatform.Application.Admin.Users.Abstractions;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Infrastructure.Authorization;
using TutorPlatform.Infrastructure.Email;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Identity;

/// <summary>Identity, JWT bearer, phân quyền và email.</summary>
public static class AuthServiceCollectionExtensions
{
    /// <summary>Lệch đồng hồ cho phép khi kiểm tra hạn access token.</summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);

    public static IServiceCollection AddAuthInfrastructure(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddDataProtection().SetApplicationName("TutorPlatform");

        services
            .AddIdentityCore<AppUser>(options =>
            {
                // Mật khẩu: ≥ 8 ký tự, có chữ số (+ chữ cái qua LetterRequiredPasswordValidator). Không bắt chữ hoa
                // hay ký tự đặc biệt — độ dài quan trọng hơn (NIST SP 800-63B).
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredUniqueChars = 1;

                // Tên đăng nhập = email (đã kiểm tra định dạng ở validator) → không giới hạn ký tự.
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = string.Empty;

                options.SignIn.RequireConfirmedEmail = true;

                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

                options.Tokens.PasswordResetTokenProvider = PasswordResetTokenProvider.ProviderName;
            })
            .AddRoles<AppRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddErrorDescriber<VietnameseIdentityErrorDescriber>()
            .AddPasswordValidator<LetterRequiredPasswordValidator>()
            .AddDefaultTokenProviders()
            .AddTokenProvider<PasswordResetTokenProvider>(PasswordResetTokenProvider.ProviderName);

        services
            .AddOptions<JwtOptions>()
            .BindConfiguration(JwtOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddMemoryCache();
        services.AddSingleton<ISecurityStampLookup, EfSecurityStampLookup>();
        services.AddSingleton<AccessTokenStatusChecker>();
        services.AddSingleton<IAccessTokenInvalidator>(sp =>
            sp.GetRequiredService<AccessTokenStatusChecker>()
        );

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>, TimeProvider>(
                (bearer, jwtOptions, timeProvider) =>
                    ConfigureJwtBearer(bearer, jwtOptions.Value, timeProvider)
            );

        services
            .AddAuthorizationBuilder()
            .AddPolicy(Policies.Student, p => p.RequireRole(Policies.Student))
            .AddPolicy(Policies.Tutor, p => p.RequireRole(Policies.Tutor))
            .AddPolicy(Policies.Admin, p => p.RequireRole(Policies.Admin))
            .AddPolicy(Policies.WalletUser, p => p.RequireRole(Policies.Student, Policies.Tutor))
            .AddPolicy(Policies.ChatUser, p => p.RequireRole(Policies.Student, Policies.Tutor))
            .AddPolicy(Policies.AiUser, p => p.RequireRole(Policies.Student, Policies.Tutor))
            .AddPolicy(
                Policies.AssignmentUser,
                p => p.RequireRole(Policies.Student, Policies.Tutor)
            )
            .AddPolicy(
                Policies.GroupClassUser,
                p => p.RequireRole(Policies.Student, Policies.Tutor)
            )
            // Mặc định mọi endpoint cần đăng nhập; endpoint công khai phải AllowAnonymous() rõ ràng.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddScoped<IIdentityService, IdentityService>();
        services.AddScoped<IUserReadService, UserReadService>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());

        // Không ValidateOnStart: ClientIds rỗng là hợp lệ (tắt đăng nhập Google).
        services.AddOptions<GoogleAuthOptions>().BindConfiguration(GoogleAuthOptions.SectionName);
        services.AddSingleton<IGoogleTokenVerifier, GoogleTokenVerifier>();

        services
            .AddOptions<AppOptions>()
            .BindConfiguration(AppOptions.SectionName)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<AppOptions>, AppOptionsValidator>();
        services
            .AddOptions<SmtpOptions>()
            .BindConfiguration(SmtpOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();
        services.AddSingleton<IEmailTemplates, EmailTemplates>();
        services
            .AddOptions<EmailDispatchOptions>()
            .BindConfiguration(EmailDispatchOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<EmailOutbox>();
        services.AddSingleton<IEmailTransport, SmtpEmailSender>();
        // Use case gọi IEmailSender → chỉ xếp hàng, trả về ngay; dispatcher nền gửi thật qua SMTP.
        services.AddSingleton<IEmailSender, QueuedEmailSender>();
        services.AddHostedService<EmailDispatcherBackgroundService>();

        return services;
    }

    public static void ConfigureJwtBearer(
        JwtBearerOptions bearer,
        JwtOptions jwt,
        TimeProvider timeProvider
    )
    {
        ArgumentNullException.ThrowIfNull(bearer);
        ArgumentNullException.ThrowIfNull(jwt);
        ArgumentNullException.ThrowIfNull(timeProvider);

        // Giữ nguyên tên claim (sub, role...) thay vì đổi sang URI kiểu WS-Federation.
        bearer.MapInboundClaims = false;
        bearer.TimeProvider = timeProvider;
        bearer.Events = new JwtBearerEvents
        {
            OnMessageReceived = ReadHubAccessTokenFromQuery,
            // Cùng scheme cho REST và SignalR (token qua query access_token) nên một chỗ kiểm tra thu hồi là đủ.
            OnTokenValidated = AccessTokenStatusChecker.OnTokenValidated,
        };
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = JwtTokenService.CreateSigningKey(jwt.SigningKey),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidateLifetime = true,
            RequireExpirationTime = true,
            ClockSkew = ClockSkew,
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = JwtTokenService.RoleClaim,
            // Kiểm tra hạn theo TimeProvider của ứng dụng (test dùng FakeTimeProvider) thay vì DateTime.UtcNow.
            LifetimeValidator = (notBefore, expires, _, parameters) =>
                IsWithinLifetime(
                    notBefore,
                    expires,
                    timeProvider.GetUtcNow(),
                    parameters.ClockSkew
                ),
        };
    }

    /// <summary>
    /// Trình duyệt không đặt được header <c>Authorization</c> cho WebSocket/Server-Sent Events nên client SignalR gửi
    /// token qua query <c>access_token</c>. Chỉ chấp nhận cho đường dẫn hub (<see cref="HubPathPrefix"/>) và khi request
    /// không kèm header — REST API vẫn bắt buộc header (token trong URL dễ lọt vào log/lịch sử).
    /// </summary>
    public static Task ReadHubAccessTokenFromQuery(MessageReceivedContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var request = context.HttpContext.Request;
        if (
            request.Path.StartsWithSegments(HubPathPrefix, StringComparison.OrdinalIgnoreCase)
            // negotiate là POST thường: client SignalR gửi header Authorization; query chỉ cần cho WebSocket/SSE (L2).
            && !request.Path.Value!.EndsWith("/negotiate", StringComparison.OrdinalIgnoreCase)
            && !request.Headers.ContainsKey(HeaderNames.Authorization)
        )
        {
            var token = request.Query[AccessTokenQueryParameter].ToString();
            if (!string.IsNullOrEmpty(token))
            {
                context.Token = token;
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>Tiền tố đường dẫn của mọi hub SignalR.</summary>
    public const string HubPathPrefix = "/hubs";

    public const string AccessTokenQueryParameter = "access_token";

    public static bool IsWithinLifetime(
        DateTime? notBefore,
        DateTime? expires,
        DateTimeOffset now,
        TimeSpan clockSkew
    )
    {
        if (expires is null)
        {
            return false;
        }

        var utcNow = now.UtcDateTime;
        if (notBefore is { } nbf && nbf > utcNow + clockSkew)
        {
            return false;
        }

        return expires.Value > utcNow - clockSkew;
    }
}
