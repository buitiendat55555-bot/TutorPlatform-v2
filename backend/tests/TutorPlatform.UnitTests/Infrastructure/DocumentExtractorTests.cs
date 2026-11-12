using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Ai.Documents;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Trích văn bản PDF (PdfPig) và DOCX (OpenXml): số trang/mục, giới hạn, tệp hỏng, không chữ.</summary>
public class DocumentExtractorTests
{
    private static readonly ExtractionLimits Limits = new(100, 200_000);
    private readonly DocumentTextExtractor _extractor = new();

    public static byte[] BuildPdf(params string[] pages)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        foreach (var text in pages)
        {
            var page = builder.AddPage(UglyToad.PdfPig.Content.PageSize.A4);
            var y = 780.0;
            foreach (var line in text.Split('\n'))
            {
                page.AddText(line, 11, new PdfPoint(30, y), font);
                y -= 16;
            }
        }

        return builder.Build();
    }

    public static byte[] BuildDocx(params (string? Heading, string Text)[] sections) =>
        BuildDocx(true, sections);

    public static byte[] BuildDocx(
        bool includeTable,
        params (string? Heading, string Text)[] sections
    )
    {
        using var ms = new MemoryStream();
        using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document))
        {
            var main = doc.AddMainDocumentPart();
            var body = new Body();
            foreach (var (heading, text) in sections)
            {
                if (heading is not null)
                {
                    body.Append(
                        new Paragraph(
                            new ParagraphProperties(new ParagraphStyleId { Val = "Heading1" }),
                            new Run(new Text(heading))
                        )
                    );
                }

                body.Append(new Paragraph(new Run(new Text(text))));
            }

            if (includeTable)
            {
                body.Append(
                    new Table(
                        new TableRow(
                            new TableCell(new Paragraph(new Run(new Text("Nguyên tố")))),
                            new TableCell(new Paragraph(new Run(new Text("Số hiệu"))))
                        ),
                        new TableRow(
                            new TableCell(new Paragraph(new Run(new Text("Hiđro")))),
                            new TableCell(new Paragraph(new Run(new Text("1"))))
                        )
                    )
                );
            }

            main.Document = new Document(body);
        }

        return ms.ToArray();
    }

    [Fact]
    public async Task Pdf_ExtractsTextPerPage_WithPageNumbers()
    {
        var bytes = BuildPdf(
            "Derivative of x squared is two x.\nThis is the first page.",
            "Second page talks about limits."
        );
        await using var stream = new MemoryStream(bytes);

        var result = await _extractor.ExtractAsync(
            stream,
            DocumentKind.Pdf,
            Limits,
            TestContext.Current.CancellationToken
        );

        result.Failure.ShouldBe(ExtractionFailure.None);
        result.PageCount.ShouldBe(2);
        result.Pages.Select(p => p.Number).ShouldBe([1, 2]);
        result.Pages[0].Text.ShouldContain("Derivative of x squared");
        result.Pages[1].Text.ShouldContain("limits");
    }

    [Fact]
    public async Task Pdf_WithoutText_IsNoText()
    {
        await using var stream = new MemoryStream(BuildPdf(string.Empty));

        var result = await _extractor.ExtractAsync(
            stream,
            DocumentKind.Pdf,
            Limits,
            TestContext.Current.CancellationToken
        );

        result.Failure.ShouldBe(ExtractionFailure.NoText);
    }

    [Fact]
    public async Task Pdf_TooManyPages_AndTooLong_AreRejected()
    {
        await using var many = new MemoryStream(
            BuildPdf("a page of text", "another page", "third")
        );
        await using var long1 = new MemoryStream(BuildPdf(new string('x', 50) + " text here"));

        (
            await _extractor.ExtractAsync(
                many,
                DocumentKind.Pdf,
                new ExtractionLimits(2, 1000),
                TestContext.Current.CancellationToken
            )
        ).Failure.ShouldBe(ExtractionFailure.TooManyPages);
        (
            await _extractor.ExtractAsync(
                long1,
                DocumentKind.Pdf,
                new ExtractionLimits(10, 20),
                TestContext.Current.CancellationToken
            )
        ).Failure.ShouldBe(ExtractionFailure.TooLong);
    }

    [Fact]
    public async Task Pdf_ExceedingExtractionTimeout_IsUnreadable_NotHanging()
    {
        await using var stream = new MemoryStream(BuildPdf("a page of text"));

        var result = await _extractor
            .ExtractAsync(
                stream,
                DocumentKind.Pdf,
                new ExtractionLimits(100, 200_000, TimeSpan.Zero),
                TestContext.Current.CancellationToken
            )
            .WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        result.Failure.ShouldBe(ExtractionFailure.Unreadable);
    }

    [Fact]
    public async Task Pdf_Garbage_IsUnreadable_NotAnException()
    {
        await using var stream = new MemoryStream("%PDF-1.4 this is not a pdf at all"u8.ToArray());

        var result = await _extractor.ExtractAsync(
            stream,
            DocumentKind.Pdf,
            Limits,
            TestContext.Current.CancellationToken
        );

        result.Failure.ShouldBe(ExtractionFailure.Unreadable);
    }

    [Fact]
    public async Task Docx_SplitsByHeading_KeepsVietnamese_AndRendersTables()
    {
        var bytes = BuildDocx(
            (null, "Hoá học 10"),
            ("Cấu tạo nguyên tử", "Nguyên tử gồm hạt nhân và vỏ electron."),
            ("Bảng tuần hoàn", "Các nguyên tố được sắp xếp theo số hiệu nguyên tử.")
        );
        await using var stream = new MemoryStream(bytes);

        var result = await _extractor.ExtractAsync(
            stream,
            DocumentKind.Docx,
            Limits,
            TestContext.Current.CancellationToken
        );

        result.Failure.ShouldBe(ExtractionFailure.None);
        result.Pages.Count.ShouldBe(2);
        result.Pages[0].Number.ShouldBe(1);
        result.Pages[0].Section.ShouldBe("Cấu tạo nguyên tử");
        result.Pages[0].Text.ShouldContain("Hoá học 10");
        result.Pages[0].Text.ShouldContain("hạt nhân và vỏ electron");
        result.Pages[1].Text.ShouldContain("Nguyên tố | Số hiệu");
        result.Pages[1].Text.ShouldContain("Hiđro | 1");
    }

    [Fact]
    public async Task Docx_Empty_IsNoText_AndBroken_IsUnreadable()
    {
        await using var empty = new MemoryStream(BuildDocx(false));
        await using var broken = new MemoryStream("PK\u0003\u0004 không phải docx"u8.ToArray());

        (
            await _extractor.ExtractAsync(
                empty,
                DocumentKind.Docx,
                Limits,
                TestContext.Current.CancellationToken
            )
        ).Failure.ShouldBe(ExtractionFailure.NoText);
        (
            await _extractor.ExtractAsync(
                broken,
                DocumentKind.Docx,
                Limits,
                TestContext.Current.CancellationToken
            )
        ).Failure.ShouldBe(ExtractionFailure.Unreadable);
    }
}
