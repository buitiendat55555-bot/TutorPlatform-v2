using System.Text.Json;
using System.Text.Json.Serialization;
using Mediator;
using Microsoft.Extensions.Logging;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Payments.Callbacks;

/// <summary>
/// Phản hồi IPN theo tài liệu VNPay (https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html, mục "IPN URL"):
/// JSON <c>{"RspCode": "..", "Message": ".."}</c>. VNPay ngừng gọi lại khi nhận <c>00</c>/<c>02</c>; các mã khác (hoặc
/// timeout) được gọi lại tối đa 10 lần, cách 5 phút.
/// </summary>
public sealed record IpnResponse(
    [property: JsonPropertyName("RspCode")] string RspCode,
    [property: JsonPropertyName("Message")] string Message
)
{
    public static IpnResponse Confirmed { get; } = new("00", "Confirm Success");

    public static IpnResponse OrderNotFound { get; } = new("01", "Order not found");

    public static IpnResponse AlreadyConfirmed { get; } = new("02", "Order already confirmed");

    public static IpnResponse InvalidAmount { get; } = new("04", "invalid amount");

    public static IpnResponse InvalidSignature { get; } = new("97", "Invalid signature");

    public static IpnResponse UnknownError { get; } = new("99", "Unknown error");
}

/// <summary>IPN từ cổng (hoặc cổng giả lập): toàn bộ tham số query.</summary>
public sealed record HandlePaymentIpnCommand(IReadOnlyDictionary<string, string> Parameters)
    : ICommand<IpnResponse>;

