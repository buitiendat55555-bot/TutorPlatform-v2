using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Common.Abstractions;

namespace TutorPlatform.Infrastructure.Files;

/// <summary>
/// <see cref="IFileStorage"/> trên Cloudinary bằng REST API (không SDK). Mọi tệp tải lên là <c>resource_type=raw</c>,
/// <c>type=authenticated</c>: không có URL công khai; API đọc lại bằng URL phân phối có chữ ký (<c>s--sig--</c>) ngay
/// phía máy chủ rồi phát qua endpoint có phân quyền như bản cục bộ. Khoá file giữ nguyên dạng
/// <c>{category}/{guid-32-hex}{ext}</c> (làm <c>public_id</c>, có thể thêm tiền tố thư mục cấu hình). Chữ ký API: SHA-1
/// của <c>tham_số_sắp_xếp</c> + API secret (tài liệu "Generating authentication signatures").
/// Lỗi mạng/4xx/5xx ⇒ <see cref="IOException"/> với thông điệp không chứa secret/URL.
/// </summary>
public sealed partial class CloudinaryFileStorage : IFileStorage
{
    public const string HttpClientName = "cloudinary";
    private const string DeliveryType = "authenticated";

    private readonly IHttpClientFactory _httpClients;
    private readonly TimeProvider _time;
    private readonly CloudinaryCredentials _credentials;
    private readonly string _apiBase;
    private readonly string _deliveryBase;
    private readonly string _folder;

    public CloudinaryFileStorage(
        IHttpClientFactory httpClients,
        IOptions<StorageOptions> options,
        TimeProvider time
    )
    {
        ArgumentNullException.ThrowIfNull(httpClients);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(time);
        _httpClients = httpClients;
        _time = time;
        var cloudinary = options.Value.Cloudinary;
        if (!CloudinaryCredentials.TryParse(cloudinary.Url, out var credentials))
        {
            throw new InvalidOperationException(
                "Storage:Cloudinary:Url (hoặc CLOUDINARY_URL) không hợp lệ; dạng cloudinary://api_key:api_secret@cloud_name."
            );
        }

        _credentials = credentials!;
        _apiBase = cloudinary.ApiBaseUrl.TrimEnd('/');
        _deliveryBase = cloudinary.DeliveryBaseUrl.TrimEnd('/');
        _folder = string.IsNullOrWhiteSpace(cloudinary.Folder)
            ? string.Empty
            : cloudinary.Folder.Trim().Trim('/') + "/";
    }

    public async Task<string> SaveAsync(
        string category,
        Stream content,
        string extension,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(content);
        if (category is null || !CategoryRegex().IsMatch(category))
        {
            throw new ArgumentException("Nhóm file không hợp lệ.", nameof(category));
        }

        if (extension is null || !ExtensionRegex().IsMatch(extension))
        {
            throw new ArgumentException("Phần mở rộng không hợp lệ.", nameof(extension));
        }

        var key = $"{category}/{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var publicId = _folder + key;
        var timestamp = Timestamp();
        var signature = SignApi(
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["public_id"] = publicId,
                ["timestamp"] = timestamp,
                ["type"] = DeliveryType,
            }
        );

        using var form = new MultipartFormDataContent
        {
            { new StringContent(_credentials.ApiKey), "api_key" },
            { new StringContent(timestamp), "timestamp" },
            { new StringContent(signature), "signature" },
            { new StringContent(publicId), "public_id" },
            { new StringContent(DeliveryType), "type" },
            { new StreamContent(content), "file", Path.GetFileName(key) },
        };

