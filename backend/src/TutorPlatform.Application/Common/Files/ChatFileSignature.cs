using System.IO.Compression;
using System.Text;

namespace TutorPlatform.Application.Common.Files;

/// <summary>
/// Nhận diện tệp đính kèm chat (R4) bằng nội dung, không tin <c>Content-Type</c> của client; đuôi tên tệp phải khớp loại:
/// <list type="bullet">
/// <item>ảnh JPEG/PNG/WebP/GIF, PDF — magic bytes;</item>
/// <item>DOCX/XLSX/PPTX — ZIP (<c>PK\x03\x04</c>) đọc được, có <c>[Content_Types].xml</c> và thư mục phần chính
/// (<c>word/</c>, <c>xl/</c>, <c>ppt/</c>) — chỉ đọc danh mục, không giải nén nội dung;</item>
/// <item>TXT — UTF-8 hợp lệ, không có byte NUL.</item>
/// </list>
/// SVG/HTML không được nhận (có thể chứa script).
/// </summary>
public static class ChatFileSignature
{
    private const int HeaderLength = 12;

    public static readonly FileKind WebP = new("image/webp", ".webp", [".webp"]);

    public static readonly FileKind Gif = new("image/gif", ".gif", [".gif"]);

    public static readonly FileKind Docx = new(
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".docx",
        [".docx"]
    );

    public static readonly FileKind Xlsx = new(
        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        ".xlsx",
        [".xlsx"]
    );

    public static readonly FileKind Pptx = new(
        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        ".pptx",
        [".pptx"]
    );

    public static readonly FileKind Text = new("text/plain", ".txt", [".txt"]);

    private static readonly byte[] ZipMagic = [0x50, 0x4B, 0x03, 0x04];
    private static readonly byte[] Gif87 = "GIF87a"u8.ToArray();
    private static readonly byte[] Gif89 = "GIF89a"u8.ToArray();
    private static readonly byte[] Riff = "RIFF"u8.ToArray();
    private static readonly byte[] WebPTag = "WEBP"u8.ToArray();

    private static readonly UTF8Encoding StrictUtf8 = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true
    );

    /// <summary>Loại tệp hoặc <c>null</c> nếu không được hỗ trợ/không khớp đuôi. Luồng phải seek được; trả về vị trí 0.</summary>
    public static async Task<FileKind?> DetectAsync(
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

        var extension = string.IsNullOrWhiteSpace(fileName)
            ? string.Empty
            : Path.GetExtension(fileName.Trim()).ToLowerInvariant();
        if (extension.Length == 0)
        {
            return null;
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
        var header = buffer.AsSpan(0, read);

        var kind = DetectBinary(header);
        if (kind is null && header.StartsWith(ZipMagic))
        {
            kind = DetectOfficeDocument(content, extension);
        }
        else if (kind is null && extension == Text.Extension)
        {
            kind = await IsUtf8TextAsync(content, cancellationToken) ? Text : null;
        }

        content.Position = 0;
        return kind is not null && kind.AllowedExtensions.Contains(extension) ? kind : null;
    }

    private static FileKind? DetectBinary(ReadOnlySpan<byte> header)
    {
        var known = FileSignature.Detect(header);
        if (known is not null)
        {
            return known;
        }

        if (header.StartsWith(Gif87) || header.StartsWith(Gif89))
        {
            return Gif;
        }

        return
            header.Length >= 12 && header.StartsWith(Riff) && header[8..12].SequenceEqual(WebPTag)
            ? WebP
            : null;
    }

    private static FileKind? DetectOfficeDocument(Stream content, string extension)
    {
        var (kind, folder) = extension switch
        {
            ".docx" => (Docx, "word/"),
            ".xlsx" => (Xlsx, "xl/"),
            ".pptx" => (Pptx, "ppt/"),
            _ => ((FileKind?)null, string.Empty),
        };
        if (kind is null)
        {
            return null;
        }

        try
        {
            content.Position = 0;
            using var zip = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            var hasContentTypes = false;
            var hasMainFolder = false;
            foreach (var entry in zip.Entries)
            {
                hasContentTypes |= entry.FullName == "[Content_Types].xml";
                hasMainFolder |= entry.FullName.StartsWith(folder, StringComparison.Ordinal);
            }

            return hasContentTypes && hasMainFolder ? kind : null;
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    private static async Task<bool> IsUtf8TextAsync(Stream content, CancellationToken ct)
    {
        content.Position = 0;
        using var memory = new MemoryStream();
        await content.CopyToAsync(memory, ct);
        var bytes = memory.GetBuffer().AsSpan(0, (int)memory.Length);
        if (bytes.Contains((byte)0))
        {
            return false;
        }

        try
        {
            _ = StrictUtf8.GetCharCount(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }
}
