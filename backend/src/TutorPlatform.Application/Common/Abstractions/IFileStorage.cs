namespace TutorPlatform.Application.Common.Abstractions;

/// <summary>
/// Kho file riêng tư (dev: thư mục <c>uploads/</c> ngoài wwwroot; giai đoạn 8: Cloudinary). Không phục vụ tĩnh — file
/// chỉ được đọc qua endpoint có phân quyền. Khoá file do kho sinh (<c>{category}/{guid}{ext}</c>), không dùng tên
/// người dùng gửi lên.
/// </summary>
public interface IFileStorage
{
    /// <summary>
    /// Lưu nội dung, trả khoá file. <paramref name="category"/>: chữ thường/số/gạch ngang (vd. <c>certificates</c>);
    /// <paramref name="extension"/>: phần mở rộng đã kiểm tra (vd. <c>.pdf</c>).
    /// </summary>
    Task<string> SaveAsync(
        string category,
        Stream content,
        string extension,
        CancellationToken cancellationToken = default
    );

    /// <summary>Mở luồng đọc; <c>null</c> nếu không có file. Khoá sai định dạng ném <see cref="ArgumentException"/>.</summary>
    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Xoá file (không lỗi nếu đã không còn). Khoá sai định dạng ném <see cref="ArgumentException"/>.</summary>
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}
