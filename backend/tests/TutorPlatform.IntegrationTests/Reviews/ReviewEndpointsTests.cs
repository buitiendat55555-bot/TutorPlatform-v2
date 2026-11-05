using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Reviews;

/// <summary>
/// <c>POST /api/bookings/{id}/review</c> qua HTTP thật (D8): điều kiện buổi đã hoàn thành, một đánh giá/booking,
/// kiểm tra dữ liệu, quyền sở hữu, điểm trung bình numeric(3,2) hiện ở hồ sơ công khai và tìm kiếm, và nhiều đánh giá
/// song song cho cùng gia sư không làm lệch aggregate.
/// </summary>
public class ReviewEndpointsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TutorApi _api = new(factory.CreateClient());
    private readonly AuthApi _auth = new(factory, factory.CreateClient());

    private Subject _math = null!;
    private GradeLevel _grade = null!;
    private TutorProfile _tutor = null!;
    private string _tutorToken = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _math = Subject.Create("Toán", "toan");
        _grade = GradeLevel.Create("Lớp 10", "lop-10", 10);
        await SaveAsync(_math, _grade);

        var email = $"gs-{Guid.NewGuid():N}@example.com";
        var userId = await Factory.CreateUserAsync(email, "Tutor", "Gia sư Toán");
        _tutor = TutorProfile.Create(userId, 200_000m, TeachingMode.Online);
        _tutor.AddSubject(_math.Id, _grade.Id);
        _tutor.ReplaceAvailability(
            Enum.GetValues<DayOfWeek>().Select(d => (d, new TimeOnly(6, 0), new TimeOnly(22, 0)))
        );
        _tutor.Approve();
        await SaveAsync(_tutor);
        _tutorToken = await LoginAsync(email);
    }

    [Fact]
    public async Task Review_CompletedBooking_201_ThenSecondTime409_AndBookingShowsHasReview()
    {
        var (studentId, token) = await StudentAsync("Nguyễn Văn An");
        var bookingId = await CompletedBookingAsync(studentId, daysAgo: 3);

        using var created = await ReviewAsync(
            token,
            bookingId,
            new { rating = 5, comment = "Rất hay" }
        );

        created.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(created));
        var json = await TutorApi.ReadAsync(created);
        json.GetProperty("rating").GetInt32().ShouldBe(5);
        json.GetProperty("comment").GetString().ShouldBe("Rất hay");
        json.GetProperty("bookingId").GetGuid().ShouldBe(bookingId);
        json.GetProperty("tutorId").GetGuid().ShouldBe(_tutor.Id);

        using var again = await ReviewAsync(token, bookingId, new { rating = 1 });
        await ShouldBeProblem(again, HttpStatusCode.Conflict, "review.already_exists");

        var booking = await GetJsonAsync(token, $"/api/bookings/{bookingId}");
        booking.GetProperty("hasReview").GetBoolean().ShouldBeTrue();
        var list = await GetJsonAsync(token, "/api/bookings?as=student");
        list.GetProperty("items")[0].GetProperty("hasReview").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Review_NoCompletedSession_Returns400NotAllowed()
    {
        var (studentId, token) = await StudentAsync();
        var bookingId = await ConfirmedFutureBookingAsync(studentId);

        using var response = await ReviewAsync(token, bookingId, new { rating = 5 });

        await ShouldBeProblem(response, HttpStatusCode.BadRequest, "review.not_allowed");
        (await GetJsonAsync(token, $"/api/bookings/{bookingId}"))
            .GetProperty("hasReview")
            .GetBoolean()
            .ShouldBeFalse();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Review_RatingOutOfRange_Returns400WithFieldError(int rating)
    {
        var (studentId, token) = await StudentAsync();
        var bookingId = await CompletedBookingAsync(studentId, daysAgo: 3);

        using var response = await ReviewAsync(token, bookingId, new { rating });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await TutorApi.ReadAsync(response))
            .GetProperty("errors")
            .TryGetProperty("rating", out _)
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Review_CommentTooLong_Returns400()
    {
        var (studentId, token) = await StudentAsync();
        var bookingId = await CompletedBookingAsync(studentId, daysAgo: 3);

        using var response = await ReviewAsync(
            token,
            bookingId,
            new { rating = 4, comment = new string('a', 2001) }
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await TutorApi.ReadAsync(response))
            .GetProperty("errors")
            .TryGetProperty("comment", out _)
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Review_OtherStudentsBooking404_TutorRole403()
    {
        var (ownerId, _) = await StudentAsync();
        var (_, otherToken) = await StudentAsync("Người lạ");
        var bookingId = await CompletedBookingAsync(ownerId, daysAgo: 3);

        using var other = await ReviewAsync(otherToken, bookingId, new { rating = 5 });
        await ShouldBeProblem(other, HttpStatusCode.NotFound, "booking.not_found");

        using var tutor = await ReviewAsync(_tutorToken, bookingId, new { rating = 5 });
        tutor.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task SeveralReviews_AverageNumeric32_OnPublicProfile_Reviews_AndSearch()
    {
        var ratings = new[] { 5, 4, 4 };
        for (var i = 0; i < ratings.Length; i++)
        {
            var (studentId, token) = await StudentAsync($"Trần Thị Học{i}");
            var bookingId = await CompletedBookingAsync(studentId, daysAgo: 3 + i);
            using var response = await ReviewAsync(
                token,
                bookingId,
                new { rating = ratings[i], comment = $"Nhận xét {i}" }
            );
            response.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(response));
        }

        // (5 + 4 + 4) / 3 = 4,333… → 4,33 (numeric(3,2)).
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var stored = await db
                .TutorProfiles.AsNoTracking()
                .SingleAsync(p => p.Id == _tutor.Id, Ct);
            stored.RatingAverage.ShouldBe(4.33m);
            stored.ReviewCount.ShouldBe(3);
        }

        var profile = await AnonymousJsonAsync($"/api/tutors/{_tutor.Id}");
        profile.GetProperty("ratingAverage").GetDecimal().ShouldBe(4.33m);
        profile.GetProperty("reviewCount").GetInt32().ShouldBe(3);

        var reviews = await AnonymousJsonAsync($"/api/tutors/{_tutor.Id}/reviews");
        reviews.GetProperty("totalCount").GetInt32().ShouldBe(3);
        var first = reviews.GetProperty("items")[0];
        first.GetProperty("comment").GetString().ShouldBe("Nhận xét 2");
        first.GetProperty("studentName").GetString().ShouldNotBe("Trần Thị Học2");
        reviews.ToString().ShouldNotContain("@example");

        var search = await AnonymousJsonAsync($"/api/tutors?subjectId={_math.Id}");
        var item = search
            .GetProperty("items")
            .EnumerateArray()
            .Single(t => t.GetProperty("id").GetGuid() == _tutor.Id);
        item.GetProperty("ratingAverage").GetDecimal().ShouldBe(4.33m);
        item.GetProperty("reviewCount").GetInt32().ShouldBe(3);
    }

    [Fact]
    public async Task ParallelReviews_DifferentBookingsSameTutor_AggregateStaysExact()
    {
        var ratings = new[] { 5, 1, 4, 2, 3, 5 };
        var requests = new List<(string Token, Guid BookingId, int Rating)>();
        for (var i = 0; i < ratings.Length; i++)
        {
            var (studentId, token) = await StudentAsync($"Học viên {i}");
            requests.Add(
                (token, await CompletedBookingAsync(studentId, daysAgo: 3 + i), ratings[i])
            );
        }

        var responses = await Task.WhenAll(
            requests.Select(r =>
                new TutorApi(Factory.CreateClient()).SendAsync(
                    HttpMethod.Post,
                    $"/api/bookings/{r.BookingId}/review",
                    r.Token,
                    JsonContent.Create(new { rating = r.Rating })
                )
            )
        );
        foreach (var response in responses)
        {
            using (response)
            {
                response.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(response));
            }
        }

        var profile = await AnonymousJsonAsync($"/api/tutors/{_tutor.Id}");
        profile.GetProperty("reviewCount").GetInt32().ShouldBe(ratings.Length);
        // 20 / 6 = 3,333… → 3,33.
        profile.GetProperty("ratingAverage").GetDecimal().ShouldBe(3.33m);
    }

    // ---------- Hỗ trợ ----------

    private Task<HttpResponseMessage> ReviewAsync(string token, Guid bookingId, object body) =>
        _api.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{bookingId}/review",
            token,
            JsonContent.Create(body)
        );

    /// <summary>
    /// Booking đã xác nhận với buổi duy nhất (18:00 giờ VN, <paramref name="daysAgo"/> ngày trước) đã hoàn thành — dựng
    /// thẳng qua miền với "bây giờ" lùi về trước buổi học, rồi lưu.
    /// </summary>
    private async Task<Guid> CompletedBookingAsync(Guid studentId, int daysAgo)
    {
        var start = LocalSixPm(-daysAgo);
        var booking = Booking.Create(
            studentId,
            _tutor,
            _math.Id,
            _grade.Id,
            BookingMode.Online,
            start,
            90,
            1,
            start.AddDays(-1),
            Vn
        );
        booking.MarkPaid(start.AddDays(-1));
        booking.Confirm(start.AddDays(-1));
        booking.CompleteSession(booking.Sessions.Single().Id, start.AddHours(2));
        await SaveAsync(booking);
        return booking.Id;
    }

    private async Task<Guid> ConfirmedFutureBookingAsync(Guid studentId)
    {
        var now = Factory.Time.GetUtcNow();
        var booking = Booking.Create(
            studentId,
            _tutor,
            _math.Id,
            _grade.Id,
            BookingMode.Online,
            LocalSixPm(2),
            90,
            1,
            now,
            Vn
        );
        booking.MarkPaid(now);
        booking.Confirm(now);
        await SaveAsync(booking);
        return booking.Id;
    }

    /// <summary>18:00 giờ VN của ngày cách hôm nay (theo đồng hồ giả) <paramref name="days"/> ngày.</summary>
    private DateTimeOffset LocalSixPm(int days)
    {
        var local = TimeZoneInfo.ConvertTime(Factory.Time.GetUtcNow(), Vn).Date.AddDays(days);
        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7)).ToUniversalTime();
    }

    private async Task<(Guid Id, string Token)> StudentAsync(string fullName = "Học viên")
    {
        var email = $"hv-{Guid.NewGuid():N}@example.com";
        var id = await Factory.CreateUserAsync(email, "Student", fullName);
        return (id, await LoginAsync(email));
    }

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

    private static async Task ShouldBeProblem(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        response.StatusCode.ShouldBe(status, await Text(response));
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe(code);
    }

    private static Task<string> Text(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(Ct);

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }
}