        using var response = await SendAsync(
            () =>
                new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{_apiBase}/v1_1/{_credentials.CloudName}/raw/upload"
                )
                {
                    Content = form,
                },
            cancellationToken
        );
        if (!response.IsSuccessStatusCode)
        {
            throw new IOException($"Cloudinary từ chối tải lên (HTTP {(int)response.StatusCode}).");
        }

        try
        {
            await using var body = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var json = await JsonDocument.ParseAsync(
                body,
                cancellationToken: cancellationToken
            );
            if (
                !json.RootElement.TryGetProperty("public_id", out var id)
                || id.GetString() != publicId
            )
            {
                throw new IOException("Phản hồi tải lên của Cloudinary không khớp.");
            }
        }
        catch (JsonException ex)
        {
            throw new IOException("Phản hồi tải lên của Cloudinary không đọc được.", ex);
        }

        return key;
    }

    public async Task<Stream?> OpenReadAsync(
        string key,
        CancellationToken cancellationToken = default
    )
    {
        var publicId = PublicIdOf(key);
        var url =
            $"{_deliveryBase}/{_credentials.CloudName}/raw/{DeliveryType}/s--{DeliverySignature(publicId)}--/{EscapePath(publicId)}";
        var response = await SendAsync(
            () => new HttpRequestMessage(HttpMethod.Get, url),
            cancellationToken,
            HttpCompletionOption.ResponseHeadersRead
        );
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            response.Dispose();
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            var status = (int)response.StatusCode;
            response.Dispose();
            throw new IOException($"Cloudinary từ chối tải xuống (HTTP {status}).");
        }

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return new ResponseStream(stream, response);
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var publicId = PublicIdOf(key);
        var timestamp = Timestamp();
        var signature = SignApi(
            new SortedDictionary<string, string>(StringComparer.Ordinal)
            {
                ["invalidate"] = "true",
                ["public_id"] = publicId,
                ["timestamp"] = timestamp,
                ["type"] = DeliveryType,
            }
        );
        using var response = await SendAsync(
            () =>
                new HttpRequestMessage(
                    HttpMethod.Post,
                    $"{_apiBase}/v1_1/{_credentials.CloudName}/raw/destroy"
                )
                {
                    Content = new FormUrlEncodedContent(
                        new Dictionary<string, string>
                        {
                            ["api_key"] = _credentials.ApiKey,
                            ["timestamp"] = timestamp,
                            ["signature"] = signature,
                            ["public_id"] = publicId,
                            ["type"] = DeliveryType,
                            ["invalidate"] = "true",
                        }
                    ),
                },
            cancellationToken
        );
        // 200 {"result":"ok"|"not found"}: không còn file ⇒ coi như đã xoá (idempotent).
        if (!response.IsSuccessStatusCode)
        {
            throw new IOException($"Cloudinary từ chối xoá (HTTP {(int)response.StatusCode}).");
        }
    }

    /// <summary>Chữ ký API: <c>name=value&amp;...</c> (sắp theo tên) + secret, SHA-1 hex thường.</summary>
#pragma warning disable CA5350 // Cloudinary mặc định ký bằng SHA-1 (tài liệu "authentication signatures"); secret nằm trong chuỗi ký, không dùng để băm mật khẩu.
    public string SignApi(SortedDictionary<string, string> parameters)
    {
        var payload =
            string.Join("&", parameters.Select(p => $"{p.Key}={p.Value}")) + _credentials.ApiSecret;
        return Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(payload)));
    }

    /// <summary>8 ký tự đầu của SHA-1 base64 an toàn URL của <c>public_id + secret</c> (URL phân phối <c>authenticated</c>).</summary>
    public string DeliverySignature(string publicId)
    {
        var digest = SHA1.HashData(Encoding.UTF8.GetBytes(publicId + _credentials.ApiSecret));
        return Convert.ToBase64String(digest).Replace('+', '-').Replace('/', '_')[..8];
    }

#pragma warning restore CA5350

    private string PublicIdOf(string key)
    {
        if (key is null || !KeyRegex().IsMatch(key))
        {
            throw new ArgumentException("Khoá file không hợp lệ.", nameof(key));
        }

        return _folder + key;
    }

    private string Timestamp() =>
        _time.GetUtcNow().ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

    private static string EscapePath(string publicId) =>
        string.Join("/", publicId.Split('/').Select(Uri.EscapeDataString));

    private async Task<HttpResponseMessage> SendAsync(
        Func<HttpRequestMessage> request,
        CancellationToken cancellationToken,
        HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead
    )
    {
        try
        {
            using var message = request();
            return await _httpClients
                .CreateClient(HttpClientName)
                .SendAsync(message, completion, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            // Không đưa URL/chi tiết vào thông điệp (URL có thể chứa chữ ký).
            throw new IOException("Không kết nối được tới Cloudinary.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new IOException("Cloudinary không phản hồi kịp thời.", ex);
        }
    }

    /// <summary>Luồng đọc giữ phản hồi HTTP cho tới khi đóng.</summary>
    private sealed class ResponseStream(Stream inner, HttpResponseMessage response) : Stream
    {
        public override bool CanRead => inner.CanRead;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override void Flush() { }

        public override int Read(byte[] buffer, int offset, int count) =>
            inner.Read(buffer, offset, count);

        public override ValueTask<int> ReadAsync(
            Memory<byte> buffer,
            CancellationToken cancellationToken = default
        ) => inner.ReadAsync(buffer, cancellationToken);

        public override long Seek(long offset, SeekOrigin origin) =>
            throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
                response.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    [GeneratedRegex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex CategoryRegex();

    [GeneratedRegex(@"^\.[A-Za-z0-9]{1,10}$", RegexOptions.CultureInvariant)]
    private static partial Regex ExtensionRegex();

    [GeneratedRegex(
        @"^[a-z0-9]+(?:-[a-z0-9]+)*/[0-9a-f]{32}\.[a-z0-9]{1,10}$",
        RegexOptions.CultureInvariant
    )]
    private static partial Regex KeyRegex();
}
