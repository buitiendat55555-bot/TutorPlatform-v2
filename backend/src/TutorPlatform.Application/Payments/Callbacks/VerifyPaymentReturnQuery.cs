using System.Text.RegularExpressions;
using Mediator;
using TutorPlatform.Application.Payments.Abstractions;

namespace TutorPlatform.Application.Payments.Callbacks;

/// <summary>Kết quả hiển thị sau khi cổng redirect học viên về (P8).</summary>
public enum PaymentReturnStatus
{
    /// <summary>Cổng báo thành công (trạng thái thật vẫn do IPN quyết định).</summary>
    Success = 0,

    /// <summary>Cổng báo thất bại/huỷ.</summary>
    Failed = 1,

    /// <summary>Sai chữ ký hoặc thiếu tham số — không tin được dữ liệu.</summary>
    Invalid = 2,
}

/// <summary>
/// Kết quả return URL: <paramref name="TxnRef"/> chỉ có khi chữ ký đúng (và đúng định dạng mã của hệ thống) để web gọi
/// <c>GET /api/payments/{txnRef}</c> lấy trạng thái thật.
/// </summary>
public sealed record PaymentReturnResult(string? TxnRef, PaymentReturnStatus Status);

/// <summary>Tham số cổng gắn vào return URL.</summary>
public sealed record VerifyPaymentReturnQuery(IReadOnlyDictionary<string, string> Parameters)
    : IQuery<PaymentReturnResult>;

/// <summary>
/// Return URL chỉ kiểm toàn vẹn dữ liệu (chữ ký) để hiển thị; KHÔNG cập nhật CSDL — tài liệu VNPay: "Không cập nhật
/// kết quả giao dịch tại địa chỉ này" (https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html).
/// </summary>
public sealed partial class VerifyPaymentReturnQueryHandler(IPaymentGateway gateway)
    : IQueryHandler<VerifyPaymentReturnQuery, PaymentReturnResult>
{
    public ValueTask<PaymentReturnResult> Handle(
        VerifyPaymentReturnQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var verification = gateway.VerifyCallback(query.Parameters);
        if (verification.Callback is not { } callback || !TxnRefPattern().IsMatch(callback.TxnRef))
        {
            return ValueTask.FromResult(new PaymentReturnResult(null, PaymentReturnStatus.Invalid));
        }

        return ValueTask.FromResult(
            new PaymentReturnResult(
                callback.TxnRef,
                callback.IsSuccess ? PaymentReturnStatus.Success : PaymentReturnStatus.Failed
            )
        );
    }

    /// <summary>Mã giao dịch của hệ thống: Guid dạng "N" (32 ký tự hex thường).</summary>
    [GeneratedRegex("^[0-9a-f]{32}$")]
    private static partial Regex TxnRefPattern();
}
