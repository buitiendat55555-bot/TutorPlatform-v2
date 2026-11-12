namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Chốt chặn "không gửi dữ liệu ra ngoài": mọi yêu cầu của HttpClient <c>ollama</c> chỉ được tới đúng máy chủ:cổng của
/// <c>AI:Endpoint</c> đã cấu hình. URL khác (kể cả do cấu hình bị đổi lúc chạy hoặc chuyển hướng) bị từ chối trước khi
/// rời tiến trình.
/// </summary>
public sealed class LocalOnlyGuardHandler(Uri allowedEndpoint) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(request);
        var uri = request.RequestUri;
        if (
            uri is null
            || !uri.IsAbsoluteUri
            || !string.Equals(uri.Host, allowedEndpoint.Host, StringComparison.OrdinalIgnoreCase)
            || uri.Port != allowedEndpoint.Port
        )
        {
            throw new InvalidOperationException(
                "Yêu cầu AI bị chặn: chỉ được gọi tới AI:Endpoint đã cấu hình."
            );
        }

        return base.SendAsync(request, cancellationToken);
    }
}
