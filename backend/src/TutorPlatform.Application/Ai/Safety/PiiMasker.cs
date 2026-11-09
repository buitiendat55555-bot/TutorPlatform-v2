using System.Text.RegularExpressions;

namespace TutorPlatform.Application.Ai.Safety;

/// <summary>Che thông tin cá nhân trước khi gửi cho model: email, số điện thoại VN, CCCD 12 số, số thẻ/tài khoản 9–16 số.</summary>
public static partial class PiiMasker
{
    public const string Placeholder = "[đã ẩn]";

    public static string Mask(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var result = EmailRegex().Replace(text, Placeholder);
        result = PhoneRegex().Replace(result, Placeholder);
        return LongNumberRegex().Replace(result, Placeholder);
    }

    [GeneratedRegex(@"[\w.+\-]+@[\w\-]+(?:\.[\w\-]+)+", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();

    // (+84|0) rồi 9–10 chữ số, cho phép dấu cách, chấm, gạch giữa các số.
    [GeneratedRegex(
        @"(?<![\w])(?:\+84|0)(?:[\s.\-]?\d){9,10}(?!\d)",
        RegexOptions.CultureInvariant
    )]
    private static partial Regex PhoneRegex();

    // CCCD (12 số) và số thẻ/tài khoản (9–16 số) liền nhau.
    [GeneratedRegex(@"(?<!\d)\d{9,16}(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex LongNumberRegex();
}
