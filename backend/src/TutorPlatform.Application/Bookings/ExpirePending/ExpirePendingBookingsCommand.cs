using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Bookings.ExpirePending;

/// <summary>
/// Lịch chưa trả quá <c>Payments:PaymentTimeoutMinutes</c> (P1), lịch chờ xác nhận mà gia sư không phản hồi sau
/// <c>Booking:PendingTtlHours</c> kể từ lúc trả, hoặc lịch chưa trả/chờ mà buổi đầu đã tới giờ →
/// <see cref="BookingStatus.Expired"/> (D5, D9), tối đa
/// <see cref="BatchSize"/> booking mỗi lần gọi. Lịch đã trả được hoàn 100% về ví học viên (P5). Trả về số booking đã
/// hết hạn.
/// </summary>
public sealed record ExpirePendingBookingsCommand(int BatchSize = 100) : ICommand<int>;

/// <summary>
/// Mỗi booking một giao dịch: nạp lại booking, <c>Expire</c>, lưu (kiểm <c>xmin</c>) rồi ghi journal hoàn tiền
/// (Escrow → Available học viên) — trạng thái và tiền cùng commit. Booking vừa bị instance/thao tác khác sửa
/// (<see cref="ConcurrencyConflictException"/>) hoặc lỗi sổ cái ⇒ rollback riêng booking đó (DbContext được dọn), các
/// booking khác trong lô vẫn xử lý; lần chạy sau đọc lại trạng thái mới. Không gộp cả lô vào một giao dịch để không giữ
/// khoá tài khoản của nhiều học viên cùng lúc (nguy cơ deadlock với giao dịch tiền khác).
/// </summary>
public sealed partial class ExpirePendingBookingsCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    EscrowLedger escrow,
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
        var due = (
            await bookings.GetExpiredUnconfirmedAsync(
                now,
                now - settings.Policy.PaymentTimeout,
                now - settings.Policy.PendingTtl,
                command.BatchSize,
                cancellationToken
            )
        )
            .Where(b => b.IsExpiredAt(now, settings.Policy))
            .Select(b => b.Id)
            .ToList();

        var expired = 0;
        foreach (var bookingId in due)
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(
                ct => ExpireOneAsync(bookingId, now, ct),
                cancellationToken
            );
            if (result.IsFailure)
            {
                LogSkipped(logger, bookingId, result.Error!.Code);
            }
            else if (result.Value)
            {
                expired++;
            }
        }

        return expired;
    }

    /// <summary>
    /// <c>true</c> = đã hết hạn; <c>false</c> = không còn cần hết hạn (đã đổi trạng thái). Xung đột trả về lỗi (không
    /// ném) để <see cref="IUnitOfWork"/> rollback và dọn DbContext trước booking kế tiếp.
    /// </summary>
    private async Task<Result<bool>> ExpireOneAsync(
        Guid bookingId,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(bookingId, cancellationToken);
        if (booking is null || !booking.IsExpiredAt(now, settings.Policy))
        {
            return false;
        }

        var refund = booking.Expire(now, settings.Policy);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            return BookingErrors.ConcurrencyConflict;
        }
        catch (TransientDatabaseConflictException)
        {
            return BookingErrors.ConcurrencyConflict;
        }

        var refunded = await escrow.RefundAsync(booking, refund, cancellationToken);
        return refunded.IsSuccess ? true : Result<bool>.Failure(refunded.Error!);
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Bỏ qua hết hạn lịch {BookingId} ({Code}); lần chạy sau sẽ thử lại"
    )]
    private static partial void LogSkipped(ILogger logger, Guid bookingId, string code);
}
