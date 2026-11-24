using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Bookings;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Application.Payments.Common;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Payments.Create;

/// <summary>
/// Học viên tạo (hoặc lấy lại) giao dịch thanh toán cổng cho lịch <see cref="BookingStatus.AwaitingPayment"/> của mình
/// (P1, P9). <paramref name="ClientIp"/> là IP của request (<c>vnp_IpAddr</c>).
/// </summary>
public sealed record CreatePaymentCommand(Guid BookingId, string ClientIp)
    : ICommand<Result<PaymentUrlDto>>;

/// <summary>
/// Trong một giao dịch, khoá lịch gia sư/học viên (advisory lock như lúc đặt lịch) để hai lần bấm "Thanh toán" song
/// song không tạo hai giao dịch:
/// <list type="bullet">
/// <item>Lịch không tồn tại/không phải của người gọi → 404 <c>booking.not_found</c>; không còn chờ thanh toán → 409
/// <c>payment.booking_not_payable</c>; quá hạn giữ chỗ → 409 <c>payment.booking_expired</c>.</item>
/// <item>Còn giao dịch <see cref="PaymentStatus.Pending"/> chưa hết hạn ở cùng cổng, tạo trong <see cref="ReuseWindow"/> gần
/// đây (bấm đúp) → dựng lại URL của chính giao dịch đó. Cũ hơn thì KHÔNG dùng lại: lượt trước có thể đã vào tới trang
/// ngân hàng/OTP và VNPay từ chối cùng <c>vnp_TxnRef</c> (mã <c>01</c>, giao dịch đã tồn tại). Giao dịch cũ vẫn Pending để IPN
/// đến trễ còn chốt được (tiền vào ví nếu lịch đã trả bằng lượt khác).</item>
/// <item>Không thì tạo giao dịch mới, hạn = hết thời gian giữ chỗ của lịch (<c>CreatedAt + PaymentTimeout</c>) để
/// học viên không trả tiền cho chỗ đã bị nhả.</item>
/// </list>
/// </summary>
public sealed class CreatePaymentCommandHandler(
    IBookingRepository bookings,
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork,
    IPaymentGateway gateway,
    ICurrentUser currentUser,
    TimeProvider timeProvider,
    BookingSettings settings
) : ICommandHandler<CreatePaymentCommand, Result<PaymentUrlDto>>
{
    /// <summary>Nội dung đơn gửi cổng: tiếng Việt không dấu, không ký tự đặc biệt (yêu cầu của VNPay).</summary>
    public const string OrderInfoPrefix = "Thanh toan lich hoc ";

    /// <summary>Cửa sổ chống bấm đúp: trong khoảng này dùng lại giao dịch Pending vừa tạo.</summary>
    public static readonly TimeSpan ReuseWindow = TimeSpan.FromSeconds(20);

    public async ValueTask<Result<PaymentUrlDto>> Handle(
        CreatePaymentCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        return await unitOfWork.ExecuteInTransactionAsync(
            ct => CreateAsync(command, userId, ct),
            cancellationToken
        );
    }

    private async Task<Result<PaymentUrlDto>> CreateAsync(
        CreatePaymentCommand command,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var booking = await bookings.GetByIdAsync(command.BookingId, cancellationToken);
        if (booking is null || booking.StudentId != userId)
        {
            return BookingErrors.NotFound;
        }

        await bookings.LockSchedulesAsync(
            booking.TutorProfileId,
            booking.StudentId,
            cancellationToken
        );

        var now = timeProvider.GetUtcNow();
        if (booking.Status != BookingStatus.AwaitingPayment)
        {
            return PaymentErrors.BookingNotPayable;
        }

        if (booking.IsExpiredAt(now, settings.Policy))
        {
            return PaymentErrors.BookingExpired;
        }

        var existing = await executor.FirstOrDefaultAsync(
            db.Payments.Where(p =>
                    p.BookingId == booking.Id
                    && p.Provider == gateway.Provider
                    && p.Status == PaymentStatus.Pending
                    && p.ExpiresAt > now
                    && p.CreatedAt > now - ReuseWindow
                )
                .OrderByDescending(p => p.CreatedAt),
            cancellationToken
        );
        if (existing is not null)
        {
            return ToDto(existing, command.ClientIp);
        }

        var holdEndsAt = booking.CreatedAt + settings.Policy.PaymentTimeout;
        var payment = Payment.Create(
            booking.Id,
            userId,
            gateway.Provider,
            booking.PayableAmount,
            now,
            holdEndsAt - now
        );
        db.Add(payment);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(payment, command.ClientIp);
    }

    private PaymentUrlDto ToDto(Payment payment, string clientIp) =>
        new(
            gateway.CreatePaymentUrl(
                new PaymentUrlRequest(
                    payment.TxnRef,
                    payment.Amount,
                    OrderInfoPrefix + payment.TxnRef,
                    clientIp,
                    payment.CreatedAt,
                    payment.ExpiresAt
                )
            ),
            payment.TxnRef,
            payment.ExpiresAt
        );
}
