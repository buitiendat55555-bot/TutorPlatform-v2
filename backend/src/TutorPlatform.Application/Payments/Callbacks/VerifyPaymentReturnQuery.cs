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
    : ICommand<PaymentReturnResult>;

/// <summary>
/// Return URL: kiểm chữ ký; khi cổng báo thành công thì tự chốt giao dịch bằng đúng luồng IPN (idempotent, khoá dòng payment)
/// để vẫn đúng khi cổng không gọi được IPN (sandbox chưa khai IPN URL). IPN đến sau chỉ nhận mã 02, không ghi sổ hai lần.
/// </summary>
public sealed partial class VerifyPaymentReturnQueryHandler(IPaymentGateway gateway, ISender sender)
    : ICommandHandler<VerifyPaymentReturnQuery, PaymentReturnResult>
{
    public async ValueTask<PaymentReturnResult> Handle(
        VerifyPaymentReturnQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var verification = gateway.VerifyCallback(query.Parameters);
        if (verification.Callback is not { } callback || !TxnRefPattern().IsMatch(callback.TxnRef))
        {
            return new PaymentReturnResult(null, PaymentReturnStatus.Invalid);
        }

        if (callback.IsSuccess)
        {
            // Idempotent: nếu IPN đã chốt thì trả 02, không ghi sổ lần hai. Lỗi bất ngờ để IPN/đối soát xử lý sau.
            _ = await sender.Send(new HandlePaymentIpnCommand(query.Parameters), cancellationToken);
        }

        return new PaymentReturnResult(
            callback.TxnRef,
            callback.IsSuccess ? PaymentReturnStatus.Success : PaymentReturnStatus.Failed
        );
    }

    /// <summary>Mã giao dịch của hệ thống: Guid dạng "N" (32 ký tự hex thường).</summary>
    [GeneratedRegex("^[0-9a-f]{32}$")]
    private static partial Regex TxnRefPattern();
}