/// <summary>
/// Xử lý IPN — nguồn sự thật của thanh toán (P7). Thứ tự kiểm như mẫu của VNPay: chữ ký (97) → giao dịch tồn tại (01) →
/// số tiền (04) → đã xử lý (02). Chữ ký đúng nhưng không phải kết quả giao dịch (<see cref="PaymentCallbackStatus.NotACallback"/>,
/// vd. query của URL thanh toán đã ký bị phát lại) cũng trả 97; payment tạo qua cổng khác cổng hiện tại trả 01. Trong MỘT giao dịch CSDL, khoá dòng payment (<c>FOR NO KEY UPDATE</c>) nên hai IPN song
/// song cùng mã chạy tuần tự, bên sau thấy đã chốt và trả <c>02</c> — chỉ ghi sổ một lần.
/// <list type="bullet">
/// <item>Cổng báo lỗi/huỷ (<c>vnp_ResponseCode</c> hoặc <c>vnp_TransactionStatus</c> ≠ <c>00</c>) → payment
/// <see cref="PaymentStatus.Failed"/>, lịch giữ nguyên (còn hạn thì học viên tạo thanh toán khác).</item>
/// <item>Thành công + lịch còn nhận thanh toán (<c>Booking.MarkPaid</c>) → journal <see cref="JournalType.Deposit"/>
/// (GatewayClearing → Escrow học viên), lịch <c>Pending</c>.</item>
/// <item>Thành công nhưng lịch không còn nhận (hết hạn, đã huỷ, đã trả bằng cách khác...) → journal
/// <see cref="JournalType.DepositToWallet"/> (GatewayClearing → Available học viên): tiền không mất, lịch giữ nguyên.</item>
/// </list>
/// Lưu tham số gốc (không kèm chữ ký) vào payment. Mọi lỗi bất ngờ → <c>99</c> (rollback, VNPay gọi lại) — không bao
/// giờ ném ra ngoài, endpoint luôn trả JSON. Không log chữ ký hay toàn bộ query.
/// </summary>
public sealed partial class HandlePaymentIpnCommandHandler(
    IPaymentGateway gateway,
    IPaymentRepository payments,
    IBookingRepository bookings,
    ILedgerService ledger,
    IAppDbContext db,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    PayoutSettings payouts,
    BookingNotifier notifier,
    ILogger<HandlePaymentIpnCommandHandler> logger
) : ICommandHandler<HandlePaymentIpnCommand, IpnResponse>
{
    public async ValueTask<IpnResponse> Handle(
        HandlePaymentIpnCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var verification = gateway.VerifyCallback(command.Parameters);
        if (verification.Status == PaymentCallbackStatus.InvalidSignature)
        {
            LogInvalidSignature(logger);
            return IpnResponse.InvalidSignature;
        }

        if (verification.Status == PaymentCallbackStatus.NotACallback)
        {
            // Chữ ký đúng nhưng không phải kết quả giao dịch (vd. query của URL thanh toán bị phát lại) — coi như sai
            // chữ ký, không chạm CSDL.
            LogNotACallback(logger);
            return IpnResponse.InvalidSignature;
        }

        if (verification.Callback is not { } callback)
        {
            return IpnResponse.UnknownError;
        }

        try
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(
                ct => ProcessAsync(callback, ct),
                cancellationToken
            );
            var response = result.IsSuccess ? result.Value : IpnResponse.UnknownError;
            LogProcessed(logger, callback.TxnRef, response.RspCode);
            return response;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogFailed(logger, ex, callback.TxnRef);
            return IpnResponse.UnknownError;
        }
    }

    private async Task<Result<IpnResponse>> ProcessAsync(
        PaymentCallback callback,
        CancellationToken cancellationToken
    )
    {
        var payment = await payments.GetByTxnRefForUpdateAsync(callback.TxnRef, cancellationToken);
        // Giao dịch tạo qua cổng khác (vd. đổi Provider giữa chừng): cổng hiện tại không có thẩm quyền chốt nó.
        if (payment is null || payment.Provider != gateway.Provider)
        {
            return IpnResponse.OrderNotFound;
        }

        if (payment.Amount != callback.Amount)
        {
            return IpnResponse.InvalidAmount;
        }

        if (payment.Status != PaymentStatus.Pending)
        {
            return IpnResponse.AlreadyConfirmed;
        }

        var now = timeProvider.GetUtcNow();
        var raw = JsonSerializer.Serialize(callback.Raw);
        if (!callback.IsSuccess)
        {
            payment.MarkFailed(callback.ProviderTxnNo, callback.ResponseCode, now, raw);
            await db.SaveChangesAsync(cancellationToken);
            return IpnResponse.Confirmed;
        }

        payment.MarkSucceeded(callback.ProviderTxnNo, callback.ResponseCode, now, raw);

        var booking = await bookings.GetByIdAsync(payment.BookingId, cancellationToken);
        var paid = false;
        if (booking is not null)
        {
            try
            {
                booking.MarkPaid(now, payouts.PlatformFeePercent);
                paid = true;
            }
            catch (DomainException)
            {
                // Lịch không còn nhận thanh toán (hết hạn/đã huỷ/đã trả) → tiền vào ví học viên.
            }
        }

        if (paid)
        {
            // Gia sư: có lịch mới đã trả chờ xác nhận — cùng giao dịch với thanh toán.
            await notifier.NotifyAsync(
                booking!,
                NotificationType.BookingPaid,
                BookingRecipients.Tutor,
                cancellationToken: cancellationToken
            );
        }

        // Lưu payment + booking TRƯỚC khi ghi sổ: thứ tự khoá payment → booking (xmin) → tài khoản (P12).
        await db.SaveChangesAsync(cancellationToken);
        var posted = await ledger.PostAsync(
            paid ? JournalType.Deposit : JournalType.DepositToWallet,
            [
                new LedgerLine(LedgerAccountKey.GatewayClearing, -payment.Amount),
                new LedgerLine(
                    paid
                        ? LedgerAccountKey.Escrow(payment.UserId)
                        : LedgerAccountKey.Available(payment.UserId),
                    payment.Amount
                ),
            ],
            new JournalReferences(BookingId: payment.BookingId, PaymentId: payment.Id),
            cancellationToken: cancellationToken
        );
        return posted.IsSuccess ? IpnResponse.Confirmed : Result<IpnResponse>.Failure(posted.Error);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "IPN thanh toán sai chữ ký")]
    private static partial void LogInvalidSignature(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "IPN thanh toán đúng chữ ký nhưng không phải kết quả giao dịch (sai mã website/thiếu tham số kết quả/có tham số của request)"
    )]
    private static partial void LogNotACallback(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "IPN thanh toán {TxnRef} xử lý xong: RspCode {RspCode}"
    )]
    private static partial void LogProcessed(ILogger logger, string txnRef, string rspCode);

    [LoggerMessage(Level = LogLevel.Error, Message = "IPN thanh toán {TxnRef} lỗi, trả 99")]
    private static partial void LogFailed(ILogger logger, Exception exception, string txnRef);
}
