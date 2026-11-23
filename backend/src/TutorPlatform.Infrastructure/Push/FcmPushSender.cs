using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Push;

/// <summary>
/// <see cref="IPushSender"/> qua FCM HTTP v1 (<c>POST https://fcm.googleapis.com/v1/projects/{id}/messages:send</c>), không
/// dùng SDK Firebase. Xác thực OAuth2 bằng JWT tự ký RS256 từ tài khoản dịch vụ (scope
/// <c>firebase.messaging</c>), access token được cache tới trước hạn 5 phút. Gửi tới mọi thiết bị của người nhận; token
/// FCM trả <c>404 NOT_FOUND</c>/<c>UNREGISTERED</c> thì bị xoá. Không bao giờ ghi token thiết bị, khoá hay access token vào log.
/// </summary>
public sealed partial class FcmPushSender : IPushSender, IDisposable
{
    public const string HttpClientName = "fcm";
    private const string Scope = "https://www.googleapis.com/auth/firebase.messaging";

    private static readonly JsonSerializerOptions DataJson = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClients;
    private readonly IServiceScopeFactory _scopes;
    private readonly TimeProvider _time;
    private readonly ILogger<FcmPushSender> _logger;
    private readonly FcmServiceAccount _account;
    private readonly string _projectId;
    private readonly string _sendBase;
    private readonly RSA _rsa;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _accessTokenExpiresAt;

    public FcmPushSender(
        IHttpClientFactory httpClients,
        IServiceScopeFactory scopes,
        IOptions<FcmOptions> options,
        TimeProvider time,
        ILogger<FcmPushSender> logger
    )
    {
        ArgumentNullException.ThrowIfNull(options);
        _httpClients = httpClients;
        _scopes = scopes;
        _time = time;
        _logger = logger;
        var fcm = options.Value;
        _account =
            FcmServiceAccount.Load(fcm)
            ?? throw new InvalidOperationException("Cấu hình Fcm:* không hợp lệ.");
        _projectId = string.IsNullOrWhiteSpace(fcm.ProjectId) ? _account.ProjectId! : fcm.ProjectId;
        _sendBase = fcm.SendBaseUrl.TrimEnd('/');
        _rsa = RSA.Create();
        _rsa.ImportFromPem(_account.PrivateKey);
    }

    public async Task SendAsync(
        Guid userId,
        PushMessage message,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(message);
        List<string> tokens;
        await using (var scope = _scopes.CreateAsyncScope())
        {
            tokens = await scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .DeviceTokens.AsNoTracking()
                .Where(d => d.UserId == userId)
                .Select(d => d.Token)
                .ToListAsync(cancellationToken);
        }

        if (tokens.Count == 0)
        {
            return;
        }

        var accessToken = await GetAccessTokenAsync(cancellationToken);
        foreach (var token in tokens)
        {
            try
            {
                await SendOneAsync(accessToken, token, message, cancellationToken);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                LogSendFailed(_logger, ex.GetType().Name, message.NotificationId);
            }
        }
    }

