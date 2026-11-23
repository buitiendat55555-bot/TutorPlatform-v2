using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Domain.Ai;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace TutorPlatform.Infrastructure.Ai.Documents;

/// <summary>
/// Trích văn bản PDF/DOCX bằng thư viện miễn phí (PdfPig — Apache-2.0; DocumentFormat.OpenXml — MIT). Chỉ ĐỌC văn bản: không
/// thực thi macro/script, không tải tài nguyên ngoài. Chạy trên luồng thread-pool (thư viện đồng bộ). Ném lỗi thư viện được
/// quy về <see cref="ExtractionFailure.Unreadable"/>.
/// </summary>
public sealed class DocumentTextExtractor : IDocumentTextExtractor
{
    private const int ShortPrefaceChars = 100;

    public async Task<ExtractionResult> ExtractAsync(
        Stream content,
        DocumentKind kind,
        ExtractionLimits limits,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(limits);
        // Hạn 60 giây (cấu hình qua limits): kiểm token mỗi trang/phần tử + WaitAsync để chặn cả trường hợp một trang treo.
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(limits.EffectiveTimeout);
        var token = deadline.Token;
        var work = Task.Run(
            () =>
            {
                try
                {
                    return kind switch
                    {
                        DocumentKind.Pdf => ExtractPdf(content, limits, token),
                        DocumentKind.Docx => ExtractDocx(content, limits, token),
                        _ => ExtractionResult.Fail(ExtractionFailure.Unreadable),
                    };
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    return ExtractionResult.Fail(ExtractionFailure.Unreadable);
                }
                catch (Exception ex) when (IsParserFailure(ex))
                {
                    return ExtractionResult.Fail(ExtractionFailure.Unreadable);
                }
            },
            CancellationToken.None
        );
        try
        {
            var result = await work.WaitAsync(limits.EffectiveTimeout, cancellationToken);
            // Việc xong sát hạn (hoặc hạn bằng 0) có thể thắng WaitAsync: hạn đã quá thì vẫn tính là quá hạn,
            // để kết quả không phụ thuộc thứ tự lập lịch của thread pool.
            return deadline.IsCancellationRequested && !cancellationToken.IsCancellationRequested
                ? ExtractionResult.Fail(ExtractionFailure.Unreadable)
                : result;
        }
        catch (TimeoutException)
        {
            await deadline.CancelAsync();
            return ExtractionResult.Fail(ExtractionFailure.Unreadable);
        }
    }

    private static bool IsParserFailure(Exception ex) =>
        ex is not (OperationCanceledException or OutOfMemoryException or StackOverflowException);

    private static ExtractionResult ExtractPdf(
        Stream content,
        ExtractionLimits limits,
        CancellationToken cancellationToken
    )
    {
        using var buffered = ToSeekable(content);
        using var pdf = PdfDocument.Open(buffered, new ParsingOptions { UseLenientParsing = true });
        if (pdf.IsEncrypted)
        {
            return ExtractionResult.Fail(ExtractionFailure.Unreadable);
        }

        if (pdf.NumberOfPages > limits.MaxPages)
        {
            return ExtractionResult.Fail(ExtractionFailure.TooManyPages);
        }

        var pages = new List<ExtractedPage>();
        var total = 0;
        foreach (var page in pdf.GetPages())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = DocumentText.Normalize(ContentOrderTextExtractor.GetText(page));
            if (text.Length == 0)
            {
                continue;
            }

            total += text.Length;
            if (total > limits.MaxChars)
            {
                return ExtractionResult.Fail(ExtractionFailure.TooLong);
            }

            pages.Add(new ExtractedPage(page.Number, null, text));
        }

