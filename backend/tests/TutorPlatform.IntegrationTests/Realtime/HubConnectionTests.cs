using System.Net;
using System.Net.Http.Headers;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Realtime;

/// <summary>Xác thực kết nối hub (R6) và ghi nhận presence (R7) qua HubConnection thật trên TestServer.</summary>
[Collection(DatabaseTestGroup.Name)]
public class HubConnectionTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static TheoryData<string> HubPaths =>
        [RealtimeHubPaths.Chat, RealtimeHubPaths.Notifications, RealtimeHubPaths.Classroom];

    private IPresenceTracker Presence => factory.Services.GetRequiredService<IPresenceTracker>();

    [Theory]
    [MemberData(nameof(HubPaths))]
    public async Task Connect_WithoutToken_IsRejected(string hubPath)
    {
        await using var connection = HubClient.Build(factory, hubPath, accessToken: null);

        var ex = await Should.ThrowAsync<HttpRequestException>(() => connection.StartAsync(Ct));

        ex.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(HubPaths))]
    public async Task Connect_WithExpiredToken_IsRejected(string hubPath)
    {
        var token = HubClient.ExpiredTokenFor(
            factory,
            Guid.CreateVersion7(),
            TimeSpan.FromMinutes(5)
        );
        await using var connection = HubClient.Build(factory, hubPath, token);

        var ex = await Should.ThrowAsync<HttpRequestException>(() => connection.StartAsync(Ct));

        ex.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Connect_WithTamperedOrGarbageToken_IsRejected()
    {
        var valid = HubClient.TokenFor(factory, Guid.CreateVersion7());
        // Đổi ký tự cuối của chữ ký → sai chữ ký.
        var tampered = valid[..^1] + (valid[^1] == 'A' ? 'B' : 'A');

        foreach (var token in new[] { tampered, "khong-phai-jwt" })
        {
            await using var connection = HubClient.Build(factory, RealtimeHubPaths.Chat, token);
            var ex = await Should.ThrowAsync<HttpRequestException>(() => connection.StartAsync(Ct));
            ex.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }
    }

    [Theory]
    [MemberData(nameof(HubPaths))]
    public async Task Connect_WithToken_Succeeds_AndPresenceIsTrackedPerHub(string hubPath)
    {
        var userId = Guid.CreateVersion7();
        var hub = hubPath switch
        {
            RealtimeHubPaths.Chat => RealtimeHub.Chat,
            RealtimeHubPaths.Notifications => RealtimeHub.Notifications,
            _ => RealtimeHub.Classroom,
        };

        var client = await HubClient.ConnectAsync(
            factory,
            hubPath,
            HubClient.TokenFor(factory, userId)
        );
        await using (client)
        {
            client.Connection.State.ShouldBe(
                Microsoft.AspNetCore.SignalR.Client.HubConnectionState.Connected
            );
            await HubClient.EventuallyAsync(
                () => Presence.IsConnected(hub, userId),
                "Presence chưa ghi nhận kết nối."
            );
            foreach (var other in Enum.GetValues<RealtimeHub>().Where(h => h != hub))
            {
                Presence.IsConnected(other, userId).ShouldBeFalse();
            }

            await client.Connection.StopAsync(Ct);
        }

        await HubClient.EventuallyAsync(
            () => !Presence.IsConnected(hub, userId),
            "Presence chưa gỡ kết nối sau khi ngắt."
        );
    }

    [Fact]
    public async Task MultipleConnections_SameUser_AreCounted()
    {
        var userId = Guid.CreateVersion7();
        var token = HubClient.TokenFor(factory, userId);

        await using var first = await HubClient.ConnectAsync(factory, RealtimeHubPaths.Chat, token);
        await using var second = await HubClient.ConnectAsync(
            factory,
            RealtimeHubPaths.Chat,
            token
        );
        await HubClient.EventuallyAsync(
            () => Presence.ConnectionCount(RealtimeHub.Chat, userId) == 2,
            "Chưa đếm đủ 2 kết nối."
        );

        await first.Connection.StopAsync(Ct);
        await HubClient.EventuallyAsync(
            () => Presence.ConnectionCount(RealtimeHub.Chat, userId) == 1,
            "Chưa gỡ kết nối thứ nhất."
        );
        Presence.IsConnected(RealtimeHub.Chat, userId).ShouldBeTrue();
    }

    [Fact]
    public async Task QueryAccessToken_IsAccepted_OnlyForHubPaths()
    {
        var token = HubClient.TokenFor(factory, Guid.CreateVersion7());
        using var client = factory.CreateClient();

        // Trình duyệt gửi token qua query cho WebSocket/SSE: negotiate của hub chấp nhận.
        using var negotiate = await client.PostAsync(
            $"/hubs/chat/negotiate?negotiateVersion=1&access_token={token}",
            content: null,
            Ct
        );
        negotiate.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var withoutToken = await client.PostAsync(
            "/hubs/chat/negotiate?negotiateVersion=1",
            content: null,
            Ct
        );
        withoutToken.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // REST API không đọc token từ URL.
        using var rest = await client.GetAsync($"/api/users/me?access_token={token}", Ct);
        rest.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task QueryAccessToken_IsIgnored_WhenAuthorizationHeaderPresent()
    {
        var token = HubClient.TokenFor(factory, Guid.CreateVersion7());
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/hubs/chat/negotiate?negotiateVersion=1&access_token={token}"
        );
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "sai");

        using var response = await client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}
