using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Tutors;

/// <summary>
/// <c>/api/tutors</c> công khai: tìm kiếm (lọc, sắp xếp, phân trang), hồ sơ, đánh giá, lịch bận. Dữ liệu dựng thẳng vào
/// CSDL cho nhanh; mọi lời gọi HTTP đều ẩn danh.
/// </summary>
public class TutorPublicTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Url = "/api/tutors";

    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client = factory.CreateClient();

    private Subject _math = null!;
    private Subject _physics = null!;
    private GradeLevel _grade10 = null!;
    private GradeLevel _grade11 = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _math = Subject.Create("Toán", "toan");
        _physics = Subject.Create("Vật lý", "vat-ly");
        _grade10 = GradeLevel.Create("Lớp 10", "lop-10", 10);
        _grade11 = GradeLevel.Create("Lớp 11", "lop-11", 11);
        await SaveAsync(_math, _physics, _grade10, _grade11);
    }

    // ---------- Tìm kiếm ----------

    [Fact]
    public async Task Search_ReturnsOnlyApprovedTutors_NotPendingRejectedOrAdminLocked()
    {
        var approved = await TutorAsync("Nguyễn Văn Duyệt");
        await TutorAsync("Trần Chờ Duyệt", status: TutorStatus.Pending);
        await TutorAsync("Lê Bị Từ Chối", status: TutorStatus.Rejected);
        var locked = await TutorAsync("Phạm Bị Khoá");
        await LockAsync(locked.UserId, DateTimeOffset.MaxValue);

        var ids = await SearchIdsAsync("");

        ids.ShouldBe([approved.Id]);
    }

    [Fact]
    public async Task Search_TemporaryLoginLockout_DoesNotHideTutor()
    {
        // Khoá 15 phút do nhập sai mật khẩu không được làm hồ sơ biến mất (người lạ có thể cố tình gây ra).
        var tutor = await TutorAsync("Gia sư bị khoá tạm");
        await LockAsync(tutor.UserId, Factory.Time.GetUtcNow().AddMinutes(15));

        (await SearchIdsAsync("")).ShouldBe([tutor.Id]);
    }

    [Fact]
    public async Task Search_FiltersBySubjectAndGrade_OnTheSamePair()
    {
        var mathGrade10 = await TutorAsync("A", subjects: [(_math, _grade10)]);
        var physicsGrade10 = await TutorAsync("B", subjects: [(_physics, _grade10)]);
        // Dạy Toán lớp 11 và Lý lớp 10: không được khớp "Toán lớp 10".
        var mixed = await TutorAsync("C", subjects: [(_math, _grade11), (_physics, _grade10)]);

        (await SearchIdsAsync($"?subjectId={_math.Id}")).ShouldBe(
            [mathGrade10.Id, mixed.Id],
            ignoreOrder: true
        );
        (await SearchIdsAsync($"?gradeLevelId={_grade10.Id}")).ShouldBe(
            [mathGrade10.Id, physicsGrade10.Id, mixed.Id],
            ignoreOrder: true
        );
        (await SearchIdsAsync($"?subjectId={_math.Id}&gradeLevelId={_grade10.Id}")).ShouldBe([
            mathGrade10.Id,
        ]);
    }

    [Fact]
    public async Task Search_FiltersByRateRange_Inclusive()
    {
        var cheap = await TutorAsync("Rẻ", rate: 150_000m);
        var mid = await TutorAsync("Vừa", rate: 250_000m);
        var expensive = await TutorAsync("Đắt", rate: 400_000m);

        (await SearchIdsAsync("?minRate=250000")).ShouldBe(
            [mid.Id, expensive.Id],
            ignoreOrder: true
        );
        (await SearchIdsAsync("?maxRate=250000")).ShouldBe([cheap.Id, mid.Id], ignoreOrder: true);
        (await SearchIdsAsync("?minRate=200000&maxRate=300000")).ShouldBe([mid.Id]);
    }

    [Fact]
    public async Task Search_FiltersByMinRating()
    {
        await TutorAsync("Chưa có đánh giá");
        var good = await TutorAsync("Tốt", rating: (4.5m, 10));
        await TutorAsync("Trung bình", rating: (3.2m, 4));

        (await SearchIdsAsync("?minRating=4")).ShouldBe([good.Id]);
    }

    [Fact]
    public async Task Search_FiltersByMode_OnlineAndOfflineAlsoMatchBoth()
    {
        var online = await TutorAsync("Online", mode: TeachingMode.Online, area: null);
        var offline = await TutorAsync("Offline", mode: TeachingMode.Offline);
        var both = await TutorAsync("Both", mode: TeachingMode.Both);

        (await SearchIdsAsync("?mode=Online")).ShouldBe([online.Id, both.Id], ignoreOrder: true);
        (await SearchIdsAsync("?mode=Offline")).ShouldBe([offline.Id, both.Id], ignoreOrder: true);
        (await SearchIdsAsync("?mode=Both")).ShouldBe([both.Id]);
    }

    [Fact]
    public async Task Search_FiltersByArea_CaseInsensitive()
    {
        var cauGiay = await TutorAsync("A", area: "Cầu Giấy, Hà Nội");
        await TutorAsync("B", area: "Quận 1, TP. Hồ Chí Minh");

        (await SearchIdsAsync("?area=" + Uri.EscapeDataString("cầu giấy"))).ShouldBe([cauGiay.Id]);
    }

    [Fact]
    public async Task Search_Keyword_MatchesNameOrBio_CaseInsensitive()
    {
        var byName = await TutorAsync("Nguyễn Thị Hoa", bio: "Dạy Văn");
        var byBio = await TutorAsync("Trần Văn Nam", bio: "Chuyên luyện thi HOA học");
        await TutorAsync("Lê Minh", bio: "Dạy Toán");

        (await SearchIdsAsync("?q=hoa")).ShouldBe([byName.Id, byBio.Id], ignoreOrder: true);
    }

    [Fact]
    public async Task Search_Keyword_WildcardCharactersAreMatchedLiterally()
    {
        var percent = await TutorAsync("A", bio: "Cam kết đỗ 100% kỳ thi");
        await TutorAsync("B", bio: "Cam kết đỗ 1000 kỳ thi");
        var underscore = await TutorAsync("C", bio: "Tài khoản a_b");
        await TutorAsync("D", bio: "Tài khoản axb");

        (await SearchIdsAsync("?q=" + Uri.EscapeDataString("100%"))).ShouldBe([percent.Id]);
        (await SearchIdsAsync("?q=a_b")).ShouldBe([underscore.Id]);
        (await SearchIdsAsync("?q=" + Uri.EscapeDataString("%"))).ShouldBe([percent.Id]);
    }

    [Fact]
    public async Task Search_CombinedFilters()
    {
        var match = await TutorAsync(
            "Nguyễn Khớp",
            rate: 200_000m,
            mode: TeachingMode.Both,
            subjects: [(_math, _grade10)],
            rating: (4.8m, 3)
        );
        await TutorAsync(
            "Nguyễn Đắt",
            rate: 500_000m,
            mode: TeachingMode.Both,
            subjects: [(_math, _grade10)],
            rating: (4.8m, 3)
        );
        await TutorAsync(
            "Nguyễn Chỉ Offline",
            rate: 200_000m,
            mode: TeachingMode.Offline,
            subjects: [(_math, _grade10)],
            rating: (4.8m, 3)
        );
        await TutorAsync(
            "Trần Khác Tên",
            rate: 200_000m,
            mode: TeachingMode.Both,
            subjects: [(_math, _grade10)],
            rating: (4.8m, 3)
        );

        var ids = await SearchIdsAsync(
            $"?subjectId={_math.Id}&maxRate=300000&mode=Online&minRating=4.5&q=nguy%E1%BB%85n"
        );

        ids.ShouldBe([match.Id]);
    }

    [Fact]
    public async Task Search_SortsByRatingByDefault_ThenReviewCount()
    {
        var low = await TutorAsync("Thấp", rating: (3m, 50));
        var highFew = await TutorAsync("Cao ít", rating: (5m, 2));
        var highMany = await TutorAsync("Cao nhiều", rating: (5m, 20));

        (await SearchIdsAsync("")).ShouldBe([highMany.Id, highFew.Id, low.Id]);
        (await SearchIdsAsync("?sort=rating")).ShouldBe([highMany.Id, highFew.Id, low.Id]);
    }

    [Fact]
    public async Task Search_SortsByPriceExperienceAndNewest()
    {
        var a = await TutorAsync("A", rate: 300_000m, years: 1);
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        var b = await TutorAsync("B", rate: 100_000m, years: 10);
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        var c = await TutorAsync("C", rate: 200_000m, years: 5);

        (await SearchIdsAsync("?sort=price_asc")).ShouldBe([b.Id, c.Id, a.Id]);
        (await SearchIdsAsync("?sort=price_desc")).ShouldBe([a.Id, c.Id, b.Id]);
        (await SearchIdsAsync("?sort=experience")).ShouldBe([b.Id, c.Id, a.Id]);
        (await SearchIdsAsync("?sort=newest")).ShouldBe([c.Id, b.Id, a.Id]);
    }

    [Fact]
    public async Task Search_Paging_WithTies_HasNoDuplicatesOrGaps()
    {
        // Cùng điểm, cùng giá, cùng thời điểm tạo: chỉ khoá phụ id giữ thứ tự ổn định giữa các trang.
        var all = new List<Guid>();
        for (var i = 0; i < 7; i++)
        {
            all.Add((await TutorAsync($"Gia sư {i}", rating: (4m, 1))).Id);
        }

        foreach (var sort in new[] { "rating", "price_asc", "newest" })
        {
            var seen = new List<Guid>();
            for (var page = 1; page <= 3; page++)
            {
                var json = await GetJsonAsync($"{Url}?sort={sort}&page={page}&pageSize=3");
                json.GetProperty("totalCount").GetInt32().ShouldBe(7);
                json.GetProperty("totalPages").GetInt32().ShouldBe(3);
                seen.AddRange(Ids(json));
            }

            seen.ShouldBe(all, ignoreOrder: true, customMessage: sort);
            seen.Distinct().Count().ShouldBe(7, sort);
        }
    }

    [Fact]
    public async Task Search_ItemShape_HasPublicFieldsAndSubjects_ButNoEmailOrUserId()
    {
        var longBio = string.Join(' ', Enumerable.Repeat("Giới thiệu dài", 40));
        var tutor = await TutorAsync(
            "Nguyễn Văn Mẫu",
            rate: 250_000m,
            bio: longBio,
            years: 7,
            subjects: [(_physics, _grade10), (_math, _grade11), (_math, _grade10)],
            rating: (4.25m, 8)
        );

        using var response = await _client.GetAsync(Url, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync(Ct);
        raw.ShouldNotContain("@example.test");
        raw.ShouldNotContain(tutor.UserId.ToString());

        using var doc = JsonDocument.Parse(raw);
        var item = doc.RootElement.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        item.TryGetProperty("email", out _).ShouldBeFalse();
        item.TryGetProperty("userId", out _).ShouldBeFalse();
        item.GetProperty("id").GetGuid().ShouldBe(tutor.Id);
        item.GetProperty("fullName").GetString().ShouldBe("Nguyễn Văn Mẫu");
        item.GetProperty("hourlyRate").GetDecimal().ShouldBe(250_000m);
        item.GetProperty("teachingMode").GetString().ShouldBe("Both");
        item.GetProperty("area").GetString().ShouldBe("Cầu Giấy, Hà Nội");
        item.GetProperty("yearsOfExperience").GetInt32().ShouldBe(7);
        item.GetProperty("ratingAverage").GetDecimal().ShouldBe(4.25m);
        item.GetProperty("reviewCount").GetInt32().ShouldBe(8);
        var bio = item.GetProperty("bio").GetString()!;
        bio.Length.ShouldBeLessThanOrEqualTo(201);
        bio.ShouldEndWith("…");
        item.GetProperty("subjects")
            .EnumerateArray()
            .Select(s =>
                $"{s.GetProperty("subjectName").GetString()}/{s.GetProperty("gradeLevelName").GetString()}"
            )
            .ShouldBe(["Toán/Lớp 10", "Toán/Lớp 11", "Vật lý/Lớp 10"]);
    }

    [Theory]
    [InlineData("?minRate=300000&maxRate=200000")]
    [InlineData("?sort=cheapest")]
    [InlineData("?minRating=6")]
    [InlineData("?minRating=-1")]
    [InlineData("?minRate=-5")]
    [InlineData("?mode=Teleport")]
    [InlineData("?mode=7")]
    public async Task Search_InvalidParameters_Return400ProblemDetails(string query)
    {
        using var response = await _client.GetAsync(Url + query, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public async Task Search_KeywordTooLong_Returns400WithFieldError()
    {
        using var response = await _client.GetAsync($"{Url}?q={new string('a', 101)}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var json = await TutorApi.ReadAsync(response);
        json.GetProperty("errors").TryGetProperty("q", out _).ShouldBeTrue();
    }

    // ---------- Hồ sơ công khai ----------

    [Fact]
    public async Task Detail_Approved_ReturnsPublicProfile_WithoutCertificatesOrEmail()
    {
        var tutor = await TutorAsync(
            "Nguyễn Văn Chi Tiết",
            subjects: [(_math, _grade10)],
            rating: (4.5m, 2),
            withCertificate: true
        );

        using var response = await _client.GetAsync($"{Url}/{tutor.Id}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync(Ct);
        raw.ShouldNotContain("@example.test");
        raw.ShouldNotContain(tutor.UserId.ToString());
        raw.ShouldNotContain("certificates/");
        using var doc = JsonDocument.Parse(raw);
        var json = doc.RootElement;
        json.TryGetProperty("certificates", out _).ShouldBeFalse();
        json.TryGetProperty("status", out _).ShouldBeFalse();
        json.GetProperty("fullName").GetString().ShouldBe("Nguyễn Văn Chi Tiết");
        json.GetProperty("introVideoUrl").GetString().ShouldBe("https://youtu.be/abc");
        json.GetProperty("ratingAverage").GetDecimal().ShouldBe(4.5m);
        json.GetProperty("subjects")
            .EnumerateArray()
            .ShouldHaveSingleItem()
            .GetProperty("subjectName")
            .GetString()
            .ShouldBe("Toán");
        var slot = json.GetProperty("availability").EnumerateArray().ShouldHaveSingleItem();
        slot.GetProperty("dayOfWeek").GetString().ShouldBe("Monday");
        slot.GetProperty("startTime").GetString().ShouldBe("17:00:00");
    }

    [Theory]
    [InlineData(TutorStatus.Pending)]
    [InlineData(TutorStatus.Rejected)]
    public async Task Detail_ReviewsAndBusy_NotApproved_Return404(TutorStatus status)
    {
        var tutor = await TutorAsync("Chưa duyệt", status: status);
        var (from, to) = BusyRange();

        using var detail = await _client.GetAsync($"{Url}/{tutor.Id}", Ct);
        using var reviews = await _client.GetAsync($"{Url}/{tutor.Id}/reviews", Ct);
        using var busy = await _client.GetAsync($"{Url}/{tutor.Id}/busy?from={from}&to={to}", Ct);

        foreach (var response in new[] { detail, reviews, busy })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("tutor.not_found");
        }
    }

    [Fact]
    public async Task Detail_UnknownOrAdminLocked_Returns404()
    {
        var locked = await TutorAsync("Bị khoá");
        await LockAsync(locked.UserId, DateTimeOffset.MaxValue);

        using var unknown = await _client.GetAsync($"{Url}/{Guid.CreateVersion7()}", Ct);
        using var lockedResponse = await _client.GetAsync($"{Url}/{locked.Id}", Ct);

        unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        lockedResponse.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    // ---------- Đánh giá ----------

    [Fact]
    public async Task Reviews_NewestFirst_Paged_WithAbbreviatedStudentNames()
    {
        var tutor = await TutorAsync("Gia sư", subjects: [(_math, _grade10)]);
        await ReviewAsync(tutor, "Nguyễn Văn An", 5, "Rất hay", weekOffset: 0);
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        await ReviewAsync(tutor, "Trần Bình", 4, null, weekOffset: 1);
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        await ReviewAsync(tutor, "Lê Thị Cúc", 3, "Ổn", weekOffset: 2);

        using var first = await _client.GetAsync($"{Url}/{tutor.Id}/reviews?pageSize=2", Ct);
        using var second = await _client.GetAsync(
            $"{Url}/{tutor.Id}/reviews?page=2&pageSize=2",
            Ct
        );

        first.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await first.Content.ReadAsStringAsync(Ct);
        raw.ShouldNotContain("Cúc");
        raw.ShouldNotContain("studentId");
        raw.ShouldNotContain("bookingId");
        using var page1 = JsonDocument.Parse(raw);
        page1.RootElement.GetProperty("totalCount").GetInt32().ShouldBe(3);
        page1
            .RootElement.GetProperty("items")
            .EnumerateArray()
            .Select(i =>
                (i.GetProperty("studentName").GetString(), i.GetProperty("rating").GetInt32())
            )
            .ShouldBe([("Lê T. C.", 3), ("Trần B.", 4)]);
        var page2 = (await TutorApi.ReadAsync(second)).GetProperty("items");
        var last = page2.EnumerateArray().ShouldHaveSingleItem();
        last.GetProperty("studentName").GetString().ShouldBe("Nguyễn V. A.");
        last.GetProperty("comment").GetString().ShouldBe("Rất hay");
    }

    [Fact]
    public async Task Reviews_None_ReturnsEmptyPage()
    {
        var tutor = await TutorAsync("Gia sư");

        var json = await GetJsonAsync($"{Url}/{tutor.Id}/reviews");

        json.GetProperty("totalCount").GetInt32().ShouldBe(0);
        json.GetProperty("items").GetArrayLength().ShouldBe(0);
    }

    // ---------- Khung giờ trống gần nhất + ảnh đại diện ----------

    [Fact]
    public async Task Search_NextAvailableAt_IsEarliestOpenSlot_SkipsLiveHolds_IgnoresExpiredHolds()
    {
        // Đưa đồng hồ tới một thứ Tư 10:00 giờ VN để khung rảnh gần nhất chắc chắn là thứ Hai tuần sau, 17:00.
        var now = Factory.Time.GetUtcNow();
        var local = TimeZoneInfo.ConvertTime(now, Vn).Date.AddDays(1);
        while (local.DayOfWeek != DayOfWeek.Wednesday)
        {
            local = local.AddDays(1);
        }

        Factory.Time.Advance(new DateTimeOffset(local.AddHours(10), TimeSpan.FromHours(7)) - now);
        var monday17 = new DateTimeOffset(local.AddDays(5).AddHours(17), TimeSpan.FromHours(7));

        var free = await TutorAsync("Gia sư trống");
        var held = await TutorAsync("Gia sư có người giữ chỗ");
        var noAvailability = await TutorAsync("Gia sư tạm ngưng");
        await ClearAvailabilityAsync(noAvailability);
        var student = await UserAsync("Học viên");
        // Buổi 17:00–18:30 đang giữ chỗ chờ thanh toán (còn hạn).
        await SaveAsync(NewBooking(held, student.Id, monday17));

        var items = (await GetJsonAsync(Url)).GetProperty("items").EnumerateArray().ToList();
        DateTimeOffset? NextOf(TutorProfile t) =>
            items.Single(i => i.GetProperty("id").GetGuid() == t.Id).GetProperty("nextAvailableAt")
                is { ValueKind: JsonValueKind.String } v
                ? v.GetDateTimeOffset()
                : null;

        NextOf(free).ShouldBe(monday17);
        NextOf(held).ShouldBe(monday17.AddMinutes(90));
        NextOf(noAvailability).ShouldBeNull();

        // Quá hạn giữ chỗ (15 phút) mà job nền chưa kịp nhả: khung lại được coi là trống.
        Factory.Time.Advance(TimeSpan.FromMinutes(16));
        items = (await GetJsonAsync(Url)).GetProperty("items").EnumerateArray().ToList();
        NextOf(held).ShouldBe(monday17);
    }

    [Fact]
    public async Task PublicProfile_NextAvailableAt_MatchesSearchCard_AndNullWithoutAvailability()
    {
        var now = Factory.Time.GetUtcNow();
        var local = TimeZoneInfo.ConvertTime(now, Vn).Date.AddDays(1);
        while (local.DayOfWeek != DayOfWeek.Wednesday)
        {
            local = local.AddDays(1);
        }

        Factory.Time.Advance(new DateTimeOffset(local.AddHours(10), TimeSpan.FromHours(7)) - now);
        var monday17 = new DateTimeOffset(local.AddDays(5).AddHours(17), TimeSpan.FromHours(7));
        var free = await TutorAsync("Gia sư trống");
        var none = await TutorAsync("Gia sư tạm ngưng");
        await ClearAvailabilityAsync(none);

        (await GetJsonAsync($"{Url}/{free.Id}"))
            .GetProperty("nextAvailableAt")
            .GetDateTimeOffset()
            .ShouldBe(monday17);
        var card = (await GetJsonAsync(Url))
            .GetProperty("items")
            .EnumerateArray()
            .Single(i => i.GetProperty("id").GetGuid() == free.Id);
        card.GetProperty("nextAvailableAt").GetDateTimeOffset().ShouldBe(monday17);
        (await GetJsonAsync($"{Url}/{none.Id}"))
            .GetProperty("nextAvailableAt")
            .ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Search_AvatarUrl_IsNull_WhenTutorHasNoPhoto()
    {
        var tutor = await TutorAsync("Gia sư chưa có ảnh");

        var item = (await GetJsonAsync(Url)).GetProperty("items")[0];
        item.GetProperty("id").GetGuid().ShouldBe(tutor.Id);
        item.GetProperty("avatarUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        (await GetJsonAsync($"{Url}/{tutor.Id}"))
            .GetProperty("avatarUrl")
            .ValueKind.ShouldBe(JsonValueKind.Null);
    }

    private async Task ClearAvailabilityAsync(TutorProfile tutor)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db
            .TutorAvailabilities.Where(a => a.TutorProfileId == tutor.Id)
            .ExecuteDeleteAsync(Ct);
    }

    // ---------- Lịch bận ----------

    [Fact]
    public async Task Busy_ReturnsScheduledSessionsInRange_OnlyTimes()
    {
        var tutor = await TutorAsync("Gia sư", subjects: [(_math, _grade10)]);
        var student = await UserAsync("Học viên Bí Mật");
        var start = NextMonday18();
        var booking = NewBooking(tutor, student.Id, start, weeks: 3);
        var cancelled = NewBooking(tutor, student.Id, start.AddHours(2));
        cancelled.Cancel(
            BookingParty.Student,
            null,
            Factory.Time.GetUtcNow(),
            BookingPolicy.Default
        );
        await SaveAsync(booking, cancelled);

        // Khoảng [buổi 1 + 30 phút, buổi 2 + 30 phút): giao buổi 1 (đang diễn ra) và buổi 2; buổi 3 nằm ngoài.
        var from = Iso(start.AddMinutes(30));
        var to = Iso(start.AddDays(7).AddMinutes(30));
        using var response = await _client.GetAsync(
            $"{Url}/{tutor.Id}/busy?from={from}&to={to}",
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync(Ct);
        raw.ShouldNotContain(student.Id.ToString());
        raw.ShouldNotContain(booking.Id.ToString());
        raw.ShouldNotContain("Bí Mật");
        using var doc = JsonDocument.Parse(raw);
        var slots = doc.RootElement.EnumerateArray().ToList();
        slots
            .Select(s => s.GetProperty("startsAt").GetDateTimeOffset())
            .ShouldBe([start, start.AddDays(7)]);
        slots[0].GetProperty("endsAt").GetDateTimeOffset().ShouldBe(start.AddMinutes(90));
        slots[0].EnumerateObject().Select(p => p.Name).ShouldBe(["startsAt", "endsAt"]);
    }

    [Theory]
    [InlineData(32)]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Busy_InvalidRange_Returns400(int days)
    {
        var tutor = await TutorAsync("Gia sư");
        var from = Factory.Time.GetUtcNow();

        using var response = await _client.GetAsync(
            $"{Url}/{tutor.Id}/busy?from={Iso(from)}&to={Iso(from.AddDays(days))}",
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Busy_ExactlyMaxRange_IsAllowed_AndMissingBounds_Returns400()
    {
        var tutor = await TutorAsync("Gia sư");
        var from = Factory.Time.GetUtcNow();

        using var ok = await _client.GetAsync(
            $"{Url}/{tutor.Id}/busy?from={Iso(from)}&to={Iso(from.AddDays(31))}",
            Ct
        );
        using var missing = await _client.GetAsync($"{Url}/{tutor.Id}/busy?from={Iso(from)}", Ct);

        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        missing.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---------- Rate limit ----------

    [Fact]
    public async Task PublicEndpoints_OverLimit_Return429_WithOwnBudget()
    {
        await using var limited = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:Public:PermitLimit", "2")
                .UseSetting("RateLimiting:Auth:PermitLimit", "1")
        );
        using var client = limited.CreateClient();

        (await client.GetAsync(Url, Ct)).Dispose();
        (await client.GetAsync($"{Url}/{Guid.CreateVersion7()}", Ct)).Dispose();
        using var third = await client.GetAsync(Url, Ct);

        third.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await AuthApi.ReadProblemCodeAsync(third)).ShouldBe("rate_limited");

        // Ngân sách "auth" riêng: chưa bị trừ bởi các lần tìm kiếm.
        using var login = await client.PostAsync(
            "/api/auth/login",
            new StringContent("{}", System.Text.Encoding.UTF8, "application/json"),
            Ct
        );
        login.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---------- Hỗ trợ ----------

    private async Task<List<Guid>> SearchIdsAsync(string query) =>
        Ids(await GetJsonAsync(Url + query));

    private static List<Guid> Ids(JsonElement page) =>
        page.GetProperty("items")
            .EnumerateArray()
            .Select(i => i.GetProperty("id").GetGuid())
            .ToList();

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        using var response = await _client.GetAsync(url, Ct);
        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync(Ct)
        );
        return await TutorApi.ReadAsync(response);
    }

    private static string Iso(DateTimeOffset value) =>
        Uri.EscapeDataString(value.ToString("O", CultureInfo.InvariantCulture));

    private (string From, string To) BusyRange()
    {
        var now = Factory.Time.GetUtcNow();
        return (Iso(now), Iso(now.AddDays(7)));
    }

    private async Task<TutorProfile> TutorAsync(
        string fullName,
        decimal rate = 200_000m,
        TeachingMode mode = TeachingMode.Both,
        string? area = "Cầu Giấy, Hà Nội",
        string? bio = "Gia sư tận tâm",
        int years = 3,
        TutorStatus status = TutorStatus.Approved,
        (Subject Subject, GradeLevel Grade)[]? subjects = null,
        (decimal Average, int Count)? rating = null,
        bool withCertificate = false
    )
    {
        var user = await UserAsync(fullName);
        var tutor = TutorProfile.Create(user.Id, rate, mode, bio, years, area);
        tutor.SetIntroVideo("https://youtu.be/abc");
        foreach (var (subject, grade) in subjects ?? [(_math, _grade10)])
        {
            tutor.AddSubject(subject.Id, grade.Id);
        }

        tutor.ReplaceAvailability([(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(22, 0))]);
        if (withCertificate)
        {
            tutor.AddCertificate(
                "Bằng cử nhân",
                $"certificates/{Guid.NewGuid():N}.pdf",
                "bang.pdf",
                "application/pdf",
                1234,
                Factory.Time.GetUtcNow()
            );
        }

        if (rating is { } r)
        {
            tutor.ApplyRating(r.Average, r.Count);
        }

        if (status == TutorStatus.Approved)
        {
            tutor.Approve();
        }
        else if (status == TutorStatus.Rejected)
        {
            tutor.Reject("Thiếu bằng cấp");
        }

        await SaveAsync(tutor);
        return tutor;
    }

    private async Task<AppUser> UserAsync(string fullName)
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        var user = new AppUser
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = fullName,
        };
        await SaveAsync(user);
        return user;
    }

    private async Task LockAsync(Guid userId, DateTimeOffset until)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = await db.Users.FindAsync([userId], Ct);
        user!.LockoutEnabled = true;
        user.LockoutEnd = until;
        await db.SaveChangesAsync(Ct);
    }

    /// <summary>Booking đơn đã hoàn thành buổi học + đánh giá của một học viên mới.</summary>
    private async Task ReviewAsync(
        TutorProfile tutor,
        string studentName,
        int rating,
        string? comment,
        int weekOffset
    )
    {
        var student = await UserAsync(studentName);
        var start = NextMonday18().AddDays(7 * weekOffset);
        var created = start.AddDays(-1);
        var booking = Booking.Create(
            student.Id,
            tutor,
            _math.Id,
            _grade10.Id,
            BookingMode.Online,
            start,
            90,
            1,
            created,
            Vn
        );
        booking.MarkPaid(created);
        booking.Confirm(created);
        booking.CompleteSession(booking.Sessions.Single().Id, start.AddHours(2).ToUniversalTime());
        await SaveAsync(booking, Review.Create(booking, student.Id, rating, comment));
    }

    private Booking NewBooking(
        TutorProfile tutor,
        Guid studentId,
        DateTimeOffset start,
        int weeks = 1
    ) =>
        Booking.Create(
            studentId,
            tutor,
            _math.Id,
            _grade10.Id,
            BookingMode.Online,
            start,
            90,
            weeks,
            Factory.Time.GetUtcNow(),
            Vn
        );

    /// <summary>Thứ Hai 18:00 giờ Việt Nam gần nhất cách "bây giờ" của test ít nhất 2 ngày (trong khung rảnh 17–22h).</summary>
    private DateTimeOffset NextMonday18()
    {
        var local = TimeZoneInfo.ConvertTime(Factory.Time.GetUtcNow(), Vn).Date.AddDays(2);
        while (local.DayOfWeek != DayOfWeek.Monday)
        {
            local = local.AddDays(1);
        }

        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7));
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }
}
