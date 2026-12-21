using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Focus;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Focus;

/// <summary>
/// Chế độ tập trung qua API: chỉ học viên; xong khi đủ 25 phút theo đồng hồ máy chủ (đồng hồ giả), cộng 15 XP một lần,
/// trần 4 phiên có XP mỗi ngày, héo khi rời app, mở phiên mới làm héo phiên cũ, quá hạn ⇒ héo, phiên người khác 404.
/// </summary>
public class FocusTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task<HttpClient> StudentClientAsync()
    {
        var id = await Factory.CreateUserAsync($"hv-{Guid.NewGuid():N}@example.com", Roles.Student);
        return ClientFor(id, Roles.Student);
    }

    private readonly List<(HttpClient Client, Guid UserId, string Role)> _clients = [];

    private HttpClient ClientFor(Guid userId, string role)
    {
        var client = Factory.CreateClient();
        _clients.Add((client, userId, role));
        Authorize(client, userId, role);
        return client;
    }

    private void Authorize(HttpClient client, Guid userId, string role) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            Factory.TokenFor(userId, role)
        );

    /// <summary>Tiến đồng hồ giả rồi cấp lại token (access token hết hạn sau 15 phút).</summary>
    private void Advance(TimeSpan by)
    {
        Factory.Time.Advance(by);
        foreach (var (client, userId, role) in _clients)
        {
            Authorize(client, userId, role);
        }
    }

    private static async Task<JsonElement> OkAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, text);
        using var json = JsonDocument.Parse(text);
        return json.RootElement.Clone();
    }

    private static async Task ProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        var text = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(status, text);
        using var json = JsonDocument.Parse(text);
        json.RootElement.GetProperty("code").GetString().ShouldBe(code, text);
    }

    private static async Task<Guid> StartAsync(HttpClient client)
    {
        using var r = await client.PostAsync("/api/focus/sessions", null, Ct);
        return (await OkAsync(r)).GetProperty("id").GetGuid();
    }

    private static Task<HttpResponseMessage> CompleteAsync(HttpClient client, Guid id) =>
        client.PostAsync($"/api/focus/sessions/{id}/complete", null, Ct);

    private static Task<HttpResponseMessage> WiltAsync(HttpClient client, Guid id) =>
        client.PostAsync($"/api/focus/sessions/{id}/wilt", null, Ct);

    private static async Task<JsonElement> MeAsync(HttpClient client)
    {
        using var r = await client.GetAsync("/api/focus/me", Ct);
        return await OkAsync(r);
    }

    private async Task<int> XpRowsAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.XpEvents.CountAsync(e => e.Kind == XpKind.FocusCompleted, Ct);
    }

    /// <summary>Chạy trọn một phiên (tiến đồng hồ 25 phút) và trả JSON xác nhận.</summary>
    private async Task<JsonElement> FullSessionAsync(HttpClient client)
    {
        var id = await StartAsync(client);
        Advance(FocusRules.Duration);
        using var r = await CompleteAsync(client, id);
        return await OkAsync(r);
    }

    [Fact]
    public async Task Anonymous_401_Tutor_403()
    {
        using var anon = Factory.CreateClient();
        using var r1 = await anon.GetAsync("/api/focus/me", Ct);
        r1.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        var tutorId = await Factory.CreateUserAsync(
            $"gs-{Guid.NewGuid():N}@example.com",
            Roles.Tutor
        );
        using var tutor = ClientFor(tutorId, Roles.Tutor);
        using var r2 = await tutor.PostAsync("/api/focus/sessions", null, Ct);
        r2.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task FullSession_Awards15XpOnce_AndShowsInSummary()
    {
        using var client = await StudentClientAsync();
        var id = await StartAsync(client);
        (await MeAsync(client)).GetProperty("running").GetProperty("id").GetGuid().ShouldBe(id);

        Advance(FocusRules.Duration);
        using var r = await CompleteAsync(client, id);
        var done = await OkAsync(r);

        done.GetProperty("xpAwarded").GetInt32().ShouldBe(15);
        done.GetProperty("dailyCapReached").GetBoolean().ShouldBeFalse();
        done.GetProperty("completedToday").GetInt32().ShouldBe(1);
        done.GetProperty("session").GetProperty("status").GetString().ShouldBe("Completed");

        // Xác nhận lần hai: không cộng thêm.
        using var again = await CompleteAsync(client, id);
        await ProblemAsync(again, HttpStatusCode.Conflict, "focus.not_running");
        (await XpRowsAsync()).ShouldBe(1);

        var me = await MeAsync(client);
        me.GetProperty("totalCompleted").GetInt32().ShouldBe(1);
        me.GetProperty("totalMinutes").GetInt32().ShouldBe(25);
        me.GetProperty("sessionSeconds").GetInt32().ShouldBe(1500);
        me.GetProperty("totalXp").GetInt32().ShouldBe(15);
        me.GetProperty("xpToday").GetInt32().ShouldBe(15);
        me.GetProperty("streakDays").GetInt32().ShouldBe(1);
        me.GetProperty("xpSessionsLeftToday").GetInt32().ShouldBeInRange(0, 3);
        me.GetProperty("running").ValueKind.ShouldBe(JsonValueKind.Null);
        me.GetProperty("garden")[0].GetProperty("status").GetString().ShouldBe("Completed");
    }

    [Fact]
    public async Task CompleteTooEarly_409_StillRunning()
    {
        using var client = await StudentClientAsync();
        var id = await StartAsync(client);
        Advance(TimeSpan.FromMinutes(24));

        using var r = await CompleteAsync(client, id);

        await ProblemAsync(r, HttpStatusCode.Conflict, "focus.too_early");
        (await MeAsync(client)).GetProperty("running").GetProperty("id").GetGuid().ShouldBe(id);
        (await XpRowsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task Wilt_ThenCannotComplete_NoXp()
    {
        using var client = await StudentClientAsync();
        var id = await StartAsync(client);
        Advance(TimeSpan.FromMinutes(7));

        using var w = await WiltAsync(client, id);
        (await OkAsync(w)).GetProperty("status").GetString().ShouldBe("Wilted");
        using var w2 = await WiltAsync(client, id);
        (await OkAsync(w2)).GetProperty("status").GetString().ShouldBe("Wilted");

        Advance(TimeSpan.FromMinutes(20));
        using var c = await CompleteAsync(client, id);
        await ProblemAsync(c, HttpStatusCode.Conflict, "focus.not_running");
        (await MeAsync(client))
            .GetProperty("garden")[0]
            .GetProperty("status")
            .GetString()
            .ShouldBe("Wilted");
    }

    [Fact]
    public async Task StartAgain_WiltsPreviousRunning()
    {
        using var client = await StudentClientAsync();
        var first = await StartAsync(client);
        var second = await StartAsync(client);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.FocusSessions.SingleAsync(s => s.Id == first, Ct)).Status.ShouldBe(
            FocusStatus.Wilted
        );
        (await db.FocusSessions.SingleAsync(s => s.Id == second, Ct)).Status.ShouldBe(
            FocusStatus.Running
        );
    }

    [Fact]
    public async Task CompleteAfterWindow_Expired_SessionWilts()
    {
        using var client = await StudentClientAsync();
        var id = await StartAsync(client);
        Advance(FocusRules.Duration + FocusRules.CompleteWindow + TimeSpan.FromSeconds(1));

        using var r = await CompleteAsync(client, id);

        await ProblemAsync(r, HttpStatusCode.Conflict, "focus.expired");
        (await MeAsync(client))
            .GetProperty("garden")[0]
            .GetProperty("status")
            .GetString()
            .ShouldBe("Wilted");
    }

    [Fact]
    public async Task OtherStudentsSession_404()
    {
        using var owner = await StudentClientAsync();
        var id = await StartAsync(owner);
        using var other = await StudentClientAsync();
        Advance(FocusRules.Duration);

        using var c = await CompleteAsync(other, id);
        await ProblemAsync(c, HttpStatusCode.NotFound, "focus.not_found");
        using var w = await WiltAsync(other, id);
        await ProblemAsync(w, HttpStatusCode.NotFound, "focus.not_found");
    }

    [Fact]
    public async Task Streak_CountsVietnamDaysAcrossMidnight()
    {
        // 23:20 giờ VN: phiên 25 phút xong lúc 23:45, vẫn thuộc "hôm nay" giờ VN (UTC đã sang 16:45).
        var now = Factory.Time.GetUtcNow();
        var lateEvening = new DateTimeOffset(
            now.ToOffset(TimeSpan.FromHours(7)).Date,
            TimeSpan.FromHours(7)
        )
            .AddDays(1)
            .AddHours(23)
            .AddMinutes(20);
        Advance(lateEvening - now);
        using var client = await StudentClientAsync();
        await FullSessionAsync(client);
        var me = await MeAsync(client);
        me.GetProperty("xpToday").GetInt32().ShouldBe(15);
        me.GetProperty("streakDays").GetInt32().ShouldBe(1);

        // Qua nửa đêm giờ VN, chưa học hôm nay: XP hôm nay về 0, chuỗi vẫn giữ từ hôm qua.
        Advance(TimeSpan.FromHours(1));
        me = await MeAsync(client);
        me.GetProperty("xpToday").GetInt32().ShouldBe(0);
        me.GetProperty("streakDays").GetInt32().ShouldBe(1);

        // Học thêm một phiên hôm nay: chuỗi 2 ngày.
        await FullSessionAsync(client);
        me = await MeAsync(client);
        me.GetProperty("xpToday").GetInt32().ShouldBe(15);
        me.GetProperty("streakDays").GetInt32().ShouldBe(2);

        // Bỏ trống trọn một ngày: chuỗi đứt.
        Advance(TimeSpan.FromDays(2));
        me = await MeAsync(client);
        me.GetProperty("streakDays").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task DailyCap_FifthSessionCompletesWithoutXp()
    {
        // Đặt đồng hồ đầu ngày giờ VN để 5 phiên (2 tiếng) nằm cùng một ngày.
        var now = Factory.Time.GetUtcNow();
        var vnMidnight = new DateTimeOffset(
            now.ToOffset(TimeSpan.FromHours(7)).Date,
            TimeSpan.FromHours(7)
        )
            .AddDays(1)
            .AddHours(1);
        Advance(vnMidnight - now);
        using var client = await StudentClientAsync();

        for (var i = 0; i < FocusRules.MaxXpSessionsPerDay; i++)
        {
            (await FullSessionAsync(client)).GetProperty("xpAwarded").GetInt32().ShouldBe(15);
        }

        var fifth = await FullSessionAsync(client);

        fifth.GetProperty("xpAwarded").GetInt32().ShouldBe(0);
        fifth.GetProperty("dailyCapReached").GetBoolean().ShouldBeTrue();
        fifth.GetProperty("completedToday").GetInt32().ShouldBe(5);
        (await XpRowsAsync()).ShouldBe(4);
        var me = await MeAsync(client);
        me.GetProperty("xpSessionsLeftToday").GetInt32().ShouldBe(0);
        me.GetProperty("totalXp").GetInt32().ShouldBe(60);
        // Phiên thứ 5 không có XP: XP hôm nay vẫn 60; cả 5 phiên cùng một ngày ⇒ chuỗi 1 ngày.
        me.GetProperty("xpToday").GetInt32().ShouldBe(60);
        me.GetProperty("streakDays").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task ParallelStart_OnlyOneRunning()
    {
        using var client = await StudentClientAsync();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 4).Select(_ => client.PostAsync("/api/focus/sessions", null, Ct))
        );

        responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBeGreaterThanOrEqualTo(1);
        responses.ShouldAllBe(r =>
            r.StatusCode == HttpStatusCode.OK || r.StatusCode == HttpStatusCode.Conflict
        );
        foreach (var r in responses)
        {
            r.Dispose();
        }

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.FocusSessions.CountAsync(s => s.Status == FocusStatus.Running, Ct)).ShouldBe(1);
    }

    [Fact]
    public async Task GamificationRecent_ShowsFocusXp()
    {
        using var client = await StudentClientAsync();
        await FullSessionAsync(client);

        using var r = await client.GetAsync("/api/gamification/me", Ct);
        var me = await OkAsync(r);

        me.GetProperty("totalXp").GetInt64().ShouldBe(15);
        me.GetProperty("recent")[0].GetProperty("kind").GetString().ShouldBe("FocusCompleted");
    }

    [Fact]
    public async Task Start_ReturnsServerTimes()
    {
        using var client = await StudentClientAsync();
        using var r = await client.PostAsync("/api/focus/sessions", null, Ct);
        var s = await OkAsync(r);

        var started = s.GetProperty("startedAt").GetDateTimeOffset();
        started.ShouldBe(Factory.Time.GetUtcNow(), TimeSpan.FromSeconds(1));
        s.GetProperty("endsAt").GetDateTimeOffset().ShouldBe(started.AddMinutes(25));
        s.GetProperty("durationSeconds").GetInt32().ShouldBe(1500);
        _ = await client.GetFromJsonAsync<JsonElement>("/api/focus/me", Ct);
    }

    /// <summary>
    /// Đợt 5 — cờ demo của stack local (<c>Focus:DemoMode</c>, demo-local.sh <c>--short-focus</c>): phiên 60 giây, cùng
    /// quy tắc (sớm ⇒ 409, đủ giờ ⇒ +15 XP). Môi trường test là "Testing" nên cờ được phép; Production bị chặn (unit test).
    /// </summary>
    [Fact]
    public async Task DemoMode_SessionLasts60Seconds_SameRules()
    {
        using var demo = Factory.WithWebHostBuilder(b => b.UseSetting("Focus:DemoMode", "true"));
        using var student = await StudentClientAsync();
        using var client = demo.CreateClient();
        client.DefaultRequestHeaders.Authorization = student.DefaultRequestHeaders.Authorization;
        // App đọc độ dài phiên từ /api/focus/me để ghi nhãn "Bắt đầu 1 phút".
        var me = await client.GetFromJsonAsync<JsonElement>("/api/focus/me", Ct);
        me.GetProperty("sessionSeconds").GetInt32().ShouldBe(60);

        using var r = await client.PostAsync("/api/focus/sessions", null, Ct);
        var s = await OkAsync(r);
        s.GetProperty("durationSeconds").GetInt32().ShouldBe(60);
        var started = s.GetProperty("startedAt").GetDateTimeOffset();
        s.GetProperty("endsAt").GetDateTimeOffset().ShouldBe(started.AddSeconds(60));
        var id = s.GetProperty("id").GetGuid();

        Advance(TimeSpan.FromSeconds(30));
        using var early = await CompleteAsync(client, id);
        await ProblemAsync(early, HttpStatusCode.Conflict, "focus.too_early");

        Advance(TimeSpan.FromSeconds(30));
        using var done = await CompleteAsync(client, id);
        (await OkAsync(done)).GetProperty("xpAwarded").GetInt32().ShouldBe(15);
        (await XpRowsAsync()).ShouldBe(1);
    }
}
