using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TutorPlatform.Application.Catalog;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Flows;

/// <summary>
/// Tiêu chí xong giai đoạn 2 (ROADMAP): luồng <b>tìm → đặt → hoàn thành → đánh giá</b> chạy trọn qua HTTP API, không
/// chạm CSDL hay Domain (trừ tạo tài khoản Admin — không có endpoint nào tạo Admin). Đồng hồ là
/// <see cref="ApiFactory.Time"/> (giả), tiến qua giờ kết thúc buổi 1 để gia sư đánh dấu hoàn thành.
/// </summary>
public class Phase2FlowTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const decimal HourlyRate = 250_000m;
    private const int DurationMinutes = 90;

    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TutorApi _api = new(factory.CreateClient());
    private readonly AuthApi _auth = new(factory, factory.CreateClient());

    [Fact]
    public async Task Tutor_Onboards_Student_Finds_Books_Completes_Reviews()
    {
        await Factory.SeedReferenceDataAsync();
        var (math, thpt) = await CatalogAsync("toan", "thpt");

        // 1. Gia sư đăng ký + đăng nhập, tạo hồ sơ, môn/cấp, lịch rảnh, tải bằng cấp.
        const string tutorEmail = "gia.su.flow@example.com";
        var tutorToken = (await _auth.SignUpAndLoginAsync(tutorEmail, "Tutor")).AccessToken;

        using (
            var profile = await _api.PutProfileAsync(tutorToken, TutorApi.ValidProfile(HourlyRate))
        )
        {
            profile.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(profile));
        }

        var me = await GetJsonAsync(tutorToken, "/api/tutors/me/profile");
        var tutorId = me.GetProperty("id").GetGuid();
        me.GetProperty("status").GetString().ShouldBe("Pending");

        using (
            var subjects = await _api.PutSubjectsAsync(
                tutorToken,
                new[] { new { subjectId = math.Id, gradeLevelId = thpt.Id } }
            )
        )
        {
            subjects.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(subjects));
        }

        using (
            var availability = await _api.PutAvailabilityAsync(
                tutorToken,
                Enum.GetNames<DayOfWeek>()
                    .Select(day => new
                    {
                        dayOfWeek = day,
                        startTime = "17:00",
                        endTime = "21:00",
                    })
                    .ToArray()
            )
        )
        {
            availability.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(availability));
        }

        await _api.UploadValidAsync(tutorToken);

        // Chưa duyệt → chưa xuất hiện ở tìm kiếm.
        (await SearchIdsAsync(math.Id)).ShouldNotContain(tutorId);

        // 2. Admin duyệt (thấy bằng cấp đã tải).
        var adminToken = await Factory.CreateAdminAndLoginAsync(_auth);
        var adminView = await GetJsonAsync(adminToken, $"/api/admin/tutors/{tutorId}");
        adminView.GetProperty("certificates").GetArrayLength().ShouldBe(1);
        using (
            var approve = await _api.SendAsync(
                HttpMethod.Post,
                $"/api/admin/tutors/{tutorId}/approve",
                adminToken
            )
        )
        {
            approve.IsSuccessStatusCode.ShouldBeTrue(await Text(approve));
        }

        // 3. Học viên tìm thấy gia sư theo môn, xem hồ sơ công khai và lịch bận.
        const string studentEmail = "hoc.vien.flow@example.com";
        var studentToken = (await _auth.SignUpAndLoginAsync(studentEmail)).AccessToken;

        (await SearchIdsAsync(math.Id)).ShouldContain(tutorId);

        var publicProfile = await AnonymousJsonAsync($"/api/tutors/{tutorId}");
        publicProfile.GetProperty("hourlyRate").GetDecimal().ShouldBe(HourlyRate);
        publicProfile.GetProperty("availability").GetArrayLength().ShouldBe(7);
        publicProfile
            .GetProperty("subjects")[0]
            .GetProperty("subjectId")
            .GetGuid()
            .ShouldBe(math.Id);
        publicProfile.GetProperty("reviewCount").GetInt32().ShouldBe(0);
        publicProfile.ToString().ShouldNotContain("certificates");

        var firstStart = LocalTime(daysFromToday: 2, hour: 18);
        var busyUrl =
            $"/api/tutors/{tutorId}/busy?from={Iso(firstStart.AddDays(-1))}&to={Iso(firstStart.AddDays(14))}";
        (await AnonymousJsonAsync(busyUrl)).GetArrayLength().ShouldBe(0);

        // 4. Đặt định kỳ 2 tuần.
        using var created = await _api.SendAsync(
            HttpMethod.Post,
            "/api/bookings",
            studentToken,
            JsonContent.Create(
                new
                {
                    tutorId,
                    subjectId = math.Id,
                    gradeLevelId = thpt.Id,
                    mode = "Online",
                    startsAt = firstStart,
                    durationMinutes = DurationMinutes,
                    weeks = 2,
                }
            )
        );
        created.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(created));
        var booking = await TutorApi.ReadAsync(created);
        var bookingId = booking.GetProperty("id").GetGuid();
        booking.GetProperty("status").GetString().ShouldBe("AwaitingPayment");
        booking.GetProperty("type").GetString().ShouldBe("Recurring");
        // 250.000 × 90 / 60 = 375.000 mỗi buổi.
        booking.GetProperty("totalAmount").GetDecimal().ShouldBe(750_000m);
        var sessions = booking.GetProperty("sessions").EnumerateArray().ToList();
        sessions.Count.ShouldBe(2);
        sessions[0].GetProperty("startsAt").GetDateTimeOffset().ShouldBe(firstStart);
        sessions[1].GetProperty("startsAt").GetDateTimeOffset().ShouldBe(firstStart.AddDays(7));
        var firstSessionId = sessions[0].GetProperty("id").GetGuid();
        var firstEnd = sessions[0].GetProperty("endsAt").GetDateTimeOffset();

        (await AnonymousJsonAsync(busyUrl)).GetArrayLength().ShouldBe(2);

        // 4b. Thanh toán (GD3, P1): lịch chờ thanh toán → đã trả, chờ gia sư.
        // Luồng thật: POST /api/bookings/{id}/payments rồi IPN VNPay ký bằng khoá test (TestPayments).
        await Factory.MarkBookingPaidAsync(bookingId);

        // 5. Gia sư xác nhận.
        using (
            var confirm = await _api.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{bookingId}/confirm",
                tutorToken
            )
        )
        {
            confirm.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(confirm));
            (await TutorApi.ReadAsync(confirm))
                .GetProperty("status")
                .GetString()
                .ShouldBe("Confirmed");
        }

        // Chưa tới giờ kết thúc → chưa hoàn thành được.
        var completeUrl = $"/api/bookings/{bookingId}/sessions/{firstSessionId}/complete";
        using (var early = await _api.SendAsync(HttpMethod.Post, completeUrl, tutorToken))
        {
            early.StatusCode.ShouldBe(HttpStatusCode.BadRequest, await Text(early));
        }

        // 6. Tiến đồng hồ qua giờ kết thúc buổi 1; access token cũ đã hết hạn → đăng nhập lại.
        Factory.Time.Advance(firstEnd.AddMinutes(10) - Factory.Time.GetUtcNow());
        tutorToken = await LoginAsync(tutorEmail);
        studentToken = await LoginAsync(studentEmail);

        using (var complete = await _api.SendAsync(HttpMethod.Post, completeUrl, tutorToken))
        {
            complete.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(complete));
        }

        var afterComplete = await GetJsonAsync(studentToken, $"/api/bookings/{bookingId}");
        afterComplete.GetProperty("status").GetString().ShouldBe("Confirmed");
        afterComplete
            .GetProperty("sessions")
            .EnumerateArray()
            .Select(s => s.GetProperty("status").GetString())
            .ShouldBe(["Completed", "Scheduled"]);
        afterComplete.GetProperty("hasReview").GetBoolean().ShouldBeFalse();

        // 7. Học viên đánh giá.
        using (
            var review = await _api.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{bookingId}/review",
                studentToken,
                JsonContent.Create(new { rating = 5, comment = "Cô dạy dễ hiểu, rất kiên nhẫn." })
            )
        )
        {
            review.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(review));
        }

        // 8. Điểm hiện ở hồ sơ công khai, danh sách đánh giá, tìm kiếm; booking có hasReview.
        var rated = await AnonymousJsonAsync($"/api/tutors/{tutorId}");
        rated.GetProperty("ratingAverage").GetDecimal().ShouldBe(5m);
        rated.GetProperty("reviewCount").GetInt32().ShouldBe(1);

        var reviews = await AnonymousJsonAsync($"/api/tutors/{tutorId}/reviews");
        reviews.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var item = reviews.GetProperty("items")[0];
        item.GetProperty("rating").GetInt32().ShouldBe(5);
        item.GetProperty("comment").GetString().ShouldBe("Cô dạy dễ hiểu, rất kiên nhẫn.");
        reviews.ToString().ShouldNotContain(studentEmail);

        var search = await AnonymousJsonAsync($"/api/tutors?subjectId={math.Id}");
        search
            .GetProperty("items")
            .EnumerateArray()
            .Single(t => t.GetProperty("id").GetGuid() == tutorId)
            .GetProperty("reviewCount")
            .GetInt32()
            .ShouldBe(1);

        (await GetJsonAsync(studentToken, $"/api/bookings/{bookingId}"))
            .GetProperty("hasReview")
            .GetBoolean()
            .ShouldBeTrue();
        var mine = await GetJsonAsync(studentToken, "/api/bookings?as=student");
        mine.GetProperty("items")[0].GetProperty("hasReview").GetBoolean().ShouldBeTrue();
    }

    // ---------- Hỗ trợ ----------

    private async Task<(SubjectDto Subject, GradeLevelDto Grade)> CatalogAsync(
        string subjectSlug,
        string gradeSlug
    )
    {
        using var client = Factory.CreateClient();
        var subjects = await client.GetFromJsonAsync<List<SubjectDto>>("/api/catalog/subjects", Ct);
        var grades = await client.GetFromJsonAsync<List<GradeLevelDto>>(
            "/api/catalog/grade-levels",
            Ct
        );
        return (
            subjects!.Single(s => s.Slug == subjectSlug),
            grades!.Single(g => g.Slug == gradeSlug)
        );
    }

    private async Task<List<Guid>> SearchIdsAsync(Guid subjectId)
    {
        var page = await AnonymousJsonAsync($"/api/tutors?subjectId={subjectId}");
        return
        [
            .. page.GetProperty("items")
                .EnumerateArray()
                .Select(t => t.GetProperty("id").GetGuid()),
        ];
    }

    /// <summary>Giờ <paramref name="hour"/>:00 giờ Việt Nam của ngày cách hôm nay (đồng hồ giả) vài ngày, đổi ra UTC.</summary>
    private DateTimeOffset LocalTime(int daysFromToday, int hour)
    {
        var local = TimeZoneInfo
            .ConvertTime(Factory.Time.GetUtcNow(), Vn)
            .Date.AddDays(daysFromToday);
        return new DateTimeOffset(local.AddHours(hour), Vn.GetUtcOffset(local)).ToUniversalTime();
    }

    private static string Iso(DateTimeOffset value) =>
        Uri.EscapeDataString(value.ToString("O", CultureInfo.InvariantCulture));

    private async Task<string> LoginAsync(string email)
    {
        using var login = await _auth.LoginAsync(email);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await TutorApi.ReadAsync(login)).GetProperty("accessToken").GetString()!;
    }

    private async Task<JsonElement> GetJsonAsync(string token, string url)
    {
        using var response = await _api.SendAsync(HttpMethod.Get, url, token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(response));
        return await TutorApi.ReadAsync(response);
    }

    private async Task<JsonElement> AnonymousJsonAsync(string url)
    {
        using var client = Factory.CreateClient();
        using var response = await client.GetAsync(url, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(response));
        return await TutorApi.ReadAsync(response);
    }

    private static Task<string> Text(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(Ct);
}
