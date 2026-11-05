using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace TutorPlatform.Infrastructure.Payments;

/// <summary>
/// Ký/kiểm chữ ký tham số VNPay (API 2.1.0) theo tài liệu
/// https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html và thư viện mẫu .NET của VNPay (<c>VnPayLibrary</c>):
/// <list type="number">
/// <item>Lấy các tham số <c>vnp_*</c> có giá trị khác rỗng, bỏ <c>vnp_SecureHash</c>/<c>vnp_SecureHashType</c>.</item>
/// <item>Sắp xếp theo tên khoá, so sánh <b>ordinal</b> (mẫu dùng <c>CompareOptions.Ordinal</c>).</item>
/// <item>Nối <c>UrlEncode(key)=UrlEncode(value)</c> bằng <c>&amp;</c> với <see cref="WebUtility.UrlEncode"/> (dấu cách
/// thành <c>+</c>, UTF-8, hex HOA) — chuỗi ký chính là query string gửi đi.</item>
/// <item>Chữ ký = HMAC-SHA512(HashSecret, chuỗi trên, UTF-8), hex.</item>
/// </list>
/// So sánh chữ ký thời gian hằng (<see cref="CryptographicOperations.FixedTimeEquals"/>), không phân biệt hoa/thường hex.
/// </summary>
public static class VnPaySigner
{
    public const string ParameterPrefix = "vnp_";
    public const string SecureHashKey = "vnp_SecureHash";
    public const string SecureHashTypeKey = "vnp_SecureHashType";

    /// <summary>Chuỗi dữ liệu ký (cũng là query string, chưa kèm chữ ký).</summary>
    public static string BuildSignData(IEnumerable<KeyValuePair<string, string>> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var builder = new StringBuilder();
        foreach (
            var (key, value) in parameters
                .Where(p => IsSignedKey(p.Key) && !string.IsNullOrEmpty(p.Value))
                .OrderBy(p => p.Key, StringComparer.Ordinal)
        )
        {
            if (builder.Length > 0)
            {
                builder.Append('&');
            }

            builder
                .Append(WebUtility.UrlEncode(key))
                .Append('=')
                .Append(WebUtility.UrlEncode(value));
        }

        return builder.ToString();
    }

    /// <summary>HMAC-SHA512 của <paramref name="data"/> với <paramref name="hashSecret"/> (UTF-8), hex thường.</summary>
    public static string Sign(string hashSecret, string data)
    {
        ArgumentException.ThrowIfNullOrEmpty(hashSecret);
        ArgumentNullException.ThrowIfNull(data);
        return Convert.ToHexStringLower(
            HMACSHA512.HashData(Encoding.UTF8.GetBytes(hashSecret), Encoding.UTF8.GetBytes(data))
        );
    }

    /// <summary>Query string đã ký: <c>{dữ liệu ký}&amp;vnp_SecureHash={chữ ký}</c>.</summary>
    public static string BuildSignedQuery(
        string hashSecret,
        IEnumerable<KeyValuePair<string, string>> parameters
    )
    {
        var data = BuildSignData(parameters);
        return $"{data}&{SecureHashKey}={Sign(hashSecret, data)}";
    }

    /// <summary>Chữ ký <c>vnp_SecureHash</c> trong <paramref name="parameters"/> khớp với dữ liệu còn lại.</summary>
    public static bool Verify(string hashSecret, IReadOnlyDictionary<string, string> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (
            !parameters.TryGetValue(SecureHashKey, out var provided)
            || string.IsNullOrEmpty(provided)
        )
        {
            return false;
        }

        var expected = Encoding.ASCII.GetBytes(Sign(hashSecret, BuildSignData(parameters)));
        var actual = Encoding.ASCII.GetBytes(provided.ToLowerInvariant());
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    /// <summary>Tham số tham gia chữ ký: tiền tố <c>vnp_</c>, trừ chính chữ ký và loại chữ ký.</summary>
    public static bool IsSignedKey(string key) =>
        key.StartsWith(ParameterPrefix, StringComparison.Ordinal)
        && key != SecureHashKey
        && key != SecureHashTypeKey;
}
