using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Tutors;

/// <summary>
/// Bằng cấp/chứng chỉ gia sư tải lên để admin xác minh. File lưu ở kho riêng (<see cref="StorageKey"/>, tên GUID),
/// không công khai URL — chỉ tải qua endpoint có phân quyền. Thuộc aggregate <see cref="TutorProfile"/>.
/// </summary>
public sealed class TutorCertificate : Entity
{
    public const int TitleMaxLength = 200;
    public const int StorageKeyMaxLength = 200;
    public const int FileNameMaxLength = 255;
    public const int ContentTypeMaxLength = 100;

    /// <summary>Dung lượng tối đa mỗi file (5 MB).</summary>
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private TutorCertificate() { }

    internal TutorCertificate(
        Guid tutorProfileId,
        string title,
        string storageKey,
        string fileName,
        string contentType,
        long sizeBytes,
        DateTimeOffset uploadedAt
    )
    {
        TutorProfileId = tutorProfileId;
        Title = title;
        StorageKey = storageKey;
        FileName = fileName;
        ContentType = contentType;
        SizeBytes = sizeBytes;
        UploadedAt = uploadedAt;
    }

    public Guid TutorProfileId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    /// <summary>Khoá file trong kho lưu trữ (<c>IFileStorage</c>), không phải đường dẫn công khai.</summary>
    public string StorageKey { get; private set; } = string.Empty;

    /// <summary>Tên file gốc người dùng tải lên (chỉ để hiển thị/tải về).</summary>
    public string FileName { get; private set; } = string.Empty;

    public string ContentType { get; private set; } = string.Empty;

    public long SizeBytes { get; private set; }

    public DateTimeOffset UploadedAt { get; private set; }
}
