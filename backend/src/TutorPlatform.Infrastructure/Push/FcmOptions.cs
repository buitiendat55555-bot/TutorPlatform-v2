using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Infrastructure.Realtime;

namespace TutorPlatform.Infrastructure.Push;

/// <summary>Nhà cung cấp push (<c>Push:Provider</c>).</summary>
public enum PushProvider
{
    /// <summary>Không gửi gì (mặc định).</summary>
    None,

    /// <summary>Firebase Cloud Messaging (HTTP v1).</summary>
    Fcm,
}

public sealed class PushOptions
{
    public const string SectionName = "Push";

    public PushProvider Provider { get; set; } = PushProvider.None;
}

/// <summary>
/// Cấu hình FCM (<c>Fcm</c>). Thông tin tài khoản dịch vụ CHỈ qua biến môi trường: <c>Fcm__ServiceAccountJson</c> (nội dung
/// JSON) hoặc <c>Fcm__ServiceAccountPath</c> (đường dẫn tệp, vd. Secret File của Render). Không commit, không log.
/// </summary>
public sealed class FcmOptions
{
    public const string SectionName = "Fcm";

    /// <summary>Id dự án Firebase; bỏ trống ⇒ lấy <c>project_id</c> trong JSON tài khoản dịch vụ.</summary>
    public string? ProjectId { get; set; }

    public string? ServiceAccountJson { get; set; }

    public string? ServiceAccountPath { get; set; }

    /// <summary>Gốc API FCM (đổi để test).</summary>
    public string SendBaseUrl { get; set; } = "https://fcm.googleapis.com";

    public override string ToString() => "FcmOptions(***)";
}

/// <summary>Phần cần thiết của JSON tài khoản dịch vụ Google; <see cref="ToString"/> không lộ khoá.</summary>
public sealed class FcmServiceAccount
{
    public const string DefaultTokenUri = "https://oauth2.googleapis.com/token";

    private FcmServiceAccount(
        string clientEmail,
        string privateKey,
        string tokenUri,
        string? projectId
    )
    {
        ClientEmail = clientEmail;
        PrivateKey = privateKey;
        TokenUri = tokenUri;
        ProjectId = projectId;
    }

    public string ClientEmail { get; }

    public string PrivateKey { get; }

    public string TokenUri { get; }

    public string? ProjectId { get; }

    public override string ToString() => $"FcmServiceAccount({ClientEmail})";

    /// <summary>Đọc từ JSON hoặc tệp; <c>null</c> nếu thiếu/sai (khoá RSA phải nhập được, <c>token_uri</c> phải https).</summary>
    public static FcmServiceAccount? Load(FcmOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        string? json = options.ServiceAccountJson;
        if (
            string.IsNullOrWhiteSpace(json)
            && !string.IsNullOrWhiteSpace(options.ServiceAccountPath)
        )
        {
            try
            {
                json = File.ReadAllText(options.ServiceAccountPath);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return null;
            }
        }

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            var email = Read(root, "client_email");
            var key = Read(root, "private_key");
            var tokenUri = Read(root, "token_uri") ?? DefaultTokenUri;
            if (
                email is null
                || key is null
                || !Uri.TryCreate(tokenUri, UriKind.Absolute, out var uri)
                || uri.Scheme != Uri.UriSchemeHttps
            )
            {
                return null;
            }

            using var rsa = RSA.Create();
            rsa.ImportFromPem(key);
            return new FcmServiceAccount(email, key, tokenUri, Read(root, "project_id"));
        }
        catch (Exception ex)
            when (ex is JsonException or ArgumentException or CryptographicException)
        {
            return null;
        }
    }

    private static string? Read(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object
        && root.TryGetProperty(name, out var value)
        && value.ValueKind == JsonValueKind.String
        && !string.IsNullOrWhiteSpace(value.GetString())
            ? value.GetString()
            : null;
}

public static class PushServiceCollectionExtensions
{
    /// <summary>
    /// Push theo <c>Push:Provider</c> (mặc định None ⇒ <see cref="NoOpPushSender"/>). <c>Fcm</c> cần tài khoản dịch vụ hợp lệ
    /// và id dự án, nếu không API không khởi động.
    /// </summary>
    public static IServiceCollection AddPush(this IServiceCollection services)
    {
        services
            .AddOptions<PushOptions>()
            .BindConfiguration(PushOptions.SectionName)
            .Validate(o => Enum.IsDefined(o.Provider), "Push:Provider phải là None hoặc Fcm.")
            .ValidateOnStart();
        services
            .AddOptions<FcmOptions>()
            .BindConfiguration(FcmOptions.SectionName)
            .Validate<IOptions<PushOptions>>(
                (o, push) =>
                    push.Value.Provider != PushProvider.Fcm
                    || (
                        FcmServiceAccount.Load(o) is { } account
                        && (
                            !string.IsNullOrWhiteSpace(o.ProjectId) || account.ProjectId is not null
                        )
                        && Uri.TryCreate(o.SendBaseUrl, UriKind.Absolute, out _)
                    ),
                "Push:Provider = Fcm cần Fcm__ServiceAccountJson hoặc Fcm__ServiceAccountPath (JSON tài khoản dịch vụ "
                    + "hợp lệ, có client_email + private_key) và Fcm:ProjectId (hoặc project_id trong JSON)."
            )
            .ValidateOnStart();

        services.AddHttpClient(
            FcmPushSender.HttpClientName,
            client => client.Timeout = TimeSpan.FromSeconds(15)
        );
        services.TryAddSingleton<IPushSender>(sp =>
            sp.GetRequiredService<IOptions<PushOptions>>().Value.Provider == PushProvider.Fcm
                ? ActivatorUtilities.CreateInstance<FcmPushSender>(sp)
                : ActivatorUtilities.CreateInstance<NoOpPushSender>(sp)
        );
        return services;
    }
}
