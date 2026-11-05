using TutorPlatform.Application.Payments.Callbacks;
using TutorPlatform.Infrastructure.Email;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>Tham số query của request thành từ điển (khoá trùng: các giá trị nối bằng dấu phẩy — chữ ký sẽ sai).</summary>
public static class QueryParameters
{
    public static IReadOnlyDictionary<string, string> From(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Query.ToDictionary(
            q => q.Key,
            q => q.Value.ToString(),
            StringComparer.Ordinal
        );
    }
}

/// <summary>Redirect về trang kết quả thanh toán của web sau return URL/cổng giả lập (P8).</summary>
public static class PaymentRedirects
{
    public const string ResultPath = "/payments/result";

    public static string ToWebUrl(AppOptions options, PaymentReturnResult result)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(result);
        var status = result.Status switch
        {
            PaymentReturnStatus.Success => "success",
            PaymentReturnStatus.Failed => "failed",
            _ => "invalid",
        };
        var query = result.TxnRef is null
            ? $"status={status}"
            : $"txnRef={Uri.EscapeDataString(result.TxnRef)}&status={status}";
        return $"{options.WebBaseUrl.TrimEnd('/')}{ResultPath}?{query}";
    }

    public static IResult ToWebResult(AppOptions options, PaymentReturnResult result) =>
        TypedResults.Redirect(ToWebUrl(options, result));
}
