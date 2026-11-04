using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Bookings;

/// <summary>
/// <c>/api/bookings</c> qua HTTP thật: đặt đơn/định kỳ, trùng giờ (kể cả song song — D1), quyền sở hữu (IDOR → 404),
/// xác nhận/từ chối/huỷ theo chính sách, hoàn thành buổi, concurrency token <c>xmin</c>.
/// </summary>
public class BookingEndpointsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Url = "/api/bookings";

    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TutorApi _api = new(factory.CreateClient());
    private readonly AuthApi _auth = new(factory, factory.CreateClient());

    private Subject _math = null!;
    private GradeLevel _grade = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _math = Subject.Create("Toán", "toan");
        _grade = GradeLevel.Create("Lớp 10", "lop-10", 10);
        await SaveAsync(_math, _grade);
    }

    // ---------- Đặt lịch ----------

    [Fact]
    public async Task Create_Single_Returns201Pending_WithLocationAndTotal()
    {
        var tutor = await TutorAsync(rate: 155_555m);
        var student = await StudentAsync();
        var start = Start();

        using var response = await CreateAsync(student, Body(tutor.Profile.Id, start));

        response.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(response));
        var json = await TutorApi.ReadAsync(response);
        var id = json.GetProperty("id").GetGuid();
        response.Headers.Location!.ToString().ShouldBe($"{Url}/{id}");
        json.GetProperty("status").GetString().ShouldBe("Pending");
        json.GetProperty("type").GetString().ShouldBe("Single");
        json.GetProperty("tutorName").GetString().ShouldBe("Gia sư Toán");
        json.GetProperty("subjectName").GetString().ShouldBe("Toán");
        // 155.555 × 1,5 = 233.332,5 → 233.333 (AwayFromZero).
        json.GetProperty("totalAmount").GetDecimal().ShouldBe(233_333m);
        var session = json.GetProperty("sessions").EnumerateArray().ShouldHaveSingleItem();
        session.GetProperty("startsAt").GetDateTimeOffset().ShouldBe(start);
        session.GetProperty("durationMinutes").GetInt32().ShouldBe(90);
        json.ToString().ShouldNotContain("@example");
    }

    [Fact]
    public async Task Create_Recurring4Weeks_Creates4Sessions7DaysApart()
    {
        var tutor = await TutorAsync();
        var student = await StudentAsync();
        var start = Start();

        using var response = await CreateAsync(
            student,
            Body(tutor.Profile.Id, start, duration: 60, weeks: 4)
        );

        response.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(response));
        var json = await TutorApi.ReadAsync(response);
        json.GetProperty("type").GetString().ShouldBe("Recurring");
        json.GetProperty("sessions")
            .EnumerateArray()
            .Select(s => s.GetProperty("startsAt").GetDateTimeOffset())
            .ShouldBe([.. Enumerable.Range(0, 4).Select(w => start.AddDays(7 * w))]);
        json.GetProperty("totalAmount").GetDecimal().ShouldBe(800_000m);
    }

    [Fact]
    public async Task Create_OutsideAvailability_Returns400()
    {
        var tutor = await TutorAsync();
        var student = await StudentAsync();

        // Gia sư rảnh 06:00–22:00 giờ VN; 21:30 + 90 phút vượt khung.
        using var response = await CreateAsync(
            student,
            Body(tutor.Profile.Id, Start().AddHours(3.5))
        );

        await ShouldBeProblem(response, HttpStatusCode.BadRequest, "booking.outside_availability");
    }

    [Fact]
    public async Task Create_ModeNotSupported_Returns400()
    {
        var tutor = await TutorAsync(mode: TeachingMode.Online);
        var student = await StudentAsync();

        using var response = await CreateAsync(
            student,
            Body(tutor.Profile.Id, Start(), mode: "Offline")
        );

        await ShouldBeProblem(response, HttpStatusCode.BadRequest, "booking.mode_not_supported");
    }

    [Fact]
    public async Task Create_TutorNotApproved_Returns404()
    {
        var tutor = await TutorAsync(approved: false);
        var student = await StudentAsync();

        using var response = await CreateAsync(student, Body(tutor.Profile.Id, Start()));

        await ShouldBeProblem(response, HttpStatusCode.NotFound, "booking.tutor_not_found");
    }

    [Fact]
    public async Task Create_InvalidBody_Returns400WithFieldErrors()
    {
        var tutor = await TutorAsync();
        var student = await StudentAsync();

        using var response = await CreateAsync(
            student,
            Body(tutor.Profile.Id, Start(), duration: 45, weeks: 13)
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await TutorApi.ReadAsync(response)).GetProperty("errors");
        errors.TryGetProperty("durationMinutes", out _).ShouldBeTrue();
        errors.TryGetProperty("weeks", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Create_ByTutorRole_Returns403()
    {
        var tutor = await TutorAsync();
        var other = await TutorAsync("Gia sư khác");

        using var response = await CreateAsync(other.Token, Body(tutor.Profile.Id, Start()));

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_OverlapsExistingTutorSession_Returns409SlotTaken()
    {
        var tutor = await TutorAsync();
        var start = Start();
        await CreateOkAsync(await StudentAsync(), Body(tutor.Profile.Id, start));

        using var response = await CreateAsync(
            await StudentAsync(),
            Body(tutor.Profile.Id, start.AddMinutes(30))
        );

        await ShouldBeProblem(response, HttpStatusCode.Conflict, "booking.slot_taken");
    }

    [Fact]
    public async Task Create_StudentAlreadyBusyWithAnotherTutor_Returns409StudentConflict()
    {
        var tutorA = await TutorAsync("Gia sư A");
        var tutorB = await TutorAsync("Gia sư B");
        var student = await StudentAsync();
        var start = Start();
        await CreateOkAsync(student, Body(tutorA.Profile.Id, start));

        using var response = await CreateAsync(student, Body(tutorB.Profile.Id, start));

        await ShouldBeProblem(response, HttpStatusCode.Conflict, "booking.student_conflict");
    }

    [Fact]
    public async Task Create_ParallelSameSlot_ExactlyOneSucceeds_Others409()
    {
        var tutor = await TutorAsync();
        var students = new List<string>();
        for (var i = 0; i < 6; i++)
        {
            students.Add(await StudentAsync());
        }

        var start = Start();
        var responses = await Task.WhenAll(
            students.Select(token =>
                new TutorApi(Factory.CreateClient()).SendAsync(
                    HttpMethod.Post,
                    Url,
                    token,
                    JsonContent.Create(WithCatalog(Body(tutor.Profile.Id, start)))
                )
            )
        );

        try
        {
            var summary = string.Join(
                " | ",
                await Task.WhenAll(
                    responses.Select(async r => $"{(int)r.StatusCode} {await Text(r)}")
                )
            );
            responses.Count(r => r.StatusCode == HttpStatusCode.Created).ShouldBe(1, summary);
            foreach (var other in responses.Where(r => r.StatusCode != HttpStatusCode.Created))
            {
                other.StatusCode.ShouldBe(HttpStatusCode.Conflict, await Text(other));
                (await AuthApi.ReadProblemCodeAsync(other)).ShouldBe("booking.slot_taken");
            }
        }
        finally
        {
            foreach (var r in responses)
            {
                r.Dispose();
            }
        }

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Bookings.CountAsync(Ct)).ShouldBe(1);
        (await db.BookingSessions.CountAsync(Ct)).ShouldBe(1);
    }

    // ---------- Xem ----------

    [Fact]
    public async Task Get_PartiesAndAdmin200_OtherStudentAndTutor404()
    {
        var tutor = await TutorAsync();
        var student = await StudentAsync();
        var id = await CreateOkAsync(student, Body(tutor.Profile.Id, Start()));
        var admin = await Factory.CreateAdminAndLoginAsync(_auth);
        var otherStudent = await StudentAsync();
        var otherTutor = await TutorAsync("Gia sư khác");

        foreach (var token in new[] { student, tutor.Token, admin })
        {
            using var ok = await _api.SendAsync(HttpMethod.Get, $"{Url}/{id}", token);
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        foreach (var token in new[] { otherStudent, otherTutor.Token })
        {
            using var hidden = await _api.SendAsync(HttpMethod.Get, $"{Url}/{id}", token);
            await ShouldBeProblem(hidden, HttpStatusCode.NotFound, "booking.not_found");
        }

        using var anonymous = await _api.SendAsync(HttpMethod.Get, $"{Url}/{id}", null);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task List_StudentAndTutorViews_NewestFirst_WithCounterpartAndStatusFilter()
    {
        var tutor = await TutorAsync();
        var student = await StudentAsync("Trần Học Viên");
        var start = Start();
        var first = await CreateOkAsync(student, Body(tutor.Profile.Id, start));
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        var second = await CreateOkAsync(student, Body(tutor.Profile.Id, start.AddHours(2)));
        await CreateOkAsync(await StudentAsync(), Body(tutor.Profile.Id, start.AddHours(-3)));
        using (
            var reject = await PostAsync(
                tutor.Token,
                $"{Url}/{first}/reject",
                new { reason = "Bận" }
            )
        )
        {
            reject.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var mine = await GetJsonAsync(student, Url);
        mine.GetProperty("totalCount").GetInt32().ShouldBe(2);
        var items = mine.GetProperty("items").EnumerateArray().ToList();
        items.Select(i => i.GetProperty("id").GetGuid()).ShouldBe([second, first]);
        items[0].GetProperty("counterpartName").GetString().ShouldBe("Gia sư Toán");
        items[0].GetProperty("nextSessionStartsAt").GetDateTimeOffset().ShouldBe(start.AddHours(2));
        items[1].GetProperty("nextSessionStartsAt").ValueKind.ShouldBe(JsonValueKind.Null);

        var pending = await GetJsonAsync(student, $"{Url}?status=Pending");
        pending
            .GetProperty("items")
            .EnumerateArray()
            .Select(i => i.GetProperty("id").GetGuid())
            .ShouldBe([second]);

        var teaching = await GetJsonAsync(tutor.Token, Url);
        teaching.GetProperty("totalCount").GetInt32().ShouldBe(3);
        teaching
            .GetProperty("items")
            .EnumerateArray()
            .Select(i => i.GetProperty("counterpartName").GetString())
            .ShouldContain("Trần Học Viên");

        using var forbidden = await _api.SendAsync(HttpMethod.Get, $"{Url}?as=tutor", student);
        await ShouldBeProblem(forbidden, HttpStatusCode.Forbidden, "booking.tutor_role_required");
        using var invalid = await _api.SendAsync(HttpMethod.Get, $"{Url}?as=admin", student);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---------- Xác nhận / từ chối / huỷ ----------

    [Fact]
    public async Task Confirm_ByOwner200_ByOtherTutor404_Twice409_ByStudent403()
    {
        var tutor = await TutorAsync();
        var student = await StudentAsync();
        var id = await CreateOkAsync(student, Body(tutor.Profile.Id, Start()));
        var otherTutor = await TutorAsync("Gia sư khác");

        using (var other = await PostAsync(otherTutor.Token, $"{Url}/{id}/confirm"))
        {
            await ShouldBeProblem(other, HttpStatusCode.NotFound, "booking.not_found");
        }

        using (var byStudent = await PostAsync(student, $"{Url}/{id}/confirm"))
        {
            byStudent.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        using (var ok = await PostAsync(tutor.Token, $"{Url}/{id}/confirm"))
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(ok));
            (await TutorApi.ReadAsync(ok)).GetProperty("status").GetString().ShouldBe("Confirmed");
        }

        using var again = await PostAsync(tutor.Token, $"{Url}/{id}/confirm");
        await ShouldBeProblem(again, HttpStatusCode.Conflict, "booking.invalid_status");
    }

    [Fact]
    public async Task Reject_ByOwner_CancelsSessions_FreesSlot()
    {
        var tutor = await TutorAsync();
        var start = Start();
        var id = await CreateOkAsync(await StudentAsync(), Body(tutor.Profile.Id, start));

        using var reject = await PostAsync(tutor.Token, $"{Url}/{id}/reject", new { });

        reject.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(reject));
        var json = await TutorApi.ReadAsync(reject);
        json.GetProperty("status").GetString().ShouldBe("Rejected");
        json.GetProperty("sessions")[0].GetProperty("status").GetString().ShouldBe("Cancelled");
        await CreateOkAsync(await StudentAsync(), Body(tutor.Profile.Id, start));
    }

    [Fact]
    public async Task Cancel_ConfirmedWithin24h_ByStudent400_ByTutorWithoutReason400_WithReason200()
    {
        MoveClockToLocalMorning();
        var tutor = await TutorAsync();
        var student = await StudentAsync();
        // Bắt đầu sau 20 giờ (đủ mốc tối thiểu 2 giờ, nhưng trong cửa sổ huỷ 24 giờ).
        var id = await CreateOkAsync(student, Body(tutor.Profile.Id, StartInHours(20)));
        using (var confirm = await PostAsync(tutor.Token, $"{Url}/{id}/confirm"))
        {
            confirm.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using (var late = await PostAsync(student, $"{Url}/{id}/cancel", new { reason = "Bận" }))
        {
            await ShouldBeProblem(
                late,
                HttpStatusCode.BadRequest,
                "booking.cancellation_window_passed"
            );
        }

        using (var noReason = await PostAsync(tutor.Token, $"{Url}/{id}/cancel", new { }))
        {
            await ShouldBeProblem(
                noReason,
                HttpStatusCode.BadRequest,
                "booking.cancel_reason_required"
            );
        }

        using (
            var stranger = await PostAsync(
                await StudentAsync(),
                $"{Url}/{id}/cancel",
                new { reason = "x" }
            )
        )
        {
            await ShouldBeProblem(stranger, HttpStatusCode.NotFound, "booking.not_found");
        }

        using var ok = await PostAsync(tutor.Token, $"{Url}/{id}/cancel", new { reason = "Ốm" });
        ok.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(ok));
        var json = await TutorApi.ReadAsync(ok);
        json.GetProperty("status").GetString().ShouldBe("Cancelled");
        json.GetProperty("cancelledBy").GetString().ShouldBe("Tutor");
    }

    [Fact]
    public async Task Cancel_PendingByStudent_WithoutBody_Returns200()
    {
        MoveClockToLocalMorning();
        var tutor = await TutorAsync();
        var student = await StudentAsync();
        var id = await CreateOkAsync(student, Body(tutor.Profile.Id, StartInHours(5)));

        using var ok = await PostAsync(student, $"{Url}/{id}/cancel");

        ok.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(ok));
        (await TutorApi.ReadAsync(ok)).GetProperty("cancelledBy").GetString().ShouldBe("Student");
    }

    // ---------- Hoàn thành buổi ----------

    [Fact]
    public async Task Complete_BeforeEnd400_AfterEnd200_ThenBookingCompleted()
    {
        MoveClockToLocalMorning();
        var tutor = await TutorAsync();
        var student = await StudentAsync();
        var id = await CreateOkAsync(student, Body(tutor.Profile.Id, StartInHours(3)));
        using (var confirm = await PostAsync(tutor.Token, $"{Url}/{id}/confirm"))
        {
            confirm.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        var sessionId = (await GetJsonAsync(student, $"{Url}/{id}"))
            .GetProperty("sessions")[0]
            .GetProperty("id")
            .GetGuid();
        var completeUrl = $"{Url}/{id}/sessions/{sessionId}/complete";

        using (var early = await PostAsync(tutor.Token, completeUrl))
        {
            await ShouldBeProblem(early, HttpStatusCode.BadRequest, "booking.session_not_ended");
        }

        // Tới sau giờ kết thúc (3 giờ + 90 phút); token cũ hết hạn theo đồng hồ giả nên đăng nhập lại.
        Factory.Time.Advance(TimeSpan.FromHours(5));
        var tutorToken = await LoginAsync(tutor.Email);

        using (
            var wrongSession = await PostAsync(
                tutorToken,
                $"{Url}/{id}/sessions/{Guid.CreateVersion7()}/no-show"
            )
        )
        {
            await ShouldBeProblem(
                wrongSession,
                HttpStatusCode.NotFound,
                "booking.session_not_found"
            );
        }

        using var ok = await PostAsync(tutorToken, completeUrl);
        ok.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(ok));
        var json = await TutorApi.ReadAsync(ok);
        json.GetProperty("status").GetString().ShouldBe("Completed");
        json.GetProperty("sessions")[0].GetProperty("status").GetString().ShouldBe("Completed");

        using var again = await PostAsync(tutorToken, completeUrl);
        again.StatusCode.ShouldBe(HttpStatusCode.Conflict);
    }

    // ---------- Chốt ở CSDL ----------

    [Fact]
    public async Task AppDbContextPort_OverlappingSessions_TranslatesExclusionViolation()
    {
        // Tái hiện chắc chắn nhánh race: hai booking chồng giờ cùng gia sư được lưu mà không qua bước kiểm trước.
        var tutor = await TutorAsync();
        var start = Start();
        var now = Factory.Time.GetUtcNow();
        var vn = TimeZoneInfo.FindSystemTimeZoneById(BookingPolicy.TimeZoneId);
        Booking NewBooking(Guid studentId, DateTimeOffset at) =>
            Booking.Create(
                studentId,
                tutor.Profile,
                _math.Id,
                _grade.Id,
                BookingMode.Online,
                at,
                90,
                1,
                now,
                vn
            );
        var s1 = await Factory.CreateUserAsync($"a-{Guid.NewGuid():N}@example.com", "Student");
        var s2 = await Factory.CreateUserAsync($"b-{Guid.NewGuid():N}@example.com", "Student");
        await SaveAsync(NewBooking(s1, start));

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        db.Add(NewBooking(s2, start.AddMinutes(30)));

        var ex = await Should.ThrowAsync<ExclusionConstraintViolationException>(() =>
            db.SaveChangesAsync(Ct)
        );
        ex.ConstraintName.ShouldBe("ex_booking_sessions_tutor_no_overlap");
    }

    // ---------- Concurrency token ----------

    [Fact]
    public async Task StaleBookingUpdate_ThrowsConcurrencyConflict_InsteadOfOverwriting()
    {
        var tutor = await TutorAsync();
        var start = Start();
        var id = await CreateOkAsync(await StudentAsync(), Body(tutor.Profile.Id, start, weeks: 2));
        using (var confirm = await PostAsync(tutor.Token, $"{Url}/{id}/confirm"))
        {
            confirm.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await using var scopeA = Factory.CreateScope();
        await using var scopeB = Factory.CreateScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<IAppDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<IAppDbContext>();
        var a = (
            await scopeA
                .ServiceProvider.GetRequiredService<IBookingRepository>()
                .GetByIdAsync(id, Ct)
        )!;
        var b = (
            await scopeB
                .ServiceProvider.GetRequiredService<IBookingRepository>()
                .GetByIdAsync(id, Ct)
        )!;

        // A: gia sư huỷ. B (đọc trước khi A lưu): hoàn thành buổi 1 — chỉ đổi dòng buổi học, booking vẫn Confirmed.
        a.Cancel(BookingParty.Tutor, "Ốm", start.AddHours(2), BookingPolicy.Default);
        await dbA.SaveChangesAsync(Ct);
        b.CompleteSession(b.Sessions.OrderBy(s => s.StartsAt).First().Id, start.AddHours(2));

        await Should.ThrowAsync<ConcurrencyConflictException>(() => dbB.SaveChangesAsync(Ct));

        await using var check = Factory.CreateScope();
        var db = check.ServiceProvider.GetRequiredService<AppDbContext>();
        (
            await db
                .BookingSessions.Where(s => s.BookingId == id)
                .Select(s => s.Status)
                .ToListAsync(Ct)
        ).ShouldAllBe(s => s == SessionStatus.Cancelled);
    }

    [Fact]
    public async Task ParallelConfirmAndCancel_OneWins_OtherGets409()
    {
        var tutor = await TutorAsync();
        var student = await StudentAsync();
        var id = await CreateOkAsync(student, Body(tutor.Profile.Id, Start()));

        var confirm = new TutorApi(Factory.CreateClient()).SendAsync(
            HttpMethod.Post,
            $"{Url}/{id}/confirm",
            tutor.Token
        );
        var cancel = new TutorApi(Factory.CreateClient()).SendAsync(
            HttpMethod.Post,
            $"{Url}/{id}/cancel",
            student,
            JsonContent.Create(new { reason = "Đổi ý" })
        );
        using var r1 = await confirm;
        using var r2 = await cancel;

        new[] { r1.StatusCode, r2.StatusCode }
            .Count(s => s == HttpStatusCode.OK)
            .ShouldBeGreaterThanOrEqualTo(1);
        foreach (var r in new[] { r1, r2 }.Where(r => r.StatusCode != HttpStatusCode.OK))
        {
            r.StatusCode.ShouldBe(HttpStatusCode.Conflict, await Text(r));
            (await AuthApi.ReadProblemCodeAsync(r)).ShouldBeOneOf(
                "booking.concurrency_conflict",
                "booking.invalid_status"
            );
        }

        // Hai thao tác đều thành công chỉ khi tuần tự (xác nhận rồi huỷ): trạng thái cuối luôn nhất quán.
        var final = (await GetJsonAsync(student, $"{Url}/{id}")).GetProperty("status").GetString();
        final.ShouldBeOneOf("Confirmed", "Cancelled");
    }

    // ---------- Hỗ trợ ----------

    private sealed record TutorAccount(TutorProfile Profile, string Token, string Email);

    private static object Body(
        Guid tutorId,
        DateTimeOffset start,
        int duration = 90,
        int? weeks = null,
        string mode = "Online"
    ) =>
        new
        {
            tutorId,
            subjectId = (Guid?)null,
            gradeLevelId = (Guid?)null,
            mode,
            startsAt = start,
            durationMinutes = duration,
            weeks,
        };

    private Task<HttpResponseMessage> CreateAsync(string token, object body) =>
        _api.SendAsync(HttpMethod.Post, Url, token, JsonContent.Create(WithCatalog(body)));

    /// <summary>Gắn môn/cấp của test vào body (Body() để null cho gọn).</summary>
    private System.Text.Json.Nodes.JsonObject WithCatalog(object body)
    {
        var json = JsonSerializer.SerializeToNode(body)!.AsObject();
        json["subjectId"] = _math.Id;
        json["gradeLevelId"] = _grade.Id;
        return json;
    }

    private async Task<Guid> CreateOkAsync(string token, object body)
    {
        using var response = await CreateAsync(token, body);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(response));
        return (await TutorApi.ReadAsync(response)).GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> PostAsync(string token, string url, object? body = null) =>
        _api.SendAsync(HttpMethod.Post, url, token, body is null ? null : JsonContent.Create(body));

    private async Task<JsonElement> GetJsonAsync(string token, string url)
    {
        using var response = await _api.SendAsync(HttpMethod.Get, url, token);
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

    /// <summary>18:00 giờ VN, ít nhất 2 ngày sau "bây giờ" của đồng hồ giả.</summary>
    private DateTimeOffset Start()
    {
        var local = TimeZoneInfo.ConvertTime(Factory.Time.GetUtcNow(), Vn).Date.AddDays(2);
        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7)).ToUniversalTime();
    }

    /// <summary>
    /// Tiến đồng hồ giả (dùng chung cả collection, chỉ tiến) tới 08:00 giờ VN kế tiếp — gọi ĐẦU test, trước khi lấy
    /// token. Các test dùng <see cref="StartInHours"/> cần "bây giờ + vài giờ" rơi vào khung rảnh; nếu đồng hồ đang ở
    /// buổi tối (giờ thật hoặc do test khác tiến giờ), mốc bị dời sang sáng hôm sau và lệch khoảng giờ mà test giả định.
    /// </summary>
    private void MoveClockToLocalMorning()
    {
        var now = Factory.Time.GetUtcNow();
        var local = TimeZoneInfo.ConvertTime(now, Vn);
        var day = local.Hour < 8 ? local.Date : local.Date.AddDays(1);
        var morning = new DateTimeOffset(day.AddHours(8), TimeSpan.FromHours(7));
        Factory.Time.Advance(morning - now);
    }

    /// <summary>Mốc 30 phút đầu tiên sau "bây giờ" + <paramref name="hours"/> giờ, kẹp vào 06:00–20:00 giờ VN.</summary>
    private DateTimeOffset StartInHours(int hours)
    {
        var now = Factory.Time.GetUtcNow();
        var target = now.AddHours(hours);
        var ticks = TimeSpan.FromMinutes(30).Ticks;
        target = new DateTimeOffset((target.UtcTicks + ticks - 1) / ticks * ticks, TimeSpan.Zero);
        var local = TimeZoneInfo.ConvertTime(target, Vn);
        if (local.Hour < 6 || local.Hour >= 20)
        {
            // Ngoài giờ rảnh: dời tới 06:00 hôm sau (vẫn ≥ hours giờ nữa).
            var day = local.Hour >= 20 ? local.Date.AddDays(1) : local.Date;
            target = new DateTimeOffset(day.AddHours(6), TimeSpan.FromHours(7)).ToUniversalTime();
        }

        return target;
    }

    private async Task<string> StudentAsync(string fullName = "Học viên")
    {
        var email = $"hv-{Guid.NewGuid():N}@example.com";
        await Factory.CreateUserAsync(email, "Student", fullName);
        return await LoginAsync(email);
    }

    private async Task<TutorAccount> TutorAsync(
        string fullName = "Gia sư Toán",
        decimal rate = 200_000m,
        TeachingMode mode = TeachingMode.Online,
        bool approved = true
    )
    {
        var email = $"gs-{Guid.NewGuid():N}@example.com";
        var userId = await Factory.CreateUserAsync(email, "Tutor", fullName);
        var profile = TutorProfile.Create(
            userId,
            rate,
            mode,
            area: mode == TeachingMode.Online ? null : "Cầu Giấy, Hà Nội"
        );
        profile.AddSubject(_math.Id, _grade.Id);
        profile.ReplaceAvailability(
            Enum.GetValues<DayOfWeek>().Select(d => (d, new TimeOnly(6, 0), new TimeOnly(22, 0)))
        );
        if (approved)
        {
            profile.Approve();
        }

        await SaveAsync(profile);
        return new TutorAccount(profile, await LoginAsync(email), email);
    }

    private async Task<string> LoginAsync(string email)
    {
        using var login = await _auth.LoginAsync(email);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await TutorApi.ReadAsync(login)).GetProperty("accessToken").GetString()!;
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }
}
