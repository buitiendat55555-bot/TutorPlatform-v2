namespace TutorPlatform.Domain.Payments;

/// <summary>Cổng thanh toán (P9).</summary>
public enum PaymentProvider
{
    VnPay = 0,

    /// <summary>Cổng giả lập cho dev/test (ký bằng khoá giả lập, cùng luồng IPN).</summary>
    Simulated = 1,
}

/// <summary>Trạng thái giao dịch: <see cref="Pending"/> → <see cref="Succeeded"/> / <see cref="Failed"/> (chỉ một lần).</summary>
public enum PaymentStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
}
