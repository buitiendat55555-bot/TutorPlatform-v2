namespace TutorPlatform.Infrastructure.Files;

/// <summary>Cấu hình kho file cục bộ (mục <c>FileStorage</c>).</summary>
public sealed class FileStorageOptions
{
    public const string SectionName = "FileStorage";

    /// <summary>
    /// Thư mục gốc; đường dẫn tương đối tính từ content root của ứng dụng. Mặc định <c>uploads</c> (đã gitignore, nằm
    /// ngoài wwwroot nên không bị phục vụ tĩnh).
    /// </summary>
    public string RootPath { get; set; } = "uploads";
}
