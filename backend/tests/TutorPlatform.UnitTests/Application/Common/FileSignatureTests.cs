using TutorPlatform.Application.Common.Files;

namespace TutorPlatform.UnitTests.Application.Common;

public class FileSignatureTests
{
    private static readonly byte[] PdfBytes = "%PDF-1.7\n%\n"u8.ToArray();
    private static readonly byte[] PngBytes =
    [
        0x89,
        0x50,
        0x4E,
        0x47,
        0x0D,
        0x0A,
        0x1A,
        0x0A,
        0,
        0,
    ];
    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46];
    private static readonly byte[] ExeBytes = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00];

    [Fact]
    public void Detect_RecognisesPdfPngJpeg()
    {
        FileSignature.Detect(PdfBytes).ShouldBe(FileSignature.Pdf);
        FileSignature.Detect(PngBytes).ShouldBe(FileSignature.Png);
        FileSignature.Detect(JpegBytes).ShouldBe(FileSignature.Jpeg);
    }

    [Fact]
    public void Detect_UnknownOrTooShort_IsNull()
    {
        FileSignature.Detect(ExeBytes).ShouldBeNull();
        FileSignature.Detect("<html>"u8).ShouldBeNull();
        FileSignature.Detect([]).ShouldBeNull();
        FileSignature.Detect([0x89, 0x50]).ShouldBeNull();
        FileSignature.Detect("%PD"u8).ShouldBeNull();
    }

    [Theory]
    [InlineData("bang.pdf")]
    [InlineData("BANG.PDF")]
    public void DetectMatching_PdfWithPdfExtension_IsPdf(string name)
    {
        FileSignature.DetectMatching(PdfBytes, name).ShouldBe(FileSignature.Pdf);
    }

    [Theory]
    [InlineData("anh.jpg")]
    [InlineData("anh.jpeg")]
    public void DetectMatching_JpegAcceptsBothExtensions(string name)
    {
        FileSignature.DetectMatching(JpegBytes, name).ShouldBe(FileSignature.Jpeg);
    }

    [Fact]
    public void DetectMatching_ExeRenamedToPdf_IsRejected()
    {
        FileSignature.DetectMatching(ExeBytes, "bang.pdf").ShouldBeNull();
    }

    [Theory]
    [InlineData("anh.pdf")]
    [InlineData("anh.png.exe")]
    [InlineData("anh")]
    [InlineData("")]
    [InlineData(null)]
    public void DetectMatching_ExtensionNotMatchingContent_IsRejected(string? name)
    {
        FileSignature.DetectMatching(PngBytes, name).ShouldBeNull();
    }

    [Fact]
    public async Task DetectMatchingAsync_ReadsHeader_AndRewindsStream()
    {
        using var stream = new MemoryStream([.. PngBytes, .. new byte[100]]);
        stream.Position = 5;

        var kind = await FileSignature.DetectMatchingAsync(
            stream,
            "a.png",
            TestContext.Current.CancellationToken
        );

        kind.ShouldBe(FileSignature.Png);
        stream.Position.ShouldBe(0);
    }

    [Fact]
    public async Task DetectMatchingAsync_ShortStream_IsNull()
    {
        using var stream = new MemoryStream([0xFF, 0xD8]);

        var kind = await FileSignature.DetectMatchingAsync(
            stream,
            "a.jpg",
            TestContext.Current.CancellationToken
        );

        kind.ShouldBeNull();
    }
}
