using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Kịch bản số dư escrow qua API + job thật (GD3 Task 4): hoàn tiền khi từ chối/hết hạn/huỷ, giải ngân sau cửa sổ khiếu
/// nại (gia sư 90%, nền tảng 10%, làm tròn), vắng mặt, khiếu nại + admin chốt, giải ngân chạy lặp/song song không trả
/// đôi. Sau mỗi kịch bản kiểm số dư từng tài khoản và bất biến sổ cái (<see cref="LedgerAssertions"/>).
/// </summary>
public class EscrowScenarioTests(ApiFactory factory) : DatabaseTest(factory)
{
    /// <summary>90 phút × 200.000đ/giờ.</summary>
    private const decimal Amount = 300_000m;
    private const decimal TutorShare = 270_000m;
    private const decimal Fee = 30_000m;

    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client = factory.CreateClient();

    private Subject _math = null!;
    private GradeLevel _grade = null!;
    private TutorProfile _tutor = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _math = Subject.Create("Toán", "toan");
        _grade = GradeLevel.Create("Lớp 10", "lop-10", 10);
        await SaveAsync(_math, _grade);
        _tutor = await TutorAsync(200_000m);
    }

    // ---------- Hoàn tiền ----------

    [Fact]
    public async Task TutorRejects_StudentRefunded100Percent()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student);

        await ShouldSucceedAsync(await AsTutorAsync(_tutor, $"/api/bookings/{booking}/reject"));

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.GatewayClearing, -Amount)
        );
        (await Factory.JournalCountAsync("Refund", booking)).ShouldBe(1);
    }

    [Fact]
    public async Task PendingExpires_StudentRefunded()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student);
        Factory.Time.Advance(TimeSpan.FromHours(49));

        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(1);
        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(0);

        (await BookingAsync(booking)).Status.ShouldBe(BookingStatus.Expired);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount)
        );
        (await Factory.JournalCountAsync("Refund", booking)).ShouldBe(1);
    }

    [Fact]
    public async Task StudentCancelsRecurring4_AfterFirstReleased_Refunds3Sessions()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student, weeks: 4);
        await ConfirmAsync(booking);
        var first = (await BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).First();
        await CompleteAsync(booking, first);
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await ReleaseAsync()).ShouldBe(1);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 3 * Amount),
            (LedgerAccountKey.Available(_tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );

        await ShouldSucceedAsync(await AsStudentAsync(student, $"/api/bookings/{booking}/cancel"));

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 3 * Amount),
            (LedgerAccountKey.Available(_tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.GatewayClearing, -4 * Amount)
        );
        var sessions = (await BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).ToList();
        sessions[0].PayoutStatus.ShouldBe(PayoutStatus.Released);
        sessions.Skip(1).ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Refunded);
    }

    [Fact]
    public async Task TutorCancelsConfirmed_StudentRefunded()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student);
        await ConfirmAsync(booking);

        await ShouldSucceedAsync(
            await AsTutorAsync(_tutor, $"/api/bookings/{booking}/cancel", new { reason = "Ốm" })
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.Available(_tutor.UserId), 0m)
        );
    }

    // ---------- Giải ngân ----------

    [Fact]
    public async Task Complete_NotReleasedBefore24h_ThenTutor90PercentPlatform10_RoundedAwayFromZero()
    {
        // 199.999đ/giờ × 90 phút = 299.998,5 ⇒ 299.999đ/buổi; phí 10% = 29.999,9 ⇒ 30.000đ; gia sư 269.999đ.
        var tutor = await TutorAsync(199_999m);
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student, tutor: tutor);
        await ConfirmAsync(booking, tutor);
        var session = (await BookingAsync(booking)).Sessions.Single();
        session.Amount.ShouldBe(299_999m);
        await CompleteAsync(booking, session, tutor);

        Factory.Time.Advance(TimeSpan.FromHours(24) - TimeSpan.FromMinutes(1));
        (await ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 299_999m),
            (LedgerAccountKey.Available(tutor.UserId), 0m)
        );

        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        (await ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(tutor.UserId), 269_999m),
            (LedgerAccountKey.PlatformRevenue, 30_000m),
            (LedgerAccountKey.Available(student), 0m)
        );
        (await BookingAsync(booking))
            .Sessions.Single()
            .PayoutStatus.ShouldBe(PayoutStatus.Released);
    }

    [Fact]
    public async Task NoShow_ReleasedToTutorAfterWindow()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student);
        await ConfirmAsync(booking);
        var session = (await BookingAsync(booking)).Sessions.Single();
        Factory.Time.Advance(session.EndsAt.AddMinutes(5) - Factory.Time.GetUtcNow());

        await ShouldSucceedAsync(
            await AsTutorAsync(_tutor, $"/api/bookings/{booking}/sessions/{session.Id}/no-show")
        );
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(_tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );
    }

    [Fact]
    public async Task Release_RunTwiceAndInParallel_PaysEachSessionOnce()
    {
        var bookings = new List<Guid>();
        for (var day = 0; day < 3; day++)
        {
            var student = await StudentAsync();
            var booking = await BookPaidAsync(student, start: Start().AddDays(day));
            await ConfirmAsync(booking);
            bookings.Add(booking);
        }

        var last = (await BookingAsync(bookings[^1])).Sessions.Single();
        Factory.Time.Advance(last.EndsAt.AddMinutes(5) - Factory.Time.GetUtcNow());
        foreach (var booking in bookings)
        {
            var session = (await BookingAsync(booking)).Sessions.Single();
            await ShouldSucceedAsync(
                await AsTutorAsync(
                    _tutor,
                    $"/api/bookings/{booking}/sessions/{session.Id}/complete"
                )
            );
        }

        Factory.Time.Advance(TimeSpan.FromHours(24));
        var results = await Task.WhenAll(
            Enumerable.Range(0, 4).Select(_ => SendAsync(new ReleaseDuePayoutsCommand()))
        );
        results.Sum().ShouldBe(3);
        (await ReleaseAsync()).ShouldBe(0);

        (await Factory.JournalCountAsync("Release")).ShouldBe(3);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(_tutor.UserId), 3 * TutorShare),
            (LedgerAccountKey.PlatformRevenue, 3 * Fee)
        );
    }

    [Fact]
    public async Task CancelConfirmed_WithPastUnsettledSession_ThenComplete_StillReleases()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student, weeks: 2);
        await ConfirmAsync(booking);
        var first = (await BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).First();
        Factory.Time.Advance(first.EndsAt.AddMinutes(5) - Factory.Time.GetUtcNow());

        await ShouldSucceedAsync(await AsStudentAsync(student, $"/api/bookings/{booking}/cancel"));
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(student), Amount)
        );

        await ShouldSucceedAsync(
            await AsTutorAsync(_tutor, $"/api/bookings/{booking}/sessions/{first.Id}/complete")
        );
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await ReleaseAsync()).ShouldBe(1);

        (await BookingAsync(booking)).Status.ShouldBe(BookingStatus.Cancelled);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.Available(_tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );
    }

    // ---------- Khiếu nại ----------

    [Fact]
    public async Task Dispute_StopsRelease_TutorSeesDisputed_AdminRefunds()
    {
        var (student, booking, session) = await CompletedSessionAsync();

        using (var opened = await OpenDisputeAsync(student, booking, session, "Gia sư vào muộn"))
        {
            opened.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(opened));
            var dto = await TutorApi.ReadAsync(opened);
            dto.GetProperty("amount").GetDecimal().ShouldBe(Amount);
            dto.GetProperty("status").GetString().ShouldBe("Open");
        }

        // Gia sư thấy buổi đang bị khiếu nại trong BookingDto.
        using (
            var view = await SendAsJsonAsync(
                HttpMethod.Get,
                $"/api/bookings/{booking}",
                Factory.TokenFor(_tutor.UserId, Roles.Tutor)
            )
        )
        {
            view.StatusCode.ShouldBe(HttpStatusCode.OK);
            (await TutorApi.ReadAsync(view))
                .GetProperty("sessions")[0]
                .GetProperty("payoutStatus")
                .GetString()
                .ShouldBe("Disputed");
        }

        Factory.Time.Advance(TimeSpan.FromHours(30));
        (await ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(_tutor.UserId), 0m)
        );

        var admin = await AdminAsync();
        var disputeId = await SingleOpenDisputeAsync(admin, student);
        using (var resolved = await ResolveAsync(admin, disputeId, "refund", "Gia sư vi phạm"))
        {
            resolved.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(resolved));
            (await TutorApi.ReadAsync(resolved))
                .GetProperty("status")
                .GetString()
                .ShouldBe("Refunded");
        }

        using (var again = await ResolveAsync(admin, disputeId, "release", "Đổi ý"))
        {
            await ShouldBeProblemAsync(again, HttpStatusCode.Conflict, "dispute.already_resolved");
        }

        (await ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.Available(_tutor.UserId), 0m),
            (LedgerAccountKey.PlatformRevenue, 0m)
        );
    }

    [Fact]
    public async Task Dispute_AdminReleases_TutorPaidMinusFee()
    {
        var (student, booking, session) = await CompletedSessionAsync();
        using (var opened = await OpenDisputeAsync(student, booking, session, "Không hài lòng"))
        {
            opened.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        var admin = await AdminAsync();
        var disputeId = await SingleOpenDisputeAsync(admin, student);
        using (var resolved = await ResolveAsync(admin, disputeId, "release", "Buổi học hợp lệ"))
        {
            resolved.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(resolved));
        }

        Factory.Time.Advance(TimeSpan.FromHours(30));
        (await ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 0m),
            (LedgerAccountKey.Available(_tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );
        (await BookingAsync(booking))
            .Sessions.Single()
            .PayoutStatus.ShouldBe(PayoutStatus.Released);
    }

    [Fact]
    public async Task Dispute_Errors_Ownership_Validation_StateAndWindow()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student, weeks: 2);
        await ConfirmAsync(booking);
        var sessions = (await BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).ToList();
        await CompleteAsync(booking, sessions[0]);
        var url = $"/api/bookings/{booking}/sessions/{sessions[0].Id}/dispute";

        var stranger = await StudentAsync();
        using (var r = await OpenDisputeAsync(stranger, booking, sessions[0], "x"))
        {
            await ShouldBeProblemAsync(r, HttpStatusCode.NotFound, "booking.not_found");
        }

        using (
            var r = await SendAsJsonAsync(
                HttpMethod.Post,
                url,
                Factory.TokenFor(_tutor.UserId, Roles.Tutor),
                new { reason = "x" }
            )
        )
        {
            r.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        using (var r = await OpenDisputeAsync(student, booking, sessions[0], "  "))
        {
            r.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        using (var r = await OpenDisputeAsync(student, booking, sessions[0], new string('a', 2001)))
        {
            r.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        using (var r = await OpenDisputeAsync(student, booking, sessions[1], "Chưa học"))
        {
            await ShouldBeProblemAsync(r, HttpStatusCode.Conflict, "dispute.window_closed");
        }

        using (var r = await OpenDisputeAsync(student, booking, sessions[0], "Lần 1"))
        {
            r.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        using (var r = await OpenDisputeAsync(student, booking, sessions[0], "Lần 2"))
        {
            await ShouldBeProblemAsync(r, HttpStatusCode.Conflict, "dispute.already_exists");
        }

        using (
            var r = await SendAsJsonAsync(
                HttpMethod.Get,
                "/api/admin/disputes",
                Factory.StudentToken(student)
            )
        )
        {
            r.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        var admin = await AdminAsync();
        var disputeId = await SingleOpenDisputeAsync(admin, student);
        using (var r = await ResolveAsync(admin, disputeId, "pay", "ghi chú"))
        {
            r.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        using (var r = await ResolveAsync(admin, Guid.NewGuid(), "refund", "ghi chú"))
        {
            await ShouldBeProblemAsync(r, HttpStatusCode.NotFound, "dispute.not_found");
        }

        await Factory.ShouldHaveConsistentLedgerAsync();
    }

    [Fact]
    public async Task Dispute_AfterWindow_Returns409_AndSessionIsReleased()
    {
        var (student, booking, session) = await CompletedSessionAsync();
        Factory.Time.Advance(TimeSpan.FromHours(24));

        using (var r = await OpenDisputeAsync(student, booking, session, "Muộn"))
        {
            await ShouldBeProblemAsync(r, HttpStatusCode.Conflict, "dispute.window_closed");
        }

        (await ReleaseAsync()).ShouldBe(1);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(_tutor.UserId), TutorShare)
        );
    }

    // ---------- Hỗ trợ ----------

    private async Task<(Guid Student, Guid Booking, BookingSession Session)> CompletedSessionAsync()
    {
        var student = await StudentAsync();
        var booking = await BookPaidAsync(student);
        await ConfirmAsync(booking);
        var session = (await BookingAsync(booking)).Sessions.Single();
        await CompleteAsync(booking, session);
        return (student, booking, session);
    }

    private async Task<TutorProfile> TutorAsync(decimal hourlyRate)
    {
        var userId = await Factory.CreateUserAsync(
            $"gs-{Guid.NewGuid():N}@example.com",
            Roles.Tutor,
            "Gia sư Toán"
        );
        var tutor = TutorProfile.Create(userId, hourlyRate, TeachingMode.Online);
        tutor.AddSubject(_math.Id, _grade.Id);
        tutor.ReplaceAvailability(
            Enum.GetValues<DayOfWeek>().Select(d => (d, new TimeOnly(6, 0), new TimeOnly(22, 0)))
        );
        tutor.Approve();
        await SaveAsync(tutor);
        return tutor;
    }

    private Task<Guid> StudentAsync() =>
        Factory.CreateUserAsync($"hv-{Guid.NewGuid():N}@example.com", Roles.Student, "Học viên");

    private async Task<Guid> AdminAsync() =>
        await Factory.CreateUserAsync(
            $"ad-{Guid.NewGuid():N}@example.com",
            Roles.Admin,
            "Quản trị"
        );

    /// <summary>Đặt lịch qua API rồi thanh toán qua IPN thật ⇒ <c>Pending</c>, tiền ở Escrow học viên.</summary>
    private async Task<Guid> BookPaidAsync(
        Guid student,
        int weeks = 1,
        DateTimeOffset? start = null,
        TutorProfile? tutor = null
    )
    {
        using var response = await SendAsJsonAsync(
            HttpMethod.Post,
            "/api/bookings",
            Factory.StudentToken(student),
            new
            {
                tutorId = (tutor ?? _tutor).Id,
                subjectId = _math.Id,
                gradeLevelId = _grade.Id,
                mode = "Online",
                startsAt = start ?? Start(),
                durationMinutes = 90,
                weeks,
            }
        );
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await Text(response));
        var id = (await TutorApi.ReadAsync(response)).GetProperty("id").GetGuid();
        await Factory.MarkBookingPaidAsync(id);
        return id;
    }

    private async Task ConfirmAsync(Guid booking, TutorProfile? tutor = null) =>
        await ShouldSucceedAsync(
            await AsTutorAsync(tutor ?? _tutor, $"/api/bookings/{booking}/confirm")
        );

    /// <summary>Tiến đồng hồ qua giờ kết thúc buổi (nếu chưa) rồi gia sư đánh dấu hoàn thành.</summary>
    private async Task CompleteAsync(
        Guid booking,
        BookingSession session,
        TutorProfile? tutor = null
    )
    {
        var after = session.EndsAt.AddMinutes(5);
        if (Factory.Time.GetUtcNow() < after)
        {
            Factory.Time.Advance(after - Factory.Time.GetUtcNow());
        }

        await ShouldSucceedAsync(
            await AsTutorAsync(
                tutor ?? _tutor,
                $"/api/bookings/{booking}/sessions/{session.Id}/complete"
            )
        );
    }

    private Task<HttpResponseMessage> OpenDisputeAsync(
        Guid student,
        Guid booking,
        BookingSession session,
        string reason
    ) =>
        SendAsJsonAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/sessions/{session.Id}/dispute",
            Factory.StudentToken(student),
            new { reason }
        );

    private Task<HttpResponseMessage> ResolveAsync(
        Guid admin,
        Guid disputeId,
        string action,
        string note
    ) =>
        SendAsJsonAsync(
            HttpMethod.Post,
            $"/api/admin/disputes/{disputeId}/resolve",
            Factory.TokenFor(admin, Roles.Admin),
            new { action, note }
        );

    /// <summary>Admin xem danh sách khiếu nại mở: đúng một mục, kèm hai bên và số tiền; trả id.</summary>
    private async Task<Guid> SingleOpenDisputeAsync(Guid admin, Guid student)
    {
        using var response = await SendAsJsonAsync(
            HttpMethod.Get,
            "/api/admin/disputes?status=Open&page=1&pageSize=10",
            Factory.TokenFor(admin, Roles.Admin)
        );
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await Text(response));
        var page = await TutorApi.ReadAsync(response);
        page.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var item = page.GetProperty("items")[0];
        item.GetProperty("studentId").GetGuid().ShouldBe(student);
        item.GetProperty("studentName").GetString().ShouldBe("Học viên");
        item.GetProperty("tutorName").GetString().ShouldBe("Gia sư Toán");
        item.GetProperty("amount").GetDecimal().ShouldBe(Amount);
        item.GetProperty("payoutStatus").GetString().ShouldBe("Disputed");
        return item.GetProperty("id").GetGuid();
    }

    private Task<HttpResponseMessage> AsTutorAsync(
        TutorProfile tutor,
        string url,
        object? body = null
    ) =>
        SendAsJsonAsync(
            HttpMethod.Post,
            url,
            Factory.TokenFor(tutor.UserId, Roles.Tutor),
            body ?? new { }
        );

    private Task<HttpResponseMessage> AsStudentAsync(Guid student, string url) =>
        SendAsJsonAsync(HttpMethod.Post, url, Factory.StudentToken(student), new { });

    private Task<HttpResponseMessage> SendAsJsonAsync(
        HttpMethod method,
        string url,
        string token,
        object? body = null
    )
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _client.SendAsync(request, Ct);
    }

    private static async Task ShouldSucceedAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.IsSuccessStatusCode.ShouldBeTrue(await Text(response));
        }
    }

    private static async Task ShouldBeProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string code
    )
    {
        response.StatusCode.ShouldBe(status, await Text(response));
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe(code);
    }

    private async Task<TResponse> SendAsync<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = Factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }

    private Task<int> ReleaseAsync() => SendAsync(new ReleaseDuePayoutsCommand());

    private async Task<Booking> BookingAsync(Guid id)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Bookings.AsNoTracking()
            .Include(b => b.Sessions)
            .SingleAsync(b => b.Id == id, Ct);
    }

    /// <summary>18:00 giờ VN, ít nhất 2 ngày sau "bây giờ" của đồng hồ giả.</summary>
    private DateTimeOffset Start()
    {
        var local = TimeZoneInfo.ConvertTime(Factory.Time.GetUtcNow(), Vn).Date.AddDays(2);
        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7)).ToUniversalTime();
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }

    private static Task<string> Text(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(Ct);
}
