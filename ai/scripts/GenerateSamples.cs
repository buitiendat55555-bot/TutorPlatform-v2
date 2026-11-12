#:package PdfPig@0.1.16
#:package DocumentFormat.OpenXml@3.5.1

// Sinh tài liệu mẫu cho bộ đánh giá RAG từ nguồn Markdown (tự soạn, không bản quyền):
//   ai/rag-samples/src/dao-ham-co-ban.md   -> dao-ham-co-ban.pdf   (mỗi "---trang---" là một trang)
//   ai/rag-samples/src/nguyen-tu-hoa-10.md -> nguyen-tu-hoa-10.docx (mỗi "##" là một mục Heading1)
//
// Chạy (cần .NET 10 SDK; font TrueType có tiếng Việt, ví dụ Noto Sans — giấy phép OFL):
//   dotnet run ai/scripts/GenerateSamples.cs -- <thư mục src> <thư mục ra> <đường dẫn font .ttf>
// Hướng dẫn đầy đủ: ai/rag-samples/README.md.

using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Writer;

if (args.Length < 3)
{
    Console.Error.WriteLine("Cách dùng: GenerateSamples <src> <out> <font.ttf>");
    return 1;
}

var src = args[0];
var output = args[1];
var fontBytes = File.ReadAllBytes(args[2]);
Directory.CreateDirectory(output);

WritePdf(
    Path.Combine(src, "dao-ham-co-ban.md"),
    Path.Combine(output, "dao-ham-co-ban.pdf"),
    fontBytes
);
WriteDocx(Path.Combine(src, "nguyen-tu-hoa-10.md"), Path.Combine(output, "nguyen-tu-hoa-10.docx"));
return 0;

static void WritePdf(string markdown, string path, byte[] fontBytes)
{
    var builder = new PdfDocumentBuilder();
    builder.DocumentInformation.Title = "Dao ham co ban";
    var font = builder.AddTrueTypeFont(fontBytes);
    var pages = File.ReadAllText(markdown)
        .Split(
            "---trang---",
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
        );
    foreach (var text in pages)
    {
        var page = builder.AddPage(UglyToad.PdfPig.Content.PageSize.A4);
        var y = 790.0;
        foreach (var raw in text.Replace("\r\n", "\n").Split('\n'))
        {
            var line = raw.TrimEnd();
            var size = 11;
            if (line.StartsWith("# "))
            {
                line = line[2..];
                size = 16;
            }
            else if (line.StartsWith("## "))
            {
                line = line[3..];
                size = 14;
            }
            if (line.Length == 0)
            {
                y -= 8;
                continue;
            }
            foreach (var wrapped in Wrap(line, size == 11 ? 78 : 60))
            {
                page.AddText(wrapped, size, new PdfPoint(36, y), font);
                y -= size + 5;
            }
        }
    }

    File.WriteAllBytes(path, builder.Build());
}

static IEnumerable<string> Wrap(string line, int width)
{
    var current = "";
    foreach (var word in line.Split(' '))
    {
        if (current.Length + word.Length + 1 > width && current.Length > 0)
        {
            yield return current;
            current = word;
        }
        else
        {
            current = current.Length == 0 ? word : current + " " + word;
        }
    }

    if (current.Length > 0)
        yield return current;
}

static void WriteDocx(string markdown, string path)
{
    using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
    var main = doc.AddMainDocumentPart();
    var styles = main.AddNewPart<StyleDefinitionsPart>();
    styles.Styles = new Styles(Style("Title", "Title", 36), Style("Heading1", "heading 1", 30));
    var body = new Body();
    foreach (var raw in File.ReadAllText(markdown).Replace("\r\n", "\n").Split('\n'))
    {
        var line = raw.TrimEnd();
        if (line.Length == 0)
            continue;
        if (line.StartsWith("# "))
            body.Append(Para(line[2..], "Title"));
        else if (line.StartsWith("## "))
            body.Append(Para(line[3..], "Heading1"));
        else if (line.StartsWith("- "))
            body.Append(Para("• " + line[2..], null));
        else
            body.Append(Para(line, null));
    }

    main.Document = new Document(body);
}

static Paragraph Para(string text, string? style)
{
    var p = new Paragraph();
    if (style is not null)
        p.Append(new ParagraphProperties(new ParagraphStyleId { Val = style }));
    p.Append(new Run(new Text(text) { Space = SpaceProcessingModeValues.Preserve }));
    return p;
}

static Style Style(string id, string name, int halfPoints) =>
    new(
        new StyleName { Val = name },
        new StyleRunProperties(new Bold(), new FontSize { Val = halfPoints.ToString() })
    )
    {
        Type = StyleValues.Paragraph,
        StyleId = id,
    };
