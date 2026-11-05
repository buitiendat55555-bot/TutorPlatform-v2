using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.ExpirePending;
using TutorPlatform.Application.Bookings.Reminders;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Bookings;

/// <summary>
/// Job nhắc lịch / hết hạn lịch chờ chạy command thật qua <see cref="ISender"/> trên PostgreSQL (job nền tắt trong
/// môi trường test): email vào <see cref="FakeEmailSender"/>, cờ <c>reminder_sent</c> và trạng thái được lưu.
/// </summary>
public class BookingMaintenanceTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Subject _math = null!;
    private GradeLevel _grade = null!;
    private TutorProfile _tutor = null!;
    private string _tutorEmail = null!;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _math = Subject.Create("Toán", "toan");
        _grade = GradeLevel.Create("Lớp 10", "lop-10", 10);
        _tutorEmail = $"gs-{Guid.NewGuid():N}@example.com";
        var userId = await Factory.CreateUserAsync(_tutorEmail, "Tutor", "Gia sư Minh");
        _tutor = TutorProfile.Create(userId, 200_000m, TeachingMode.Online);
        _tutor.AddSubject(_math.Id, _grade.Id);
        _tutor.ReplaceAvailability(
            Enum.GetValues<DayOfWeek>().Select(d => (d, new TimeOnly(0, 0), new TimeOnly(23, 30)))
        );
        _tutor.Approve();
        await SaveAsync(_math, _grade, _tutor);
    }

    [Fact]
    public async Task Reminders_SessionWithin24h_TwoMailsOnce_FarSessionAndPendingIgnored()
    {
        var studentEmail = $"hv-{Guid.NewGuid():N}@example.com";
        var studentId = await Factory.CreateUserAsync(studentEmail, "Student", "Học viên Lan");
        var soon = await BookingAsync(studentId, hoursFromNow: 20, confirm: true);
        var far = await BookingAsync(studentId, hoursFromNow: 30, confirm: true);
        await BookingAsync(
            await Factory.CreateUserAsync($"p-{Guid.NewGuid():N}@example.com", "Student"),
            hoursFromNow: 10,
            confirm: false
        );
        Factory.Emails.Clear();

        var first = await SendAsync(new SendSessionRemindersCommand(TimeSpan.FromHours(24)));

        first.ShouldBe(new SessionRemindersResult(1, 0, false));
        Factory
            .Emails.Messages.Select(m => m.To)
            .ShouldBe([studentEmail, _tutorEmail], ignoreOrder: true);
        Factory.Emails.SentTo(studentEmail).Single().TextBody.ShouldContain($"/bookings/{soon}");
        var local = TimeZoneInfo.ConvertTime(await StartOfAsync(soon), Vn);
        Factory
            .Emails.SentTo(_tutorEmail)
            .Single()
            .Subject.ShouldContain(
                local.ToString(
                    "HH:mm 'ngày' dd/MM/yyyy",
                    System.Globalization.CultureInfo.InvariantCulture
                )
            );

        var second = await SendAsync(new SendSessionRemindersCommand(TimeSpan.FromHours(24)));

        second.Reminded.ShouldBe(0);
        Factory.Emails.Messages.Count.ShouldBe(2);
        (await ReminderSentAsync(soon)).ShouldBeTrue();
        (await ReminderSentAsync(far)).ShouldBeFalse();
    }

    [Fact]
    public async Task ExpirePending_FirstSessionPassed_BecomesExpired_SessionsCancelled()
    {
        var studentId = await Factory.CreateUserAsync(
            $"hv-{Guid.NewGuid():N}@example.com",
            "Student"
        );
        var stale = await BookingAsync(studentId, hoursFromNow: -1, confirm: false);
        var upcoming = await BookingAsync(studentId, hoursFromNow: 5, confirm: false);

        var expired = await SendAsync(new ExpirePendingBookingsCommand());

        expired.ShouldBe(1);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var bookings = await db
            .Bookings.AsNoTracking()
            .Include(b => b.Sessions)
            .Where(b => b.Id == stale || b.Id == upcoming)
            .ToListAsync(Ct);
        var expiredBooking = bookings.Single(b => b.Id == stale);
        expiredBooking.Status.ShouldBe(BookingStatus.Expired);
        expiredBooking.Sessions.ShouldAllBe(s => s.Status == SessionStatus.Cancelled);
        bookings.Single(b => b.Id == upcoming).Status.ShouldBe(BookingStatus.Pending);
        // Lịch đã trả hết hạn ⇒ hoàn tiền buổi về ví; lịch còn chờ vẫn giữ trong Escrow.
        await Factory.ShouldHaveBalancesAsync(
            (LedgerAccountKey.Available(studentId), expiredBooking.TotalAmount),
            (LedgerAccountKey.Escrow(studentId), bookings.Single(b => b.Id == upcoming).TotalAmount)
        );

        (await SendAsync(new ExpirePendingBookingsCommand())).ShouldBe(0);
    }

    // ---------- Hỗ trợ ----------

    private async Task<TResponse> SendAsync<TResponse>(ICommand<TResponse> command)
    {
        await using var scope = Factory.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }

    /// <summary>
    /// Booking một buổi 90 phút bắt đầu ở mốc 30 phút gần nhất sau "bây giờ" + <paramref name="hoursFromNow"/> giờ
    /// (âm = đã qua) — dựng thẳng qua miền với "bây giờ" lùi đủ xa để hợp lệ.
    /// </summary>
    private async Task<Guid> BookingAsync(Guid studentId, double hoursFromNow, bool confirm)
    {
        var now = Factory.Time.GetUtcNow();
        var ticks = TimeSpan.FromMinutes(30).Ticks;
        var target = now.AddHours(hoursFromNow);
        var start = new DateTimeOffset(
            (target.UtcTicks + ticks - 1) / ticks * ticks,
            TimeSpan.Zero
        );
        // Khung rảnh 00:00–23:30 giờ VN: buổi 60 phút muộn hơn 22:30 thì lùi về 22:30 cùng ngày (lệch ≤ 1,5 giờ, không
        // đổi ý nghĩa "trong/ngoài 24 giờ", "đã qua/chưa tới" của các mốc dùng trong test).
        var local = TimeZoneInfo.ConvertTime(start, Vn);
        if (local.TimeOfDay > new TimeSpan(22, 30, 0))
        {
            start = new DateTimeOffset(local.Date.AddHours(22.5), local.Offset).ToUniversalTime();
        }

        var createdAt = start.AddDays(-1);
        var booking = Booking.Create(
            studentId,
            _tutor,
            _math.Id,
            _grade.Id,
            BookingMode.Online,
            start,
            60,
            1,
            createdAt,
            Vn
        );
        // Đã thanh toán lúc đặt (GD3, P1): lịch Pending chờ gia sư như GD2.
        booking.MarkPaid(createdAt);
        if (confirm)
        {
            booking.Confirm(createdAt);
        }

        await SaveAsync(booking);
        await Factory.FundEscrowAsync(studentId, booking.TotalAmount);
        return booking.Id;
    }

    private async Task<DateTimeOffset> StartOfAsync(Guid bookingId)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db
            .BookingSessions.Where(s => s.BookingId == bookingId)
            .Select(s => s.StartsAt)
            .SingleAsync(Ct);
    }

    private async Task<bool> ReminderSentAsync(Guid bookingId)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db
            .BookingSessions.Where(s => s.BookingId == bookingId)
            .Select(s => s.ReminderSent)
            .SingleAsync(Ct);
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }
}
