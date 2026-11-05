using System.Net;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Withdrawals;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Kiểm thử kiểu thuộc tính (property-style) cho tiền GD3: với seed cố định, sinh ngẫu nhiên một chuỗi thao tác thật qua
/// API + job (đặt lịch đơn/định kỳ, trả qua IPN thành công/thất bại, trả bằng ví, xác nhận, từ chối, huỷ hai phía, tiến
/// đồng hồ + job hết hạn/giải ngân, hoàn thành/vắng mặt, khiếu nại + admin chốt, rút tiền + duyệt/từ chối/huỷ). Mỗi
/// thao tác không bao giờ được 5xx; định kỳ kiểm bất biến sổ cái; cuối cùng kiểm endpoint integrity và mô hình tiền độc
/// lập dựng lại từ trạng thái nghiệp vụ (payment, buổi học, rút tiền) — số dư từng tài khoản phải khớp.
/// </summary>
public class RandomizedLedgerScenarioTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const int Operations = 150;
    private const decimal MinWithdrawal = 50_000m;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);
    private readonly Dictionary<Guid, decimal> _credited = [];
    private readonly List<Guid> _students = [];
    private readonly List<TutorProfile> _tutors = [];
    private readonly Dictionary<string, int> _stats = [];
    private Guid _admin;
    private Guid? _focus;
    private Random _rng = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Theory]
    [InlineData(20261105)]
    [InlineData(42)]
    [InlineData(7)]
    public async Task RandomOperations_FixedSeed_LedgerMatchesBusinessState(int seed)
    {
        _rng = new Random(seed);
        _admin = await _s.AdminAsync();
        _tutors.Add(_s.Tutor);
        _tutors.Add(await _s.TutorAsync(170_000m)); // buổi 90 phút = 255.000đ, phí 25.500đ
        for (var i = 0; i < 4; i++)
        {
            var student = await _s.StudentAsync($"Học viên {i}");
            _students.Add(student);
            var credit = _rng.Next(0, 13) * 50_000m;
            _credited[student] = credit;
            if (credit > 0)
            {
                await Factory.CreditWalletAsync(student, credit);
            }
        }

        for (var op = 0; op < Operations; op++)
        {
            await StepAsync();
            if (op % 10 == 9)
            {
                await Factory.ShouldHaveConsistentLedgerAsync();
            }
        }

        // Khép lại: qua hết mọi buổi (định kỳ tối đa 3 tuần), gia sư chốt mọi buổi còn chờ, rồi qua cửa sổ khiếu nại
        // để job hết hạn lịch chờ và giải ngân các buổi đã chốt.
        Factory.Time.Advance(TimeSpan.FromDays(30));
        while (await PickBookingAsync(HasDueScheduledSession) is not null)
        {
            await SettleSessionAsync();
        }

        Factory.Time.Advance(TimeSpan.FromDays(2));
        await RunJobsAsync();

        TestContext.Current.TestOutputHelper?.WriteLine(
            string.Join(", ", _stats.OrderBy(p => p.Key).Select(p => $"{p.Key}={p.Value}"))
        );
        _stats.GetValueOrDefault("pay-ipn").ShouldBeGreaterThan(0);
        _stats.GetValueOrDefault("release").ShouldBeGreaterThan(0);

        await Factory.ShouldHaveConsistentLedgerAsync();
        await ShouldMatchBusinessModelAsync();
        var integrity = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/admin/finance/integrity",
            _s.AdminToken(_admin)
        );
        integrity.GetProperty("ok").GetBoolean().ShouldBeTrue(integrity.ToString());
        integrity
            .GetProperty("checks")
            .EnumerateArray()
            .ShouldAllBe(c => c.GetProperty("ok").GetBoolean());
    }

    // ---------- Một bước ngẫu nhiên ----------

    private async Task StepAsync()
    {
        switch (_rng.Next(0, 15))
        {
            case 0:
            case 1:
                await BookAsync();
                break;
            case 2:
                await PayViaIpnAsync();
                break;
            case 3:
                await PayWithWalletAsync();
                break;
            case 4:
                await TutorDecidesAsync();
                break;
            case 5:
                await CancelAsync();
                break;
            case 6:
            case 13:
                Factory.Time.Advance(TimeSpan.FromHours(_rng.Next(1, 37)));
                await RunJobsAsync();
                break;
            case 7:
            case 8:
            case 14:
                await SettleSessionAsync();
                break;
            case 9:
                await DisputeAsync();
                break;
            case 10:
                await ResolveDisputeAsync();
                break;
            case 11:
                await RequestWithdrawalAsync();
                break;
            default:
                await ProcessWithdrawalAsync();
                break;
        }
    }

    private async Task BookAsync()
    {
        var student = Pick(_students);
        var tutor = Pick(_tutors);
        var start = _s.Start(_rng.Next(0, 6)).AddHours(-2 * _rng.Next(0, 6));
        using var response = await _s.SendAsync(
            HttpMethod.Post,
            "/api/bookings",
            _s.StudentToken(student),
            new
            {
                tutorId = tutor.Id,
                subjectId = await SubjectIdAsync(),
                gradeLevelId = await GradeIdAsync(),
                mode = "Online",
                startsAt = start,
                durationMinutes = 90,
                weeks = _rng.Next(1, 4),
            }
        );
        if (!await CountAsync("book", response, HttpStatusCode.Created))
        {
            return;
        }

        // Phần lớn lịch đi tiếp ngay: trả (IPN hoặc ví) rồi gia sư quyết định — để có đủ buổi tới hạn giải ngân.
        _focus = (await Tutors.TutorApi.ReadAsync(response)).GetProperty("id").GetGuid();
        try
        {
            if (_rng.Next(0, 4) > 0)
            {
                await (_rng.Next(0, 2) == 0 ? PayViaIpnAsync() : PayWithWalletAsync());
                if (_rng.Next(0, 20) < 17)
                {
                    await TutorDecidesAsync();
                }
            }
        }
        finally
        {
            _focus = null;
        }
    }

    private async Task PayViaIpnAsync()
    {
        var booking = await PickBookingAsync(b => b.Status == BookingStatus.AwaitingPayment);
        if (booking is null)
        {
            return;
        }

        using var create = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking.Id}/payments",
            _s.StudentToken(booking.StudentId),
            new { }
        );
        if (!await CountAsync("create-payment", create, HttpStatusCode.OK))
        {
            return;
        }

        var json = await Tutors.TutorApi.ReadAsync(create);
        var txnRef = json.GetProperty("txnRef").GetString()!;
        var success = _rng.Next(0, 5) > 0;
        using var client = Factory.CreateClient();
        var code = await Factory.SendIpnAsync(
            client,
            success
                ? TestPayments.IpnParameters(txnRef, booking.TotalAmount)
                : TestPayments.IpnParameters(
                    txnRef,
                    booking.TotalAmount,
                    responseCode: "24",
                    transactionStatus: "02"
                )
        );
        code.ShouldBe("00");
        Bump(success ? "pay-ipn" : "pay-ipn-failed");
    }

    private async Task PayWithWalletAsync()
    {
        var booking = await PickBookingAsync(b => b.Status == BookingStatus.AwaitingPayment);
        if (booking is null)
        {
            return;
        }

        using var response = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking.Id}/pay-with-wallet",
            _s.StudentToken(booking.StudentId),
            new { }
        );
        await CountAsync("pay-wallet", response, HttpStatusCode.OK);
    }

    private async Task TutorDecidesAsync()
    {
        var booking = await PickBookingAsync(b => b.Status == BookingStatus.Pending);
        if (booking is null)
        {
            return;
        }

        var action = _rng.Next(0, 6) == 0 ? "reject" : "confirm";
        using var response = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking.Id}/{action}",
            _s.TutorToken(TutorOf(booking)),
            new { }
        );
        await CountAsync(action, response, HttpStatusCode.OK);
    }

    private async Task CancelAsync()
    {
        // Huỷ hiếm hơn các bước khác để còn lịch đi tới hoàn thành.
        if (_rng.Next(0, 2) == 0)
        {
            return;
        }

        var booking = await PickBookingAsync(b =>
            b.Status
                is BookingStatus.AwaitingPayment
                    or BookingStatus.Pending
                    or BookingStatus.Confirmed
        );
        if (booking is null)
        {
            return;
        }

        var byTutor = _rng.Next(0, 3) == 0;
        using var response = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking.Id}/cancel",
            byTutor ? _s.TutorToken(TutorOf(booking)) : _s.StudentToken(booking.StudentId),
            new { reason = "Bận việc đột xuất" }
        );
        await CountAsync(byTutor ? "cancel-tutor" : "cancel-student", response, HttpStatusCode.OK);
    }

    private async Task SettleSessionAsync()
    {
        var now = Factory.Time.GetUtcNow();
        var booking = await PickBookingAsync(HasDueScheduledSession);
        if (booking is null)
        {
            return;
        }

        var session = booking
            .Sessions.Where(s => s.Status == SessionStatus.Scheduled && s.EndsAt <= now)
            .OrderBy(s => s.StartsAt)
            .First();
        var action = _rng.Next(0, 5) == 0 ? "no-show" : "complete";
        using var response = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking.Id}/sessions/{session.Id}/{action}",
            _s.TutorToken(TutorOf(booking)),
            new { }
        );
        await CountAsync(action, response, HttpStatusCode.OK);
    }

    /// <summary>Lịch còn buổi đã qua giờ kết thúc mà gia sư chưa chốt (hoàn thành/vắng mặt).</summary>
    private bool HasDueScheduledSession(Booking b) =>
        b.Status is BookingStatus.Confirmed or BookingStatus.Cancelled
        && b.Sessions.Any(s =>
            s.Status == SessionStatus.Scheduled && s.EndsAt <= Factory.Time.GetUtcNow()
        );

    private async Task DisputeAsync()
    {
        var now = Factory.Time.GetUtcNow();
        var booking = await PickBookingAsync(b =>
            b.Sessions.Any(s =>
                s.PayoutStatus == PayoutStatus.ReleasePending && s.ReleaseAfter > now
            )
        );
        if (booking is null)
        {
            return;
        }

        var session = Pick(
            booking
                .Sessions.Where(s =>
                    s.PayoutStatus == PayoutStatus.ReleasePending && s.ReleaseAfter > now
                )
                .ToList()
        );
        using var response = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking.Id}/sessions/{session.Id}/dispute",
            _s.StudentToken(booking.StudentId),
            new { reason = "Buổi học không đạt" }
        );
        await CountAsync("dispute", response, HttpStatusCode.Created);
    }

    private async Task ResolveDisputeAsync()
    {
        var open = await QueryAsync(db =>
            db.SessionDisputes.Where(d => d.Status == DisputeStatus.Open)
                .OrderBy(d => d.Id)
                .Select(d => d.Id)
                .ToListAsync(Ct)
        );
        if (open.Count == 0)
        {
            return;
        }

        var action = _rng.Next(0, 2) == 0 ? "release" : "refund";
        using var response = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/admin/disputes/{Pick(open)}/resolve",
            _s.AdminToken(_admin),
            new { action, note = "Admin chốt" }
        );
        await CountAsync("resolve-" + action, response, HttpStatusCode.OK);
    }

    private async Task RequestWithdrawalAsync()
    {
        var tutorUsers = _tutors.Select(t => t.UserId).ToList();
        var user = _rng.Next(0, 2) == 0 ? Pick(_students) : Pick(tutorUsers);
        var available = await Factory.BalanceAsync(LedgerAccountKey.Available(user));
        // Đôi khi xin nhiều hơn số dư để đi nhánh lỗi.
        var amount =
            available >= MinWithdrawal && _rng.Next(0, 4) > 0
                ? MinWithdrawal
                    + _rng.Next(0, (int)((available - MinWithdrawal) / 10_000m) + 1) * 10_000m
                : available + 10_000m;
        var token = tutorUsers.Contains(user)
            ? _s.TutorToken(_tutors.Single(t => t.UserId == user))
            : _s.StudentToken(user);
        using var response = await _s.SendAsync(
            HttpMethod.Post,
            "/api/withdrawals",
            token,
            new
            {
                amount = Math.Max(amount, MinWithdrawal),
                bankName = "Vietcombank",
                bankAccount = "0123456789",
                accountHolder = "NGUYEN VAN A",
            }
        );
        await CountAsync("withdraw", response, HttpStatusCode.Created);
    }

    private async Task ProcessWithdrawalAsync()
    {
        var requested = await QueryAsync(db =>
            db.Withdrawals.Where(w => w.Status == WithdrawalStatus.Requested)
                .OrderBy(w => w.Id)
                .Select(w => new { w.Id, w.UserId })
                .ToListAsync(Ct)
        );
        if (requested.Count == 0)
        {
            return;
        }

        var withdrawal = Pick(requested);
        var (name, url, token, body) = _rng.Next(0, 3) switch
        {
            0 => (
                "withdraw-approve",
                $"/api/admin/withdrawals/{withdrawal.Id}/approve",
                _s.AdminToken(_admin),
                (object)new { reference = "FT0001" }
            ),
            1 => (
                "withdraw-reject",
                $"/api/admin/withdrawals/{withdrawal.Id}/reject",
                _s.AdminToken(_admin),
                new { reason = "Sai thông tin" }
            ),
            _ => (
                "withdraw-cancel",
                $"/api/withdrawals/{withdrawal.Id}/cancel",
                _tutors.Find(t => t.UserId == withdrawal.UserId) is { } tutor
                    ? _s.TutorToken(tutor)
                    : _s.StudentToken(withdrawal.UserId),
                new { }
            ),
        };
        using var response = await _s.SendAsync(HttpMethod.Post, url, token, body);
        await CountAsync(name, response, HttpStatusCode.OK);
    }

    private async Task RunJobsAsync()
    {
        await using var scope = Factory.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        Bump("expire", await sender.Send(new ExpirePendingBookingsCommand(), Ct));
        Bump("release", await sender.Send(new ReleaseDuePayoutsCommand(), Ct));
    }

    // ---------- Mô hình tiền độc lập ----------

    /// <summary>
    /// Dựng lại số dư kỳ vọng từ trạng thái nghiệp vụ, không đọc sổ cái: tiền vào = nạp nền + payment Succeeded; buổi
    /// Released chuyển (tiền − phí) cho gia sư, phí cho nền tảng; Escrow = tiền các buổi Held/ReleasePending/Disputed;
    /// WithdrawalHold = yêu cầu Requested; PayoutClearing = yêu cầu Paid.
    /// </summary>
    private async Task ShouldMatchBusinessModelAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var fees = scope.ServiceProvider.GetRequiredService<PayoutSettings>();
        var tutorUser = await db.TutorProfiles.ToDictionaryAsync(t => t.Id, t => t.UserId, Ct);
        var sessions = await db
            .BookingSessions.Join(
                db.Bookings,
                s => s.BookingId,
                b => b.Id,
                (s, b) =>
                    new
                    {
                        b.StudentId,
                        b.TutorProfileId,
                        s.Amount,
                        s.PayoutStatus,
                    }
            )
            .ToListAsync(Ct);
        var payments = await db
            .Payments.Where(p => p.Status == PaymentStatus.Succeeded)
            .Select(p => new { p.UserId, p.Amount })
            .ToListAsync(Ct);
        var withdrawals = await db
            .Withdrawals.Select(w => new
            {
                w.UserId,
                w.Amount,
                w.Status,
            })
            .ToListAsync(Ct);

        var released = sessions.Where(s => s.PayoutStatus == PayoutStatus.Released).ToList();
        var totalFees = released.Sum(s => fees.PlatformFee(s.Amount));
        var totalIn = _credited.Values.Sum() + payments.Sum(p => p.Amount);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.GatewayClearing, -totalIn),
            (LedgerAccountKey.PlatformRevenue, totalFees),
            (
                LedgerAccountKey.PayoutClearing,
                withdrawals.Where(w => w.Status == WithdrawalStatus.Paid).Sum(w => w.Amount)
            )
        );

        var users = _students.Concat(_tutors.Select(t => t.UserId)).ToList();
        foreach (var user in users)
        {
            var escrow = sessions
                .Where(s =>
                    s.StudentId == user
                    && s.PayoutStatus
                        is PayoutStatus.Held
                            or PayoutStatus.ReleasePending
                            or PayoutStatus.Disputed
                )
                .Sum(s => s.Amount);
            var hold = withdrawals
                .Where(w => w.UserId == user && w.Status == WithdrawalStatus.Requested)
                .Sum(w => w.Amount);
            var paidOut = withdrawals
                .Where(w => w.UserId == user && w.Status == WithdrawalStatus.Paid)
                .Sum(w => w.Amount);
            var moneyIn =
                _credited.GetValueOrDefault(user)
                + payments.Where(p => p.UserId == user).Sum(p => p.Amount)
                + released
                    .Where(s => tutorUser[s.TutorProfileId] == user)
                    .Sum(s => s.Amount - fees.PlatformFee(s.Amount));
            var spent = released.Where(s => s.StudentId == user).Sum(s => s.Amount);
            var available = moneyIn - spent - escrow - hold - paidOut;

            await Factory.ShouldHaveBalancesAsync(
                (LedgerAccountKey.Escrow(user), escrow),
                (LedgerAccountKey.WithdrawalHold(user), hold),
                (LedgerAccountKey.Available(user), available)
            );
        }
    }

    // ---------- Hỗ trợ ----------

    private async Task<bool> CountAsync(
        string name,
        HttpResponseMessage response,
        HttpStatusCode success
    )
    {
        var body = await PaymentScenario.TextAsync(response);
        ((int)response.StatusCode).ShouldBeLessThan(500, $"{name}: {body}");
        if (response.StatusCode == success)
        {
            Bump(name);
            return true;
        }

        ((int)response.StatusCode).ShouldBeInRange(400, 499, $"{name}: {body}");
        Bump(name + "-rejected");
        return false;
    }

    private void Bump(string name, int by = 1) =>
        _stats[name] = _stats.GetValueOrDefault(name) + by;

    private T Pick<T>(IReadOnlyList<T> items) => items[_rng.Next(items.Count)];

    private TutorProfile TutorOf(Booking booking) =>
        _tutors.Single(t => t.Id == booking.TutorProfileId);

    private async Task<Booking?> PickBookingAsync(Func<Booking, bool> filter)
    {
        var candidates = (
            await QueryAsync(db =>
                db.Bookings.AsNoTracking()
                    .Include(b => b.Sessions)
                    .OrderBy(b => b.Id)
                    .ToListAsync(Ct)
            )
        )
            .Where(b => (_focus is null || b.Id == _focus) && filter(b))
            .ToList();
        return candidates.Count == 0 ? null : Pick(candidates);
    }

    private Task<Guid> SubjectIdAsync() =>
        QueryAsync(db => db.Subjects.Select(s => s.Id).SingleAsync(Ct));

    private Task<Guid> GradeIdAsync() =>
        QueryAsync(db => db.GradeLevels.Select(g => g.Id).SingleAsync(Ct));

    private async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Factory.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}
