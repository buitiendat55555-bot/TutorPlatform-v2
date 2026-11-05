using System.Net;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.AutoComplete;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Payments;

/// <summary>
/// Tiền escrow không kẹt khi gia sư không chốt buổi đã qua: sau <c>Payments:AutoCompleteAfterHours</c> (48) giờ kể từ giờ
/// kết thúc, job tự hoàn thành buổi ⇒ cửa sổ khiếu nại 24h như thường ⇒ giải ngân. Kiểm số dư và bất biến sổ cái sau
/// mỗi bước, cho cả lịch đã xác nhận và lịch đã huỷ còn buổi quá giờ chưa chốt.
/// </summary>
public class AutoCompleteScenarioTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const decimal Amount = PaymentScenario.SessionAmount;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly TimeSpan AutoCompleteAfter = TimeSpan.FromHours(
        BookingPolicy.DefaultAutoCompleteAfterHours
    );

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task ConfirmedBooking_TutorNeverSettles_AutoCompleted_ThenReleasedAfterDisputeWindow()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();

        // 1 giây trước hạn: chưa làm gì.
        AdvanceTo(session.EndsAt + AutoCompleteAfter - TimeSpan.FromSeconds(1));
        (await AutoCompleteAsync()).ShouldBe(0);
        (await _s.BookingAsync(booking)).Sessions.Single().Status.ShouldBe(SessionStatus.Scheduled);

        AdvanceTo(session.EndsAt + AutoCompleteAfter);
        (await AutoCompleteAsync()).ShouldBe(1);
        (await AutoCompleteAsync()).ShouldBe(0);

        var after = await _s.BookingAsync(booking);
        after.Status.ShouldBe(BookingStatus.Completed);
        var completed = after.Sessions.Single();
        completed.Status.ShouldBe(SessionStatus.Completed);
        completed.CompletedAutomatically.ShouldBeTrue();
        completed.PayoutStatus.ShouldBe(PayoutStatus.ReleasePending);
        // Chưa giải ngân: tiền vẫn ở Escrow trong cửa sổ khiếu nại.
        (await _s.ReleaseAsync()).ShouldBe(0);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), 0m)
        );

        // DTO báo buổi được hệ thống tự hoàn thành.
        var dto = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/bookings/{booking}",
            _s.StudentToken(student)
        );
        dto.GetProperty("sessions")[0]
            .GetProperty("completedAutomatically")
            .GetBoolean()
            .ShouldBeTrue();

        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(_s.Tutor.UserId), PaymentScenario.TutorShare),
            (LedgerAccountKey.PlatformRevenue, PaymentScenario.Fee),
            (LedgerAccountKey.GatewayClearing, -Amount)
        );
    }

    [Fact]
    public async Task AutoCompleted_StudentDisputesWithinWindow_PayoutStopped()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        AdvanceTo(session.EndsAt + AutoCompleteAfter);
        (await AutoCompleteAsync()).ShouldBe(1);

        Factory.Time.Advance(TimeSpan.FromHours(23));
        await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/sessions/{session.Id}/dispute",
            _s.StudentToken(student),
            new { reason = "Gia sư không dạy buổi này" },
            HttpStatusCode.Created
        );

        Factory.Time.Advance(TimeSpan.FromHours(2));
        (await _s.ReleaseAsync()).ShouldBe(0);
        (await _s.BookingAsync(booking))
            .Sessions.Single()
            .PayoutStatus.ShouldBe(PayoutStatus.Disputed);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), 0m)
        );
    }

    [Fact]
    public async Task CancelledBooking_PastUnsettledSession_AutoCompleted_UpcomingRefunded_BalancesCorrect()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student, weeks: 2);
        await _s.ConfirmAsync(booking);
        var sessions = (await _s.BookingAsync(booking)).Sessions.OrderBy(s => s.StartsAt).ToList();

        // Gia sư huỷ sau buổi đầu mà không chốt buổi đó: buổi sau được hoàn, buổi đầu vẫn giữ tiền.
        AdvanceTo(sessions[0].EndsAt.AddHours(1));
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/cancel",
                _s.TutorToken(),
                new { reason = "Chuyển công tác" }
            )
        );
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), Amount),
            (LedgerAccountKey.Available(student), Amount)
        );

        AdvanceTo(sessions[0].EndsAt + AutoCompleteAfter);
        (await AutoCompleteAsync()).ShouldBe(1);
        var after = await _s.BookingAsync(booking);
        after.Status.ShouldBe(BookingStatus.Cancelled);
        after.Sessions.Single(s => s.Id == sessions[0].Id).CompletedAutomatically.ShouldBeTrue();
        after
            .Sessions.Single(s => s.Id == sessions[1].Id)
            .PayoutStatus.ShouldBe(PayoutStatus.Refunded);

        Factory.Time.Advance(TimeSpan.FromHours(24));
        (await _s.ReleaseAsync()).ShouldBe(1);
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Escrow(student), 0m),
            (LedgerAccountKey.Available(student), Amount),
            (LedgerAccountKey.Available(_s.Tutor.UserId), PaymentScenario.TutorShare),
            (LedgerAccountKey.PlatformRevenue, PaymentScenario.Fee),
            (LedgerAccountKey.GatewayClearing, -2 * Amount)
        );
    }

    [Fact]
    public async Task PendingBookingPastSession_IsExpiredNotAutoCompleted()
    {
        // Lịch chờ gia sư xác nhận mà buổi đã qua thuộc job hết hạn (hoàn tiền), không tự hoàn thành.
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        AdvanceTo(session.EndsAt + AutoCompleteAfter);

        (await AutoCompleteAsync()).ShouldBe(0);
        (await _s.BookingAsync(booking)).Status.ShouldBe(BookingStatus.Pending);
        await Factory.ShouldHaveBalancesAsync((LedgerAccountKey.Escrow(student), Amount));
    }

    private void AdvanceTo(DateTimeOffset target)
    {
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }
    }

    private async Task<int> AutoCompleteAsync()
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new AutoCompleteSessionsCommand(), Ct);
    }
}
