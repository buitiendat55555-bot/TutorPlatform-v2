using System.Collections.Concurrent;
using System.Reflection;
using System.Text.Json;
using System.Threading.Channels;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Client SignalR thật nối vào <c>TestServer</c> của <see cref="ApiFactory"/>. Transport Long Polling: mọi request đi qua
/// <c>HttpMessageHandler</c> của TestServer (WebSockets cần client WebSocket riêng của TestServer — không cần cho test
/// hợp đồng). Token gửi bằng header <c>Authorization</c> như client .NET thật. Mọi sự kiện trong
/// <see cref="RealtimeEventNames"/> được ghi lại để <see cref="WaitForAsync"/> chờ có timeout.
/// </summary>
public sealed class HubClient : IAsyncDisposable
{
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    /// <summary>Khoảng chờ để khẳng định KHÔNG có sự kiện.</summary>
    public static readonly TimeSpan QuietPeriod = TimeSpan.FromMilliseconds(700);

    private static readonly string[] EventNames = typeof(RealtimeEventNames)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral)
        .Select(f => (string)f.GetRawConstantValue()!)
        .ToArray();

    private readonly ConcurrentDictionary<string, Channel<JsonElement>> _events = new(
        StringComparer.Ordinal
    );

    private HubClient(HubConnection connection)
    {
        Connection = connection;
        foreach (var name in EventNames)
        {
            var channel = Channel.CreateUnbounded<JsonElement>();
            _events[name] = channel;
            connection.On<JsonElement>(name, payload => channel.Writer.TryWrite(payload.Clone()));
        }
    }

    public HubConnection Connection { get; }

    /// <summary>Dựng <see cref="HubConnection"/> (chưa start) tới <paramref name="hubPath"/>.</summary>
    public static HubConnection Build(ApiFactory factory, string hubPath, string? accessToken)
    {
        ArgumentNullException.ThrowIfNull(factory);
        var server = factory.Server;
        return new HubConnectionBuilder()
            .WithUrl(
                new Uri(server.BaseAddress, hubPath.TrimStart('/')),
                HttpTransportType.LongPolling,
                options =>
                {
                    options.HttpMessageHandlerFactory = _ => server.CreateHandler();
                    if (accessToken is not null)
                    {
                        options.AccessTokenProvider = () => Task.FromResult<string?>(accessToken);
                    }
                }
            )
            .Build();
    }

    /// <summary>Kết nối và trả client đã start (kết nối bị từ chối ⇒ ném <see cref="HttpRequestException"/>).</summary>
    public static async Task<HubClient> ConnectAsync(
        ApiFactory factory,
        string hubPath,
        string? accessToken
    )
    {
        var client = new HubClient(Build(factory, hubPath, accessToken));
        try
        {
            await client.Connection.StartAsync(TestContext.Current.CancellationToken);
        }
        catch
        {
            await client.DisposeAsync();
            throw;
        }

        return client;
    }

    /// <summary>Chờ sự kiện <paramref name="eventName"/> (thoả <paramref name="predicate"/>, nếu có) trong thời hạn.</summary>
    public async Task<JsonElement> WaitForAsync(
        string eventName,
        Func<JsonElement, bool>? predicate = null,
        TimeSpan? timeout = null
    )
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        cts.CancelAfter(timeout ?? DefaultTimeout);
        var reader = _events[eventName].Reader;
        try
        {
            while (true)
            {
                var payload = await reader.ReadAsync(cts.Token);
                if (predicate is null || predicate(payload))
                {
                    return payload;
                }
            }
        }
        catch (OperationCanceledException)
            when (!TestContext.Current.CancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"Không nhận được sự kiện '{eventName}' sau {(timeout ?? DefaultTimeout).TotalSeconds} giây."
            );
        }
    }

    /// <summary>Khẳng định không có sự kiện <paramref name="eventName"/> nào tới trong <see cref="QuietPeriod"/>.</summary>
    public async Task ShouldNotReceiveAsync(string eventName, TimeSpan? window = null)
    {
        await Task.Delay(window ?? QuietPeriod, TestContext.Current.CancellationToken);
        _events[eventName]
            .Reader.TryRead(out var payload)
            .ShouldBeFalse($"Không mong nhận '{eventName}' nhưng nhận: {payload}");
    }

    public async ValueTask DisposeAsync() => await Connection.DisposeAsync();

    /// <summary>Access token hợp lệ cho <paramref name="userId"/> (không cần bản ghi người dùng).</summary>
    public static string TokenFor(ApiFactory factory, Guid userId, string role = "Student")
    {
        ArgumentNullException.ThrowIfNull(factory);
        using var scope = factory.Services.CreateScope();
        return scope
            .ServiceProvider.GetRequiredService<ITokenService>()
            .CreateAccessToken(
                new UserAccount(
                    userId,
                    $"{userId:N}@example.com",
                    "Người dùng hub",
                    [role],
                    EmailConfirmed: true,
                    IsLockedOut: false,
                    factory.Time.GetUtcNow()
                )
            )
            .Token;
    }

    /// <summary>
    /// Token học viên còn hạn <paramref name="lifetime"/> — cho test tiến đồng hồ giả quá 15 phút mà vẫn giữ kết nối hub
    /// (hub bật CloseOnAuthenticationExpiration: token thường hết hạn thì kết nối bị đóng, chạy đua với sự kiện cần chờ).
    /// </summary>
    public static string StudentTokenValidFor(ApiFactory factory, Guid userId, TimeSpan lifetime) =>
        SignedStudentToken(factory, userId, factory.Time.GetUtcNow() + lifetime);

    /// <summary>Token ký đúng khoá nhưng đã hết hạn từ <paramref name="expiredFor"/> trước (vượt lệch đồng hồ cho phép).</summary>
    public static string ExpiredTokenFor(ApiFactory factory, Guid userId, TimeSpan expiredFor)
    {
        ArgumentNullException.ThrowIfNull(factory);
        return SignedStudentToken(factory, userId, factory.Time.GetUtcNow().Subtract(expiredFor));
    }

    private static string SignedStudentToken(
        ApiFactory factory,
        Guid userId,
        DateTimeOffset expires
    )
    {
        ArgumentNullException.ThrowIfNull(factory);
        var jwt = factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        var now = factory.Time.GetUtcNow();
        return new JsonWebTokenHandler().CreateToken(
            new SecurityTokenDescriptor
            {
                Issuer = jwt.Issuer,
                Audience = jwt.Audience,
                Claims = new Dictionary<string, object>
                {
                    [JwtRegisteredClaimNames.Sub] = userId.ToString(),
                    [JwtTokenService.RoleClaim] = "Student",
                },
                IssuedAt = now.AddHours(-1).UtcDateTime,
                NotBefore = now.AddHours(-1).UtcDateTime,
                Expires = expires.UtcDateTime,
                SigningCredentials = new SigningCredentials(
                    JwtTokenService.CreateSigningKey(jwt.SigningKey),
                    SecurityAlgorithms.HmacSha256
                ),
            }
        );
    }

    /// <summary>Chờ điều kiện (vd. presence cập nhật sau handshake) thành đúng trong thời hạn.</summary>
    public static async Task EventuallyAsync(Func<bool> condition, string because)
    {
        ArgumentNullException.ThrowIfNull(condition);
        var deadline = DateTime.UtcNow + DefaultTimeout;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
            {
                throw new TimeoutException(because);
            }

            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }
}
