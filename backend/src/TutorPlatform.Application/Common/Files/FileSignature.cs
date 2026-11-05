namespace TutorPlatform.Application.Common.Files;

/// <summary>Loại file được chấp nhận: MIME chuẩn và phần mở rộng dùng khi lưu.</summary>
public sealed record FileKind(
    string ContentType,
    string Extension,
    IReadOnlyList<string> AllowedExtensions
);

/// <summary>
/// Nhận diện loại file bằng magic bytes ở đầu nội dung (không tin <c>Content-Type</c> hay đuôi tên file do client
/// gửi). Chỉ hỗ trợ PDF, PNG, JPEG — đủ cho bằng cấp (D10).
/// </summary>
public static class FileSignature
{
    /// <summary>Số byte đầu cần đọc để nhận diện.</summary>
    public const int HeaderLength = 8;

    public static readonly FileKind Pdf = new("application/pdf", ".pdf", [".pdf"]);

    public static readonly FileKind Png = new("image/png", ".png", [".png"]);

    public static readonly FileKind Jpeg = new("image/jpeg", ".jpg", [".jpg", ".jpeg"]);

    private static readonly byte[] PdfMagic = "%PDF-"u8.ToArray();
    private static readonly byte[] PngMagic = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] JpegMagic = [0xFF, 0xD8, 0xFF];

    /// <summary>Loại file theo magic bytes, hoặc <c>null</c> nếu không thuộc loại được hỗ trợ.</summary>
    public static FileKind? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith(PdfMagic))
        {
            return Pdf;
        }

        if (header.StartsWith(PngMagic))
        {
            return Png;
        }

        return header.StartsWith(JpegMagic) ? Jpeg : null;
    }

    /// <summary>
    /// Nhận diện và đối chiếu với đuôi tên file: nội dung phải là loại được hỗ trợ VÀ đuôi tên khớp loại đó (chặn file
    /// giả đuôi, vd. ảnh PNG đặt tên <c>.pdf</c>). Trả loại file hoặc <c>null</c>.
    /// </summary>
    public static FileKind? DetectMatching(ReadOnlySpan<byte> header, string? fileName)
    {
        var kind = Detect(header);
        if (kind is null || string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var extension = Path.GetExtension(fileName.Trim());
        return kind.AllowedExtensions.Contains(extension, StringComparer.OrdinalIgnoreCase)
            ? kind
            : null;
    }

    /// <summary>Đọc tối đa <see cref="HeaderLength"/> byte đầu của luồng rồi đưa vị trí về đầu (luồng phải seek được).</summary>
    public static async Task<FileKind?> DetectMatchingAsync(
        Stream content,
        string? fileName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!content.CanSeek)
        {
            throw new ArgumentException("Luồng phải hỗ trợ seek.", nameof(content));
        }

        var buffer = new byte[HeaderLength];
        content.Position = 0;
        var read = await content.ReadAtLeastAsync(
            buffer,
            HeaderLength,
            throwOnEndOfStream: false,
            cancellationToken
        );
        content.Position = 0;
        return DetectMatching(buffer.AsSpan(0, read), fileName);
    }
}