        return pages.Count == 0
            ? ExtractionResult.Fail(ExtractionFailure.NoText)
            : new ExtractionResult(pages, pdf.NumberOfPages, ExtractionFailure.None);
    }

    /// <summary>
    /// DOCX không có trang cố định: chia theo tiêu đề (<c>Heading*</c>/<c>Title</c>), mỗi mục là một "trang" đánh số 1..n (trích
    /// dẫn dạng §n). Bảng thành các dòng <c>cột | cột</c>.
    /// </summary>
    private static ExtractionResult ExtractDocx(
        Stream content,
        ExtractionLimits limits,
        CancellationToken cancellationToken
    )
    {
        using var buffered = ToSeekable(content);
        using var doc = WordprocessingDocument.Open(buffered, isEditable: false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return ExtractionResult.Fail(ExtractionFailure.Unreadable);
        }

        var sections = new List<(string? Heading, StringBuilder Text)>();
        var current = (Heading: (string?)null, Text: new StringBuilder());
        var total = 0;

        void Flush()
        {
            if (current.Text.ToString().Trim().Length > 0)
            {
                sections.Add(current);
            }
        }

        foreach (var element in body.ChildElements)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (element is Paragraph paragraph)
            {
                var text = paragraph.InnerText?.Trim() ?? string.Empty;
                if (text.Length == 0)
                {
                    continue;
                }

                if (IsHeading(paragraph))
                {
                    if (current.Heading is null && current.Text.Length < ShortPrefaceChars)
                    {
                        // Lời tựa ngắn (thường là tiêu đề tài liệu) gộp vào mục đầu, không chiếm một số mục riêng.
                        current = (text, current.Text);
                    }
                    else
                    {
                        Flush();
                        current = (text, new StringBuilder());
                    }
                }

                current.Text.Append(text).Append("\n\n");
                total += text.Length;
            }
            else if (element is Table table)
            {
                foreach (var row in table.Elements<TableRow>())
                {
                    var cells = row.Elements<TableCell>().Select(c => c.InnerText.Trim());
                    var line = string.Join(" | ", cells);
                    current.Text.Append(line).Append('\n');
                    total += line.Length;
                }

                current.Text.Append('\n');
            }

            if (total > limits.MaxChars)
            {
                return ExtractionResult.Fail(ExtractionFailure.TooLong);
            }
        }

        Flush();
        if (sections.Count > limits.MaxPages)
        {
            return ExtractionResult.Fail(ExtractionFailure.TooManyPages);
        }

        var pages = new List<ExtractedPage>();
        for (var i = 0; i < sections.Count; i++)
        {
            var text = DocumentText.Normalize(sections[i].Text.ToString());
            if (text.Length > 0)
            {
                pages.Add(new ExtractedPage(i + 1, sections[i].Heading, text));
            }
        }

        return pages.Count == 0
            ? ExtractionResult.Fail(ExtractionFailure.NoText)
            : new ExtractionResult(pages, pages.Count, ExtractionFailure.None);
    }

    private static bool IsHeading(Paragraph paragraph)
    {
        var style = paragraph.ParagraphProperties?.ParagraphStyleId?.Val?.Value;
        return style is not null
            && (
                style.StartsWith("Heading", StringComparison.OrdinalIgnoreCase)
                || style.StartsWith("Tiêu", StringComparison.OrdinalIgnoreCase)
            );
    }

    private static Stream ToSeekable(Stream content)
    {
        if (content.CanSeek)
        {
            content.Position = 0;
            return new NonClosingStream(content);
        }

        var memory = new MemoryStream();
        content.CopyTo(memory);
        memory.Position = 0;
        return memory;
    }

    /// <summary>Bọc luồng để thư viện không đóng luồng của bên gọi.</summary>
    private sealed class NonClosingStream(Stream inner) : Stream
    {
        public override bool CanRead => inner.CanRead;

        public override bool CanSeek => inner.CanSeek;

        public override bool CanWrite => false;

        public override long Length => inner.Length;

        public override long Position
        {
            get => inner.Position;
            set => inner.Position = value;
        }

        public override void Flush() { }

        public override int Read(byte[] buffer, int offset, int count) =>
            inner.Read(buffer, offset, count);

        public override long Seek(long offset, SeekOrigin origin) => inner.Seek(offset, origin);

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            throw new NotSupportedException();

        protected override void Dispose(bool disposing) => base.Dispose(disposing);
    }
}
