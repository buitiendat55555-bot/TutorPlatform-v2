using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.ExpirePending;

/// <summary>
/// Lịch chưa trả quá <c>Payments:PaymentTimeoutMinutes</c> (P1), lịch chờ xác nhận mà gia sư không phản hồi sau
/// <c>Booking:PendingTtlHours</c> kể từ lúc trả, hoặc lịch chưa trả/chờ mà buổi đầu đã tới giờ →
/// <see cref="BookingStatus.Expired"/> (D5, D9), tối đa
/// <see cref="BatchSize"/> booking mỗi lần gọi. Trả về số booking đã hết hạn.
/// </summary>
public sealed record ExpirePendingBookingsCommand(int BatchSize = 100) : ICommand<int>;

/// <summary>
/// Lưu cả lô trong một lần (một giao dịch, kiểm tra <c>xmin</c> từng booking): nếu instance khác hoặc gia sư vừa sửa
/// một booking trong lô ⇒ <see cref="ConcurrencyConflictException"/>, bỏ qua lô — lần chạy sau đọc lại trạng thái mới.
/// </summary>
public sealed partial class ExpirePendingBookingsCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    TimeProvider timeProvider,
    BookingSettings settings,
    ILogger<ExpirePendingBookingsCommandHandler> logger
) : ICommandHandler<ExpirePendingBookingsCommand, int>
{
    public async ValueTask<int> Handle(
        ExpirePendingBookingsCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(command.BatchSize);

        var now = timeProvider.GetUtcNow();
        var expired = (
            await bookings.GetExpiredUnconfirmedAsync(
                now,
                now - settings.Policy.PaymentTimeout,
                now - settings.Policy.PendingTtl,
                command.BatchSize,
                cancellationToken
            )
        )
            .Where(b => b.IsExpiredAt(now, settings.Policy))
            .ToList();
        if (expired.Count == 0)
        {
            return 0;
        }

        foreach (var booking in expired)
        {
            // TODO(GD3 Task 4): lịch Pending đã trả ⇒ ghi sổ hoàn tiền (Escrow → Available học viên) qua ILedgerService trong
            // cùng giao dịch với số tiền Expire trả về. Hiện Expire chỉ đổi trạng thái tiền buổi sang Refunded.
            _ = booking.Expire(now, settings.Policy);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            LogBatchSkipped(logger, expired.Count);
            return 0;
        }

        return expired.Count;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Bỏ qua lô hết hạn {Count} lịch chờ: booking vừa được instance/thao tác khác sửa"
    )]
    private static partial void LogBatchSkipped(ILogger logger, int count);
}