    public async Task SendOneAsync(
        string accessToken,
        string deviceToken,
        PushMessage message,
        CancellationToken cancellationToken
    )
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"{_sendBase}/v1/projects/{Uri.EscapeDataString(_projectId)}/messages:send"
        )
        {
            Content = JsonContent.Create(BuildPayload(deviceToken, message)),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await _httpClients
            .CreateClient(HttpClientName)
            .SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        if (IsUnregistered(response.StatusCode, body))
        {
            await DeleteTokenAsync(deviceToken, cancellationToken);
            LogTokenRemoved(_logger, message.NotificationId);
            return;
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            // Access token bị thu hồi/hết hạn sớm: lần gửi sau lấy token mới.
            _accessToken = null;
        }

        LogSendRejected(_logger, (int)response.StatusCode, message.NotificationId);
    }

    /// <summary>404 (<c>NOT_FOUND</c>) hoặc chi tiết lỗi <c>UNREGISTERED</c> ⇒ token không còn dùng được.</summary>
    public static bool IsUnregistered(HttpStatusCode status, string body)
    {
        if (status == HttpStatusCode.NotFound)
        {
            return true;
        }

        return status is HttpStatusCode.BadRequest or HttpStatusCode.Forbidden
            && body.Contains("UNREGISTERED", StringComparison.Ordinal);
    }

    public static object BuildPayload(string deviceToken, PushMessage message)
    {
        var data = new Dictionary<string, string>
        {
            ["notificationId"] = message.NotificationId.ToString("D", CultureInfo.InvariantCulture),
            ["type"] = message.Type.ToString(),
        };
        var element = JsonSerializer.SerializeToElement(message.Data, DataJson);
        foreach (var property in element.EnumerateObject())
        {
            if (property.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            {
                continue;
            }

            data[property.Name] =
                property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString()!
                    : property.Value.ToString();
        }

        return new
        {
            message = new
            {
                token = deviceToken,
                notification = new { title = message.Title, body = message.Body },
                data,
                android = new
                {
                    priority = "HIGH",
                    notification = new
                    {
                        tag = message.NotificationId.ToString("N", CultureInfo.InvariantCulture),
                    },
                },
            },
        };
    }

    private async Task DeleteTokenAsync(string deviceToken, CancellationToken cancellationToken)
    {
        var hash = Domain.Notifications.DeviceToken.HashOf(deviceToken);
        await using var scope = _scopes.CreateAsyncScope();
        await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .DeviceTokens.Where(d => d.TokenHash == hash)
            .ExecuteDeleteAsync(cancellationToken);
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        var now = _time.GetUtcNow();
        if (_accessToken is { } cached && now < _accessTokenExpiresAt - TimeSpan.FromMinutes(5))
        {
            return cached;
        }

        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            now = _time.GetUtcNow();
            if (_accessToken is { } again && now < _accessTokenExpiresAt - TimeSpan.FromMinutes(5))
            {
                return again;
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, _account.TokenUri)
            {
                Content = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                        ["assertion"] = BuildAssertion(now),
                    }
                ),
            };
            using var response = await _httpClients
                .CreateClient(HttpClientName)
                .SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Google OAuth2 từ chối cấp access token (HTTP {(int)response.StatusCode})."
                );
            }

            using var json = await JsonDocument.ParseAsync(
                await response.Content.ReadAsStreamAsync(cancellationToken),
                cancellationToken: cancellationToken
            );
            var token =
                json.RootElement.GetProperty("access_token").GetString()
                ?? throw new HttpRequestException("Phản hồi OAuth2 thiếu access_token.");
            var expiresIn = json.RootElement.TryGetProperty("expires_in", out var e)
                ? e.GetInt32()
                : 3600;
            _accessToken = token;
            _accessTokenExpiresAt = now.AddSeconds(expiresIn);
            return token;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    /// <summary>JWT RS256 (iss=client_email, scope, aud=token_uri, iat, exp ≤ 1 giờ) cho luồng jwt-bearer.</summary>
    public string BuildAssertion(DateTimeOffset now)
    {
        var header = Base64Url(Encoding.UTF8.GetBytes("""{"alg":"RS256","typ":"JWT"}"""));
        var claims = Base64Url(
            JsonSerializer.SerializeToUtf8Bytes(
                new
                {
                    iss = _account.ClientEmail,
                    scope = Scope,
                    aud = _account.TokenUri,
                    iat = now.ToUnixTimeSeconds(),
                    exp = now.AddMinutes(55).ToUnixTimeSeconds(),
                }
            )
        );
        var signingInput = $"{header}.{claims}";
        var signature = _rsa.SignData(
            Encoding.ASCII.GetBytes(signingInput),
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1
        );
        return $"{signingInput}.{Base64Url(signature)}";
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public void Dispose()
    {
        _rsa.Dispose();
        _tokenLock.Dispose();
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Gửi push FCM cho thông báo {NotificationId} lỗi mạng: {ErrorType}"
    )]
    private static partial void LogSendFailed(
        ILogger logger,
        string errorType,
        Guid notificationId
    );

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "FCM từ chối push cho thông báo {NotificationId}: HTTP {Status}"
    )]
    private static partial void LogSendRejected(ILogger logger, int status, Guid notificationId);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Đã xoá token thiết bị không còn hợp lệ khi gửi thông báo {NotificationId}"
    )]
    private static partial void LogTokenRemoved(ILogger logger, Guid notificationId);
}
