namespace TutorPlatform.Infrastructure.Files;

/// <summary>Nhà cung cấp kho file (<c>Storage:Provider</c>).</summary>
public enum StorageProvider
{
    /// <summary>Thư mục <c>uploads/</c> trên đĩa (mặc định, không cần tài khoản ngoài).</summary>
    Local,

    /// <summary>Bảng <c>stored_files</c> trong PostgreSQL: bền vững trên host đĩa tạm khi chưa có Cloudinary.</summary>
    Database,

    /// <summary>Cloudinary (REST API, tệp <c>raw</c> + <c>type=authenticated</c> — không có URL công khai).</summary>
    Cloudinary,
}

/// <summary>
/// Chọn kho file (mục <c>Storage</c>). Mặc định <see cref="StorageProvider.Local"/>. Bật Cloudinary:
/// <c>Storage__Provider=Cloudinary</c> + <c>CLOUDINARY_URL=cloudinary://key:secret@cloud</c> (hoặc
/// <c>Storage__Cloudinary__Url</c>). Cấu hình sai khi đã bật ⇒ API không khởi động.
/// </summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    public StorageProvider Provider { get; set; } = StorageProvider.Local;

    public CloudinaryOptions Cloudinary { get; set; } = new();
}

/// <summary>Cấu hình Cloudinary (<c>Storage:Cloudinary</c>). <see cref="Url"/> chứa API secret — chỉ đặt qua biến môi trường.</summary>
public sealed class CloudinaryOptions
{
    /// <summary><c>cloudinary://api_key:api_secret@cloud_name</c>. Bỏ trống ⇒ đọc biến môi trường <c>CLOUDINARY_URL</c>.</summary>
    public string? Url { get; set; }

    /// <summary>Thư mục gốc trên Cloudinary (tuỳ chọn) để tách môi trường, vd. <c>prod</c>.</summary>
    public string? Folder { get; set; }

    /// <summary>Gốc API (đổi để test). Mặc định <c>https://api.cloudinary.com</c>.</summary>
    public string ApiBaseUrl { get; set; } = "https://api.cloudinary.com";

    /// <summary>Gốc CDN phân phối (đổi để test). Mặc định <c>https://res.cloudinary.com</c>.</summary>
    public string DeliveryBaseUrl { get; set; } = "https://res.cloudinary.com";

    /// <summary>Thời gian chờ mỗi yêu cầu HTTP (giây).</summary>
    public int TimeoutSeconds { get; set; } = 60;

    public override string ToString() => "CloudinaryOptions(***)";
}

/// <summary>Thông tin đăng nhập đã phân tích từ <c>cloudinary://key:secret@cloud</c>; <see cref="ToString"/> không lộ secret.</summary>
public sealed class CloudinaryCredentials
{
    private CloudinaryCredentials(string apiKey, string apiSecret, string cloudName)
    {
        ApiKey = apiKey;
        ApiSecret = apiSecret;
        CloudName = cloudName;
    }

    public string ApiKey { get; }

    public string ApiSecret { get; }

    public string CloudName { get; }

    public static bool TryParse(string? url, out CloudinaryCredentials? credentials)
    {
        credentials = null;
        if (
            string.IsNullOrWhiteSpace(url)
            || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || !uri.Scheme.Equals("cloudinary", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrEmpty(uri.Host)
            || (!string.IsNullOrEmpty(uri.AbsolutePath) && uri.AbsolutePath != "/")
        )
        {
            return false;
        }

        var info = uri.UserInfo.Split(':', 2);
        if (info.Length != 2 || info[0].Length == 0 || info[1].Length == 0)
        {
            return false;
        }

        credentials = new CloudinaryCredentials(
            Uri.UnescapeDataString(info[0]),
            Uri.UnescapeDataString(info[1]),
            uri.Host
        );
        return true;
    }

    public override string ToString() => $"cloudinary://{ApiKey}:***@{CloudName}";
}
