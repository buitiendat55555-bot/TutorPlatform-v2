using System.Net;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Thao tác tiền đan xen đồng thời trên CSDL thật (GD3): mỗi kịch bản chạy nhiều vòng, mỗi vòng bắn hai thao tác cùng
/// lúc rồi kiểm (1) đúng một bên thắng, bên thua nhận lỗi nghiệp vụ (không 5xx), (2) số dư cụ thể khớp với bên thắng,
/// (3) bất biến sổ cái (<see cref="LedgerAssertions.ShouldHaveConsistentLedgerAsync"/>).
/// </summary>
public class ConcurrencyScenarioTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const decimal Amount = PaymentScenario.SessionAmount;
    private const int Rounds = 6;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    // ---------- Huỷ của học viên song song job hết hạn ----------

    [Fact]
    public async Task StudentCancel_And_ExpireJob_SameBooking_RefundedExactlyOnce()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var student = await _s.StudentAsync();
            // Buổi đầu ≥ 66 giờ nữa: qua PendingTtl (48 giờ) lịch đã trả hết hạn nhưng buổi chưa tới giờ.
            var booking = await _s.BookPaidAsync(student, _s.Start(1));
            Factory.Time.Advance(TimeSpan.FromHours(48) + TimeSpan.FromMinutes(1));
            var token = _s.StudentToken(student);

            var (cancelResponse, expired) = await RaceAsync(
                round,
                () =>
                    _s.SendAsync(
                        HttpMethod.Post,
                        $"/api/bookings/{booking}/cancel",
                        token,
                        new { }
                    ),
                () => SendAsync(new ExpirePendingBookingsCommand())
            );
            using var cancel = cancelResponse;
            var status = (await _s.BookingAsync(booking)).Status;
            Note($"vòng {round}: lịch {status}");
            if (cancel.StatusCode == HttpStatusCode.OK)
            {
                expired.ShouldBe(0);
                status.ShouldBe(BookingStatus.Cancelled);
            }
            else
            {
                await ShouldBeConflictAsync(
                    cancel,
                    "booking.concurrency_conflict",
                    "booking.invalid_status"
                );
                expired.ShouldBe(1);
                status.ShouldBe(BookingStatus.Expired);
            }

            (await Factory.JournalCountAsync("Refund", booking)).ShouldBe(1);
            await Factory.ShouldHaveBalancesAsync(
                (LedgerAccountKey.Escrow(student), 0m),
                (LedgerAccountKey.Available(student), Amount)
            );
        }

        await Factory.ShouldHaveBalancesAsync((LedgerAccountKey.GatewayClearing, -Rounds * Amount));
    }

    // ---------- IPN đến cùng lúc học viên huỷ ----------

    [Fact]
    public async Task Ipn_And_StudentCancel_InParallel_MoneyEndsInEscrowOrWallet_NeverLost()
    {
        using var client = Factory.CreateClient();
        for (var round = 0; round < Rounds; round++)
        {
            var student = await _s.StudentAsync();
            var token = _s.StudentToken(student);
            var booking = await _s.BookAsync(student, _s.Start(round));
            var (txnRef, amount) = await Factory.CreatePaymentAsync(client, token, booking);
            amount.ShouldBe(Amount);
            var ipn = TestPayments.IpnParameters(txnRef, amount);

            using var other = Factory.CreateClient();
            var (code, cancelResponse) = await RaceAsync(
                round,
                () => Factory.SendIpnAsync(other, ipn),
                () =>
                    _s.SendAsync(HttpMethod.Post, $"/api/bookings/{booking}/cancel", token, new { })
            );
            using var cancel = cancelResponse;
            // 99 = IPN thua xung đột, rollback; VNPay gọi lại → lần sau phải xử lý được.
            code.ShouldBeOneOf("00", "99");
            if (code == "99")
            {
                (await PaymentStatusAsync(txnRef)).ShouldBe(PaymentStatus.Pending);
                (await Factory.SendIpnAsync(client, ipn)).ShouldBe("00");
            }

            (await Factory.SendIpnAsync(client, ipn)).ShouldBe("02");
            (await PaymentStatusAsync(txnRef)).ShouldBe(PaymentStatus.Succeeded);
            var status = (await _s.BookingAsync(booking)).Status;
            Note($"vòng {round}: lịch {status}");
            if (cancel.StatusCode == HttpStatusCode.OK)
            {
                status.ShouldBe(BookingStatus.Cancelled);
                await Factory.ShouldHaveBalancesAsync(
                    (LedgerAccountKey.Escrow(student), 0m),
                    (LedgerAccountKey.Available(student), Amount)
                );
            }
            else
            {
                await ShouldBeConflictAsync(cancel, "booking.concurrency_conflict");
                status.ShouldBe(BookingStatus.Pending);
                await Factory.ShouldHaveBalancesAsync(
                    (LedgerAccountKey.Escrow(student), Amount),
                    (LedgerAccountKey.Available(student), 0m)
                );
            }

            // Tiền vào đúng một lần: Deposit (rồi có thể Refund) hoặc DepositToWallet.
            (
                await Factory.JournalCountAsync("Deposit", booking)
                + await Factory.JournalCountAsync("DepositToWallet", booking)
            ).ShouldBe(1);
        }

        await Factory.ShouldHaveBalancesAsync((LedgerAccountKey.GatewayClearing, -Rounds * Amount));
    }

    // ---------- Trả bằng ví song song ----------

    [Fact]
    public async Task PayWithWallet_TwoBookingsInParallel_BalanceForOne_ExactlyOnePaid()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var student = await _s.StudentAsync();
            await Factory.CreditWalletAsync(student, Amount);
            var bookings = new[]
            {
                await _s.BookAsync(student, _s.Start(2 * round)),
                await _s.BookAsync(student, _s.Start(2 * round + 1)),
            };

            var (a, b) = await RaceAsync(
                round,
                () => PayWithWalletAsync(student, bookings[0]),
                () => PayWithWalletAsync(student, bookings[1])
            );
            HttpResponseMessage[] responses = [a, b];
            try
            {
                responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
                var loser = responses.Single(r => r.StatusCode != HttpStatusCode.OK);
                loser.StatusCode.ShouldBe(
                    HttpStatusCode.BadRequest,
                    await PaymentScenario.TextAsync(loser)
                );
                (await AuthApi.ReadProblemCodeAsync(loser)).ShouldBe("wallet.insufficient_funds");
            }
            finally
            {
                Dispose(responses);
            }

            var statuses = new List<BookingStatus>();
            foreach (var booking in bookings)
            {
                statuses.Add((await _s.BookingAsync(booking)).Status);
            }

            statuses.ShouldBe(
                [BookingStatus.Pending, BookingStatus.AwaitingPayment],
                ignoreOrder: true
            );
            (await Factory.JournalCountAsync("WalletPayment")).ShouldBe(round + 1);
            await Factory.ShouldHaveBalancesAsync(
                (LedgerAccountKey.Available(student), 0m),
                (LedgerAccountKey.Escrow(student), Amount)
            );
        }
    }

    [Fact]
    public async Task PayWithWallet_SameBookingTwiceInParallel_ChargedOnce()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var student = await _s.StudentAsync();
            await Factory.CreditWalletAsync(student, 2 * Amount);
            var booking = await _s.BookAsync(student, _s.Start(round));

            var (a, b) = await RaceAsync(
                round,
                () => PayWithWalletAsync(student, booking),
                () => PayWithWalletAsync(student, booking)
            );
            HttpResponseMessage[] responses = [a, b];
            try
            {
                responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
                var loser = responses.Single(r => r.StatusCode != HttpStatusCode.OK);
                await ShouldBeConflictAsync(
                    loser,
                    "payment.concurrency_conflict",
                    "payment.booking_not_payable"
                );
            }
            finally
            {
                Dispose(responses);
            }

            (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Pending);
            (await Factory.JournalCountAsync("WalletPayment", booking)).ShouldBe(1);
            await Factory.ShouldHaveBalancesAsync(
                (LedgerAccountKey.Available(student), Amount),
                (LedgerAccountKey.Escrow(student), Amount)
            );
        }
    }

    // ---------- Rút tiền song song trả bằng ví ----------

    [Fact]
    public async Task Withdrawal_And_PayWithWallet_InParallel_BalanceForOne_ExactlyOneSucceeds()
    {
        var withdrawWins = 0;
        for (var round = 0; round < Rounds; round++)
        {
            var student = await _s.StudentAsync();
            await Factory.CreditWalletAsync(student, Amount);
            var booking = await _s.BookAsync(student, _s.Start(round));

            var (withdrawResponse, payResponse) = await RaceAsync(
                round,
                () =>
                    _s.SendAsync(
                        HttpMethod.Post,
                        "/api/withdrawals",
                        _s.StudentToken(student),
                        WithdrawalBody(Amount)
                    ),
                () => PayWithWalletAsync(student, booking)
            );
            using var withdraw = withdrawResponse;
            using var pay = payResponse;

            if (withdraw.StatusCode == HttpStatusCode.Created)
            {
                withdrawWins++;
                Note($"vòng {round}: rút tiền thắng");
                pay.StatusCode.ShouldBe(
                    HttpStatusCode.BadRequest,
                    await PaymentScenario.TextAsync(pay)
                );
                (await AuthApi.ReadProblemCodeAsync(pay)).ShouldBe("wallet.insufficient_funds");
                (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.AwaitingPayment);
                await Factory.ShouldHaveBalancesAsync(
                    (LedgerAccountKey.Available(student), 0m),
                    (LedgerAccountKey.WithdrawalHold(student), Amount),
                    (LedgerAccountKey.Escrow(student), 0m)
                );
            }
            else
            {
                pay.StatusCode.ShouldBe(HttpStatusCode.OK, await PaymentScenario.TextAsync(pay));
                withdraw.StatusCode.ShouldBe(
                    HttpStatusCode.BadRequest,
                    await PaymentScenario.TextAsync(withdraw)
                );
                (await AuthApi.ReadProblemCodeAsync(withdraw)).ShouldBe(
                    "wallet.insufficient_funds"
                );
                (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Pending);
                (
                    await CountAsync(db => db.Withdrawals.CountAsync(w => w.UserId == student, Ct))
                ).ShouldBe(0);
                await Factory.ShouldHaveBalancesAsync(
                    (LedgerAccountKey.Available(student), 0m),
                    (LedgerAccountKey.WithdrawalHold(student), 0m),
                    (LedgerAccountKey.Escrow(student), Amount)
                );
            }
        }

        (await CountAsync(db => db.Withdrawals.CountAsync(Ct))).ShouldBe(withdrawWins);
    }

    // ---------- Giải ngân cùng lúc mở khiếu nại ----------

    /// <summary>
    /// Lịch 2 buổi: buổi 1 đã qua cửa sổ khiếu nại (job giải ngân), buổi 2 vừa hoàn thành (học viên khiếu nại) — hai
    /// thao tác cùng sửa một booking (<c>xmin</c>). Bên thua thử lại phải thành công; cuối cùng gia sư nhận đúng tiền buổi
    /// 1, tiền buổi 2 vẫn giữ trong escrow chờ admin.
    /// </summary>
    [Fact]
    public async Task Release_And_OpenDispute_SameBooking_InParallel_BothEventuallyApplied_NoDoublePay()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var student = await _s.StudentAsync();
            var booking = await _s.BookPaidAsync(student, _s.Start(), weeks: 2);
            await _s.ConfirmAsync(booking);
            var sessions = (await _s.BookingAsync(booking))
                .Sessions.OrderBy(s => s.StartsAt)
                .ToList();
            await CompleteAsync(booking, sessions[0]);
            await CompleteAsync(booking, sessions[1]);

            var (disputeResponse, released) = await RaceAsync(
                round,
                () => OpenDisputeAsync(student, booking, sessions[1].Id),
                () => SendAsync(new ReleaseDuePayoutsCommand())
            );
            using var dispute = disputeResponse;
            Note($"vòng {round}: khiếu nại {(int)dispute.StatusCode}, giải ngân {released}");

            released.ShouldBeInRange(0, 1);
            if (dispute.StatusCode != HttpStatusCode.Created)
            {
                await ShouldBeConflictAsync(dispute, "booking.concurrency_conflict");
                released.ShouldBe(1);
                using var retry = await OpenDisputeAsync(student, booking, sessions[1].Id);
                retry.StatusCode.ShouldBe(
                    HttpStatusCode.Created,
                    await PaymentScenario.TextAsync(retry)
                );
            }

            if (released == 0)
            {
                (await _s.ReleaseAsync()).ShouldBe(1);
            }

            (await _s.ReleaseAsync()).ShouldBe(0);
            var after = (await _s.BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).ToList();
            after[0].PayoutStatus.ShouldBe(PayoutStatus.Released);
            after[1].PayoutStatus.ShouldBe(PayoutStatus.Disputed);
            (await Factory.JournalCountAsync("Release", booking)).ShouldBe(1);
            await Factory.ShouldHaveBalancesAsync(
                (LedgerAccountKey.Escrow(student), Amount),
                (LedgerAccountKey.Available(student), 0m)
            );
        }

        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(_s.Tutor.UserId), Rounds * PaymentScenario.TutorShare),
            (LedgerAccountKey.PlatformRevenue, Rounds * PaymentScenario.Fee)
        );
    }

    // ---------- Admin chốt khiếu nại song song ----------

    [Theory]
    [InlineData("refund", "refund")]
    [InlineData("release", "refund")]
    [InlineData("release", "release")]
    public async Task AdminResolve_TwiceInParallel_MoneyMovesOnce(string first, string second)
    {
        var admin = await _s.AdminAsync();
        decimal tutorExpected = 0m;
        decimal feeExpected = 0m;
        for (var round = 0; round < Rounds; round++)
        {
            var student = await _s.StudentAsync();
            var booking = await _s.BookPaidAsync(student, _s.Start());
            await _s.ConfirmAsync(booking);
            var session = (await _s.BookingAsync(booking)).Sessions.Single();
            await CompleteAsync(booking, session);
            using (var opened = await OpenDisputeAsync(student, booking, session.Id))
            {
                opened.StatusCode.ShouldBe(HttpStatusCode.Created);
            }

            var disputeId = await ScalarAsync(db =>
                db.SessionDisputes.Where(d => d.SessionId == session.Id)
                    .Select(d => d.Id)
                    .SingleAsync(Ct)
            );
            var (a, b) = await RaceAsync(
                round,
                () => ResolveAsync(admin, disputeId, first),
                () => ResolveAsync(admin, disputeId, second)
            );
            HttpResponseMessage[] responses = [a, b];
            string winner;
            try
            {
                responses.Count(r => r.StatusCode == HttpStatusCode.OK).ShouldBe(1);
                var loser = responses.Single(r => r.StatusCode != HttpStatusCode.OK);
                await ShouldBeConflictAsync(
                    loser,
                    "dispute.already_resolved",
                    "booking.concurrency_conflict"
                );
                winner = responses[0].StatusCode == HttpStatusCode.OK ? first : second;
            }
            finally
            {
                Dispose(responses);
            }

            var payout = (await _s.BookingAsync(booking)).Sessions.Single().PayoutStatus;
            Note($"vòng {round}: {winner} thắng");
            (
                await Factory.JournalCountAsync("Release", booking)
                + await Factory.JournalCountAsync("Refund", booking)
            ).ShouldBe(1);
            if (winner == "release")
            {
                payout.ShouldBe(PayoutStatus.Released);
                tutorExpected += PaymentScenario.TutorShare;
                feeExpected += PaymentScenario.Fee;
                await Factory.ShouldHaveBalancesAsync(
                    (LedgerAccountKey.Escrow(student), 0m),
                    (LedgerAccountKey.Available(student), 0m)
                );
            }
            else
            {
                payout.ShouldBe(PayoutStatus.Refunded);
                await Factory.ShouldHaveBalancesAsync(
                    (LedgerAccountKey.Escrow(student), 0m),
                    (LedgerAccountKey.Available(student), Amount)
                );
            }

            await Factory.ShouldHaveBalancesAsync(
                (LedgerAccountKey.Available(_s.Tutor.UserId), tutorExpected),
                (LedgerAccountKey.PlatformRevenue, feeExpected)
            );
            Factory.Time.Advance(TimeSpan.FromHours(30));
            (await _s.ReleaseAsync()).ShouldBe(0);
        }
    }

    // ---------- Hỗ trợ ----------

    /// <summary>
    /// Chạy hai thao tác thật sự song song trên thread pool (TestServer chạy đồng bộ tới lần await I/O đầu tiên nên gọi
    /// thẳng sẽ ưu ái bên khởi động trước); vòng lẻ khởi động <paramref name="second"/> trước để cả hai thứ tự đều xảy ra.
    /// </summary>
    private static async Task<(TFirst, TSecond)> RaceAsync<TFirst, TSecond>(
        int round,
        Func<Task<TFirst>> first,
        Func<Task<TSecond>> second
    )
    {
        using var start = new ManualResetEventSlim();
        Task<TFirst> a;
        Task<TSecond> b;
        if (round % 2 == 0)
        {
            a = Task.Run(
                () =>
                {
                    start.Wait(Ct);
                    return first();
                },
                Ct
            );
            b = Task.Run(
                () =>
                {
                    start.Wait(Ct);
                    return second();
                },
                Ct
            );
        }
        else
        {
            b = Task.Run(
                () =>
                {
                    start.Wait(Ct);
                    return second();
                },
                Ct
            );
            a = Task.Run(
                () =>
                {
                    start.Wait(Ct);
                    return first();
                },
                Ct
            );
        }

        start.Set();
        await Task.WhenAll(a, b);
        return (await a, await b);
    }

    /// <summary>Ghi bên thắng của mỗi vòng ra output của test (xem hai nhánh đều được chạy).</summary>
    private static void Note(string message) =>
        TestContext.Current.TestOutputHelper?.WriteLine(message);

    private Task<HttpResponseMessage> PayWithWalletAsync(Guid student, Guid booking) =>
        _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/pay-with-wallet",
            _s.StudentToken(student),
            new { }
        );

    private Task<HttpResponseMessage> OpenDisputeAsync(Guid student, Guid booking, Guid session) =>
        _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/sessions/{session}/dispute",
            _s.StudentToken(student),
            new { reason = "Gia sư vào muộn" }
        );

    private Task<HttpResponseMessage> ResolveAsync(Guid admin, Guid dispute, string action) =>
        _s.SendAsync(
            HttpMethod.Post,
            $"/api/admin/disputes/{dispute}/resolve",
            _s.AdminToken(admin),
            new { action, note = "Chốt khiếu nại" }
        );

    private async Task CompleteAsync(Guid booking, BookingSession session)
    {
        var after = session.EndsAt.AddMinutes(5);
        if (Factory.Time.GetUtcNow() < after)
        {
            Factory.Time.Advance(after - Factory.Time.GetUtcNow());
        }

        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/sessions/{session.Id}/complete",
                _s.TutorToken(),
                new { }
            )
        );
    }

    private static object WithdrawalBody(decimal amount) =>
        new
        {
            amount,
            bankName = "Vietcombank",
            bankAccount = "0123456789",
            accountHolder = "NGUYEN VAN A",
        };

    private static async Task ShouldBeConflictAsync(
        HttpResponseMessage response,
        params string[] codes
    )
    {
        response.StatusCode.ShouldBe(
            HttpStatusCode.Conflict,
            await PaymentScenario.TextAsync(response)
        );
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBeOneOf(codes);
    }

    private static void Dispose(IEnumerable<HttpResponseMessage> responses)
    {
        foreach (var response in responses)
        {
            response.Dispose();
        }
    }

    private async Task<PaymentStatus> PaymentStatusAsync(string txnRef) =>
        await ScalarAsync(db =>
            db.Payments.Where(p => p.TxnRef == txnRef).Select(p => p.Status).SingleAsync(Ct)
        );

    private Task<int> CountAsync(Func<AppDbContext, Task<int>> query) => ScalarAsync(query);

    private async Task<T> ScalarAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        await using var scope = Factory.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    private async Task<TResponse> SendAsync<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = Factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }
}
