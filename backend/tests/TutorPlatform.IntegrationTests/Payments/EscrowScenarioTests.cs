using System.Net;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Kịch bản số dư escrow qua API + job thật (GD3 Task 4): hoàn tiền khi từ chối/hết hạn/huỷ, giải ngân sau cửa sổ khiếu
/// nại (gia sư 90%, nền tảng 10%, làm tròn), vắng mặt, khiếu nại + admin chốt, giải ngân chạy lặp/song song không trả
/// đôi. Sau mỗi kịch bản kiểm số dư từng tài khoản và bất biến sổ cái (<see cref="LedgerAssertions"/>). Dữ liệu nền và
/// thao tác chung (đặt + trả lịch, xác nhận, giải ngân) dùng <see cref="PaymentScenario"/>.
/// </summary>
public class EscrowScenarioTests(ApiFactory factory) : DatabaseTest(factory)
{
    /// <summary>90 phút × 200.000đ/giờ.</summary>
    private const decimal Amount = PaymentScenario.SessionAmount;
    private const decimal TutorShare = PaymentScenario.TutorShare;
    private const decimal Fee = PaymentScenario.Fee;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    // ---------- Hoàn tiền ----------

    [Fact]
    public async Task TutorRejects_StudentRefunded100Percent()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);

        await PaymentScenario.ShouldSucceedAsync(
            await AsTutorAsync(_s.Tutor, $"/api/bookings/{booking}/reject")
        );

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
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        Factory.Time.Advance(TimeSpan.FromHours(49));

        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(1);
        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(0);

        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Expired);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount)
        );
        (await Factory.JournalCountAsync("Refund", booking)).ShouldBe(1);
    }

    [Fact]
    public async Task StudentCancelsRecurring4_AfterFirstReleased_Refunds3Sessions()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, weeks: 4);
        await _s.ConfirmAsync(booking);
        var first = (await _s.BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).First();
        await CompleteAsync(booking, first);
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 3 * Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );

        await PaymentScenario.ShouldSucceedAsync(
            await AsStudentAsync(student, $"/api/bookings/{booking}/cancel")
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 3 * Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee),
            (LedgerAccountKey.GatewayClearing, -4 * Amount)
        );
        var sessions = (await _s.BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).ToList();
        sessions[0].PayoutStatus.ShouldBe(PayoutStatus.Released);
        sessions.Skip(1).ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Refunded);
    }

    [Fact]
    public async Task TutorCancelsConfirmed_StudentRefunded()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);

        await PaymentScenario.ShouldSucceedAsync(
            await AsTutorAsync(_s.Tutor, $"/api/bookings/{booking}/cancel", new { reason = "Ốm" })
        );

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), 0m)
        );
    }

    // ---------- Giải ngân ----------

    [Fact]
    public async Task Complete_NotReleasedBefore24h_ThenTutor90PercentPlatform10_RoundedAwayFromZero()
    {
        // 199.999đ/giờ × 90 phút = 299.998,5 ⇒ 299.999đ/buổi; phí 10% = 29.999,9 ⇒ 30.000đ; gia sư 269.999đ.
        var tutor = await _s.TutorAsync(199_999m);
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, tutor: tutor);
        await _s.ConfirmAsync(booking, tutor);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        session.Amount.ShouldBe(299_999m);
        await CompleteAsync(booking, session, tutor);

        Factory.Time.Advance(TimeSpan.FromHours(24) - TimeSpan.FromMinutes(1));
        (await _s.ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 299_999m),
            (LedgerAccountKey.Available(tutor.UserId), 0m)
        );

        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        (await _s.ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(tutor.UserId), 269_999m),
            (LedgerAccountKey.PlatformRevenue, 30_000m),
            (LedgerAccountKey.Available(student), 0m)
        );
        (await _s.BookingAsync(booking))
            .Sessions.Single()
            .PayoutStatus.ShouldBe(PayoutStatus.Released);
    }

    [Fact]
    public async Task NoShow_ReleasedToTutorAfterWindow()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        Factory.Time.Advance(session.EndsAt.AddMinutes(5) - Factory.Time.GetUtcNow());

        await PaymentScenario.ShouldSucceedAsync(
            await AsTutorAsync(_s.Tutor, $"/api/bookings/{booking}/sessions/{session.Id}/no-show")
        );
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );
    }

    [Fact]
    public async Task Release_RunTwiceAndInParallel_PaysEachSessionOnce()
    {
        var bookings = new List<Guid>();
        for (var day = 0; day < 3; day++)
        {
            var student = await _s.StudentAsync();
            var booking = await _s.BookPaidAsync(student, start: _s.Start().AddDays(day));
            await _s.ConfirmAsync(booking);
            bookings.Add(booking);
        }

        var last = (await _s.BookingAsync(bookings[^1])).Sessions.Single();
        Factory.Time.Advance(last.EndsAt.AddMinutes(5) - Factory.Time.GetUtcNow());
        foreach (var booking in bookings)
        {
            var session = (await _s.BookingAsync(booking)).Sessions.Single();
            await PaymentScenario.ShouldSucceedAsync(
                await AsTutorAsync(
                    _s.Tutor,
                    $"/api/bookings/{booking}/sessions/{session.Id}/complete"
                )
            );
        }

        Factory.Time.Advance(TimeSpan.FromHours(24));
        var results = await Task.WhenAll(
            Enumerable.Range(0, 4).Select(_ => SendAsync(new ReleaseDuePayoutsCommand()))
        );
        results.Sum().ShouldBe(3);
        (await _s.ReleaseAsync()).ShouldBe(0);

        (await Factory.JournalCountAsync("Release")).ShouldBe(3);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(_s.Tutor.UserId), 3 * TutorShare),
            (LedgerAccountKey.PlatformRevenue, 3 * Fee)
        );
    }

    [Fact]
    public async Task CancelConfirmed_WithPastUnsettledSession_ThenComplete_StillReleases()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, weeks: 2);
        await _s.ConfirmAsync(booking);
        var first = (await _s.BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).First();
        Factory.Time.Advance(first.EndsAt.AddMinutes(5) - Factory.Time.GetUtcNow());

        await PaymentScenario.ShouldSucceedAsync(
            await AsStudentAsync(student, $"/api/bookings/{booking}/cancel")
        );
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(student), Amount)
        );

        await PaymentScenario.ShouldSucceedAsync(
            await AsTutorAsync(_s.Tutor, $"/api/bookings/{booking}/sessions/{first.Id}/complete")
        );
        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);

        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Cancelled);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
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
            opened.StatusCode.ShouldBe(
                HttpStatusCode.Created,
                await PaymentScenario.TextAsync(opened)
            );
            var dto = await TutorApi.ReadAsync(opened);
            dto.GetProperty("amount").GetDecimal().ShouldBe(Amount);
            dto.GetProperty("status").GetString().ShouldBe("Open");
        }

        // Gia sư thấy buổi đang bị khiếu nại trong BookingDto.
        using (
            var view = await _s.SendAsync(
                HttpMethod.Get,
                $"/api/bookings/{booking}",
                _s.TutorToken()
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
        (await _s.ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), 0m)
        );

        var admin = await _s.AdminAsync();
        var disputeId = await SingleOpenDisputeAsync(admin, student);
        using (var resolved = await ResolveAsync(admin, disputeId, "refund", "Gia sư vi phạm"))
        {
            resolved.StatusCode.ShouldBe(
                HttpStatusCode.OK,
                await PaymentScenario.TextAsync(resolved)
            );
            (await TutorApi.ReadAsync(resolved))
                .GetProperty("status")
                .GetString()
                .ShouldBe("Refunded");
        }

        using (var again = await ResolveAsync(admin, disputeId, "release", "Đổi ý"))
        {
            await PaymentScenario.ShouldBeProblemAsync(
                again,
                HttpStatusCode.Conflict,
                "dispute.already_resolved"
            );
        }

        (await _s.ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), 0m),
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

        var admin = await _s.AdminAsync();
        var disputeId = await SingleOpenDisputeAsync(admin, student);
        using (var resolved = await ResolveAsync(admin, disputeId, "release", "Buổi học hợp lệ"))
        {
            resolved.StatusCode.ShouldBe(
                HttpStatusCode.OK,
                await PaymentScenario.TextAsync(resolved)
            );
        }

        Factory.Time.Advance(TimeSpan.FromHours(30));
        (await _s.ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), 0m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare),
            (LedgerAccountKey.PlatformRevenue, Fee)
        );
        (await _s.BookingAsync(booking))
            .Sessions.Single()
            .PayoutStatus.ShouldBe(PayoutStatus.Released);
    }

    [Fact]
    public async Task Dispute_Errors_Ownership_Validation_StateAndWindow()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, weeks: 2);
        await _s.ConfirmAsync(booking);
        var sessions = (await _s.BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).ToList();
        await CompleteAsync(booking, sessions[0]);
        var url = $"/api/bookings/{booking}/sessions/{sessions[0].Id}/dispute";

        var stranger = await _s.StudentAsync();
        using (var r = await OpenDisputeAsync(stranger, booking, sessions[0], "x"))
        {
            await PaymentScenario.ShouldBeProblemAsync(
                r,
                HttpStatusCode.NotFound,
                "booking.not_found"
            );
        }

        using (
            var r = await _s.SendAsync(HttpMethod.Post, url, _s.TutorToken(), new { reason = "x" })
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
            await PaymentScenario.ShouldBeProblemAsync(
                r,
                HttpStatusCode.Conflict,
                "dispute.window_closed"
            );
        }

        using (var r = await OpenDisputeAsync(student, booking, sessions[0], "Lần 1"))
        {
            r.StatusCode.ShouldBe(HttpStatusCode.Created);
        }

        using (var r = await OpenDisputeAsync(student, booking, sessions[0], "Lần 2"))
        {
            await PaymentScenario.ShouldBeProblemAsync(
                r,
                HttpStatusCode.Conflict,
                "dispute.already_exists"
            );
        }

        using (
            var r = await _s.SendAsync(
                HttpMethod.Get,
                "/api/admin/disputes",
                _s.StudentToken(student)
            )
        )
        {
            r.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        var admin = await _s.AdminAsync();
        var disputeId = await SingleOpenDisputeAsync(admin, student);
        using (var r = await ResolveAsync(admin, disputeId, "pay", "ghi chú"))
        {
            r.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }

        using (var r = await ResolveAsync(admin, Guid.NewGuid(), "refund", "ghi chú"))
        {
            await PaymentScenario.ShouldBeProblemAsync(
                r,
                HttpStatusCode.NotFound,
                "dispute.not_found"
            );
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
            await PaymentScenario.ShouldBeProblemAsync(
                r,
                HttpStatusCode.Conflict,
                "dispute.window_closed"
            );
        }

        (await _s.ReleaseAsync()).ShouldBe(1);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(_s.Tutor.UserId), TutorShare)
        );
    }

    // ---------- Hỗ trợ ----------

    private async Task<(Guid Student, Guid Booking, BookingSession Session)> CompletedSessionAsync()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        await CompleteAsync(booking, session);
        return (student, booking, session);
    }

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

        await PaymentScenario.ShouldSucceedAsync(
            await AsTutorAsync(
                tutor ?? _s.Tutor,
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
        _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/sessions/{session.Id}/dispute",
            _s.StudentToken(student),
            new { reason }
        );

    private Task<HttpResponseMessage> ResolveAsync(
        Guid admin,
        Guid disputeId,
        string action,
        string note
    ) =>
        _s.SendAsync(
            HttpMethod.Post,
            $"/api/admin/disputes/{disputeId}/resolve",
            _s.AdminToken(admin),
            new { action, note }
        );

    /// <summary>Admin xem danh sách khiếu nại mở: đúng một mục, kèm hai bên và số tiền; trả id.</summary>
    private async Task<Guid> SingleOpenDisputeAsync(Guid admin, Guid student)
    {
        var page = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/disputes?status=Open&page=1&pageSize=10",
            _s.AdminToken(admin)
        );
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
    ) => _s.SendAsync(HttpMethod.Post, url, _s.TutorToken(tutor), body ?? new { });

    private Task<HttpResponseMessage> AsStudentAsync(Guid student, string url) =>
        _s.SendAsync(HttpMethod.Post, url, _s.StudentToken(student), new { });

    private async Task<TResponse> SendAsync<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = Factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }
}
