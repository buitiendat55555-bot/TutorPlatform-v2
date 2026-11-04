using System.Globalization;

namespace TutorPlatform.Domain.Common;

/// <summary>
/// Điền tham số vào mẫu thông điệp lấy từ <c>Resources/DomainMessages.resx</c>. Không phụ thuộc culture của máy chủ:
/// số nguyên định dạng invariant, số tiền định dạng VND kiểu vi-VN cố định (<c>10.000.000</c>).
/// </summary>
internal static class MessageFormat
{
    // Tự dựng thay vì CultureInfo.GetCultureInfo("vi-VN"): không phụ thuộc ICU/dữ liệu culture của image triển khai.
    private static readonly NumberFormatInfo VndNumberFormat = NumberFormatInfo.ReadOnly(
        new NumberFormatInfo
        {
            NumberGroupSeparator = ".",
            NumberDecimalSeparator = ",",
            NumberDecimalDigits = 0,
        }
    );

    public static string Format(string template, object? arg0, object? arg1) =>
        string.Format(CultureInfo.InvariantCulture, template, arg0, arg1);

    public static string Format(string template, object? arg) =>
        string.Format(CultureInfo.InvariantCulture, template, arg);

    /// <summary>Số tiền VND nguyên, phân tách hàng nghìn bằng dấu chấm (vd. <c>10.000.000</c>).</summary>
    public static string Vnd(decimal amount) => amount.ToString("N0", VndNumberFormat);
}
