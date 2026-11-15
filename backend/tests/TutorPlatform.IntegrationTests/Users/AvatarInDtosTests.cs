using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Users;

/// <summary>
/// <c>avatarUrl</c> trong DTO hội thoại chat và lịch đặt: <c>null</c> khi chưa có ảnh; có ảnh thì gia sư theo id hồ sơ
/// (không lộ id người dùng), học viên theo id tài khoản; người ngoài cuộc không thấy dữ liệu (IDOR) nên cũng không thấy URL.
/// </summary>
public class AvatarInDtosTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task Conversations_AvatarUrl_NullWithoutPhoto_ThenTutorByProfileId_StudentByUserId()
    {
        var student = await _s.StudentAsync("Học viên An");
        await _s.SendOkAsync(
            HttpMethod.Post,
            "/api/conversations",
            _s.StudentToken(student),
            new { tutorId = _s.Tutor.Id },
            HttpStatusCode.Created
        );

        (await CounterpartAsync(_s.StudentToken(student)))
            .GetProperty("avatarUrl")
            .ValueKind.ShouldBe(JsonValueKind.Null);
        (await CounterpartAsync(_s.TutorToken()))
            .GetProperty("avatarUrl")
            .ValueKind.ShouldBe(JsonValueKind.Null);

        await SetAvatarAsync(_s.Tutor.UserId, "avatars/gs.png");
        await SetAvatarAsync(student, "avatars/hv.webp");

        var forStudent = (await CounterpartAsync(_s.StudentToken(student)))
            .GetProperty("avatarUrl")
            .GetString();
        forStudent.ShouldBe($"/api/tutors/{_s.Tutor.Id:D}/avatar?v=gs");
        forStudent!.ShouldNotContain(_s.Tutor.UserId.ToString("D"));
        (await CounterpartAsync(_s.TutorToken()))
            .GetProperty("avatarUrl")
            .GetString()
            .ShouldBe($"/api/users/{student:D}/avatar?v=hv");
    }

    [Fact]
    public async Task Bookings_AvatarUrls_NullWithoutPhoto_ThenCounterpartOnly_AndOutsiderGetsNothing()
    {
        var student = await _s.StudentAsync("Học viên Bình");
        var outsider = await _s.StudentAsync("Người ngoài");
        var booking = await _s.BookPaidAsync(student);

        var before = await ListItemAsync(_s.StudentToken(student));
        before.GetProperty("counterpartAvatarUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        var detailBefore = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/bookings/{booking}",
            _s.StudentToken(student)
        );
        detailBefore.GetProperty("studentAvatarUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        detailBefore.GetProperty("tutorAvatarUrl").ValueKind.ShouldBe(JsonValueKind.Null);

        await SetAvatarAsync(_s.Tutor.UserId, "avatars/gs.png");
        await SetAvatarAsync(student, "avatars/hv.jpg");

        var tutorUrl = $"/api/tutors/{_s.Tutor.Id:D}/avatar?v=gs";
        var studentUrl = $"/api/users/{student:D}/avatar?v=hv";
        (await ListItemAsync(_s.StudentToken(student)))
            .GetProperty("counterpartAvatarUrl")
            .GetString()
            .ShouldBe(tutorUrl);
        (await ListItemAsync(_s.TutorToken(), "?as=tutor"))
            .GetProperty("counterpartAvatarUrl")
            .GetString()
            .ShouldBe(studentUrl);
        var detail = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/bookings/{booking}",
            _s.TutorToken()
        );
        detail.GetProperty("tutorAvatarUrl").GetString().ShouldBe(tutorUrl);
        detail.GetProperty("studentAvatarUrl").GetString().ShouldBe(studentUrl);

        // Người ngoài không xem được booking ⇒ không có chỗ nào lộ URL.
        using var response = await _s.SendAsync(
            HttpMethod.Get,
            $"/api/bookings/{booking}",
            _s.StudentToken(outsider)
        );
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await PaymentScenario.TextAsync(response)).ShouldNotContain("avatar");
        using var list = await _s.SendAsync(
            HttpMethod.Get,
            "/api/bookings",
            _s.StudentToken(outsider)
        );
        (await PaymentScenario.TextAsync(list)).ShouldNotContain("avatar");
    }

    private async Task<JsonElement> CounterpartAsync(string token)
    {
        var page = await _s.SendOkAsync(HttpMethod.Get, "/api/conversations", token);
        return page.GetProperty("items")[0].GetProperty("counterpart");
    }

    private async Task<JsonElement> ListItemAsync(string token, string query = "")
    {
        var page = await _s.SendOkAsync(HttpMethod.Get, "/api/bookings" + query, token);
        return page.GetProperty("items")[0];
    }

    private async Task SetAvatarAsync(Guid userId, string key)
    {
        await using var scope = Factory.CreateScope();
        (
            await scope
                .ServiceProvider.GetRequiredService<IUserAvatars>()
                .SetKeyAsync(userId, key, Ct)
        ).ShouldBeTrue();
    }
}
