using System.IO.Compression;
using System.Text;
using TutorPlatform.Application.Common.Files;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Documents;

/// <summary>Loại tài liệu nhận diện được bằng nội dung.</summary>
/// <param name="Kind">Loại lưu trong CSDL (<c>.md</c>/<c>.txt</c> là <see cref="DocumentKind.Note"/>).</param>
/// <param name="IsText">Tệp văn bản thuần (đọc thẳng thành ghi chú, không lưu file).</param>
public sealed record DocumentFileKind(
    DocumentKind Kind,
    string ContentType,
    string Extension,
    bool IsText
);

/// <summary>
/// Nhận diện tài liệu học bằng nội dung (không tin <c>Content-Type</c> hay đuôi tên): PDF (<c>%PDF-</c>), DOCX (ZIP có
/// <c>[Content_Types].xml</c> + <c>word/document.xml</c>, qua <see cref="ZipBombGuard"/>, không chứa macro), MD/TXT (UTF-8
/// hợp lệ, không byte NUL). Đuôi tên phải khớp loại. Luồng phải seek được; trả về vị trí 0.
/// </summary>
public static class DocumentSignature
{
    public static readonly DocumentFileKind Pdf = new(
        DocumentKind.Pdf,
        "application/pdf",
        ".pdf",
        false
    );

    public static readonly DocumentFileKind Docx = new(
        DocumentKind.Docx,
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        ".docx",
        false
    );

    public static readonly DocumentFileKind Markdown = new(
        DocumentKind.Note,
        "text/markdown",
        ".md",
        true
    );

    public static readonly DocumentFileKind Text = new(
        DocumentKind.Note,
        "text/plain",
        ".txt",
        true
    );

    private static readonly byte[] ZipMagic = [0x50, 0x4B, 0x03, 0x04];

    private static readonly UTF8Encoding StrictUtf8 = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true
    );

    public static async Task<DocumentFileKind?> DetectAsync(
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

        var buffer = new byte[8];
        content.Position = 0;
        var read = await content.ReadAtLeastAsync(
            buffer,
            buffer.Length,
            throwOnEndOfStream: false,
            cancellationToken
        );
        content.Position = 0;
        var header = buffer.AsSpan(0, read);

        DocumentFileKind? kind;
        if (FileSignature.Detect(header) == FileSignature.Pdf)
        {
            kind = extension == ".pdf" ? Pdf : null;
        }
        else if (header.StartsWith(ZipMagic))
        {
            kind = extension == ".docx" && IsSafeDocx(content) ? Docx : null;
        }
        else if (extension is ".md" or ".markdown" or ".txt")
        {
            if (await IsUtf8TextAsync(content, cancellationToken))
            {
                kind = extension == ".txt" ? Text : Markdown;
            }
            else
            {
                kind = null;
            }
        }
        else
        {
            kind = null;
        }

        content.Position = 0;
        return kind;
    }

    private static bool IsSafeDocx(Stream content)
    {
        content.Position = 0;
        if (!ZipBombGuard.IsSafe(content))
        {
            return false;
        }

        try
        {
            content.Position = 0;
            using var zip = new ZipArchive(content, ZipArchiveMode.Read, leaveOpen: true);
            var hasContentTypes = false;
            var hasDocument = false;
            foreach (var entry in zip.Entries)
            {
                hasContentTypes |= entry.FullName == "[Content_Types].xml";
                hasDocument |= entry.FullName == "word/document.xml";
                // Tệp có macro (vbaProject.bin) không được nhận: dù không thực thi, không có lý do để chứa trong tài liệu học.
                if (
                    entry.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)
                    || entry.FullName.StartsWith("word/embeddings/", StringComparison.Ordinal)
                    || entry.FullName.StartsWith("word/activeX/", StringComparison.Ordinal)
                )
                {
                    return false;
                }
            }

            return hasContentTypes && hasDocument && !HasMacroContentType(zip);
        }
        catch (InvalidDataException)
        {
            return false;
        }
        finally
        {
            content.Position = 0;
        }
    }

    private static bool HasMacroContentType(ZipArchive zip)
    {
        var entry = zip.GetEntry("[Content_Types].xml");
        if (entry is null)
        {
            return false;
        }

        using var reader = new StreamReader(entry.Open(), Encoding.UTF8);
        var xml = reader.ReadToEnd();
        return xml.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase)
            || xml.Contains("vbaProject", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Đọc toàn bộ tệp văn bản (đã xác nhận UTF-8) thành chuỗi, bỏ BOM.</summary>
    public static async Task<string> ReadTextAsync(Stream content, CancellationToken ct)
    {
        content.Position = 0;
        using var memory = new MemoryStream();
        await content.CopyToAsync(memory, ct);
        content.Position = 0;
        var text = StrictUtf8.GetString(memory.GetBuffer(), 0, (int)memory.Length);
        return text.TrimStart('﻿');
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

/// <summary>
/// Chặn zip bomb trước khi giải nén (DOCX là ZIP): tối đa 500 mục, tổng giải nén ≤ 50 MB, tỉ lệ nén tổng ≤ 100 (áp dụng khi
/// tổng giải nén &gt; 1 MB). Chỉ đọc danh mục (không giải nén); .NET giới hạn luồng đọc từng mục theo kích thước khai báo.
/// </summary>
public static class ZipBombGuard
{
    public const int MaxEntries = 500;
    public const long MaxUncompressedBytes = 50L * 1024 * 1024;
    public const int MaxRatio = 100;
    private const long RatioFloorBytes = 1024 * 1024;

    public static bool IsSafe(Stream zipStream)
    {
        ArgumentNullException.ThrowIfNull(zipStream);
        try
        {
            using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);
            if (zip.Entries.Count > MaxEntries)
            {
                return false;
            }

            long uncompressed = 0;
            long compressed = 0;
            foreach (var entry in zip.Entries)
            {
                // Tên mục chứa ".." hay đường dẫn tuyệt đối: không bao giờ giải nén ra đĩa, nhưng vẫn coi là không an toàn.
                if (
                    entry.FullName.Contains("../", StringComparison.Ordinal)
                    || entry.FullName.StartsWith('/')
                    || entry.FullName.Contains('\\', StringComparison.Ordinal)
                )
                {
                    return false;
                }

                uncompressed += entry.Length;
                compressed += entry.CompressedLength;
                if (uncompressed > MaxUncompressedBytes)
                {
                    return false;
                }
            }

            return uncompressed <= RatioFloorBytes
                || uncompressed <= Math.Max(1, compressed) * MaxRatio;
        }
        catch (InvalidDataException)
        {
            return false;
        }
        finally
        {
            zipStream.Position = 0;
        }
    }
}
