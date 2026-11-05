using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Ledger;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Đánh dấu lịch đã thanh toán ngoài HTTP cho các test luồng GD2 (từ GD3 lịch mới ở <c>AwaitingPayment</c>, phải trả
/// trước khi gia sư xác nhận — P1): trong một giao dịch, <c>Booking.MarkPaid</c> + journal <see cref="JournalType.Deposit"/>
/// (GatewayClearing → Escrow học viên) như IPN thành công.
/// <para>
/// TODO(GD3 Task 3/7): khi có <c>POST /api/bookings/{id}/payments</c> + IPN giả lập, thay helper này bằng luồng thanh
/// toán thật (tạo thanh toán → IPN ký bằng khoá test) trong test luồng end-to-end.
/// </para>
/// </summary>
internal static class TestPayments
{
    public static async Task MarkBookingPaidAsync(this ApiFactory factory, Guid bookingId)
    {
        await using var scope = factory.CreateScope();
        var services = scope.ServiceProvider;
        var bookings = services.GetRequiredService<IBookingRepository>();
        var ledger = services.GetRequiredService<ILedgerService>();
        var db = services.GetRequiredService<IAppDbContext>();
        var result = await services
            .GetRequiredService<IUnitOfWork>()
            .ExecuteInTransactionAsync(
                async ct =>
                {
                    var booking =
                        await bookings.GetByIdAsync(bookingId, ct)
                        ?? throw new InvalidOperationException($"Không có booking {bookingId}.");
                    booking.MarkPaid(factory.Time.GetUtcNow());
                    await db.SaveChangesAsync(ct);
                    var posted = await ledger.PostAsync(
                        JournalType.Deposit,
                        [
                            new(LedgerAccountKey.GatewayClearing, -booking.TotalAmount),
                            new(LedgerAccountKey.Escrow(booking.StudentId), booking.TotalAmount),
                        ],
                        new JournalReferences(BookingId: booking.Id),
                        cancellationToken: ct
                    );
                    return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error);
                },
                TestContext.Current.CancellationToken
            );
        if (result.IsFailure)
        {
            throw new InvalidOperationException(result.Error.Code);
        }
    }
}
