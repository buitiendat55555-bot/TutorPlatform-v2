using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Files;
using TutorPlatform.Application.Tutors.Certificates;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Application.Tutors;

public class CertificateHandlerTests
{
    private static readonly byte[] PdfBytes = [.. "%PDF-1.7\n"u8, .. new byte[100]];

    private readonly TutorTestContext _ctx = new();
    private readonly IFileStorage _storage = Substitute.For<IFileStorage>();
    private readonly FakeTimeProvider _time = new(
        new DateTimeOffset(2026, 11, 4, 1, 0, 0, TimeSpan.Zero)
    );

    public CertificateHandlerTests()
    {
        _storage
            .SaveAsync(
                Arg.Any<string>(),
                Arg.Any<Stream>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(ci => $"{ci.ArgAt<string>(0)}/{Guid.NewGuid():N}{ci.ArgAt<string>(2)}");
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private UploadTutorCertificateCommandHandler UploadHandler() =>
        new(
            _ctx.Repository,
            _ctx.Db,
            _storage,
            _ctx.CurrentUser,
            _time,
            NullLogger<UploadTutorCertificateCommandHandler>.Instance
        );

    private static UploadTutorCertificateCommand Upload(
        byte[] content,
        string fileName = "bang.pdf",
        long? length = null
    ) => new("Bằng cử nhân", new MemoryStream(content), fileName, length ?? content.Length);

    [Fact]
    public async Task Upload_ValidPdf_StoresFileAndCertificate()
    {
        var profile = _ctx.AddOwnProfile(TutorStatus.Rejected);

        var result = await UploadHandler().Handle(Upload(PdfBytes, "C:\\fakepath\\bang.PDF"), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ContentType.ShouldBe("application/pdf");
        result.Value.FileName.ShouldBe("bang.PDF");
        result.Value.SizeBytes.ShouldBe(PdfBytes.Length);
        result.Value.UploadedAt.ShouldBe(_time.GetUtcNow());
        profile.Certificates.ShouldHaveSingleItem().StorageKey.ShouldStartWith("certificates/");
        profile.Status.ShouldBe(TutorStatus.Pending);
        await _storage
            .Received(1)
            .SaveAsync("certificates", Arg.Any<Stream>(), ".pdf", Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00 }, "virus.pdf")]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "anh.pdf")]
    public async Task Upload_ContentNotMatchingAllowedType_ReturnsInvalidType(
        byte[] content,
        string name
    )
    {
        _ctx.AddOwnProfile();

        var result = await UploadHandler().Handle(Upload(content, name), Ct);

        result.Error!.Code.ShouldBe("file.invalid_type");
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default!, Ct);
    }

    [Fact]
    public async Task Upload_TooLarge_ReturnsTooLarge()
    {
        _ctx.AddOwnProfile();

        var result = await UploadHandler()
            .Handle(Upload(PdfBytes, length: TutorCertificate.MaxFileSizeBytes + 1), Ct);

        result.Error!.Code.ShouldBe("file.too_large");
    }

    [Fact]
    public async Task Upload_Empty_ReturnsEmpty()
    {
        _ctx.AddOwnProfile();

        var result = await UploadHandler().Handle(Upload([], length: 0), Ct);

        result.Error!.Code.ShouldBe("file.empty");
    }

    [Fact]
    public async Task Upload_MissingFile_ReturnsRequired()
    {
        var result = await UploadHandler()
            .Handle(new UploadTutorCertificateCommand("Bằng", null, null, 0), Ct);

        result.Error!.Code.ShouldBe("file.required");
    }

    [Fact]
    public async Task Upload_NoProfile_ReturnsProfileNotFound()
    {
        var result = await UploadHandler().Handle(Upload(PdfBytes), Ct);

        result.Error!.Code.ShouldBe("tutor.profile_not_found");
    }

    [Fact]
    public async Task Upload_AlreadyTen_ReturnsTooMany_WithoutSavingFile()
    {
        var profile = _ctx.AddOwnProfile();
        for (var i = 0; i < TutorProfile.MaxCertificates; i++)
        {
            profile.AddCertificate(
                $"B{i}",
                $"certificates/{Guid.NewGuid():N}.pdf",
                "a.pdf",
                "application/pdf",
                10,
                _time.GetUtcNow()
            );
        }

        var result = await UploadHandler().Handle(Upload(PdfBytes), Ct);

        result.Error!.Code.ShouldBe("tutor.too_many_certificates");
        await _storage.DidNotReceiveWithAnyArgs().SaveAsync(default!, default!, default!, Ct);
    }

    [Fact]
    public async Task Upload_SaveChangesFails_DeletesStoredFile_AndRethrows()
    {
        _ctx.AddOwnProfile();
        _ctx.Db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("db down"));

        await Should.ThrowAsync<InvalidOperationException>(async () =>
            await UploadHandler().Handle(Upload(PdfBytes), Ct)
        );

        await _storage
            .Received(1)
            .DeleteAsync(
                Arg.Is<string>(k => k.StartsWith("certificates/", StringComparison.Ordinal)),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Upload_NonSeekableStream_IsBuffered()
    {
        _ctx.AddOwnProfile();
        await using var nonSeekable = new NonSeekableStream(PdfBytes);

        var result = await UploadHandler()
            .Handle(
                new UploadTutorCertificateCommand("Bằng", nonSeekable, "a.pdf", PdfBytes.Length),
                Ct
            );

        result.IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData("../../etc/passwd.pdf", "passwd.pdf")]
    [InlineData("a\"b.pdf", "ab.pdf")]
    [InlineData(".pdf", "certificate.pdf")]
    [InlineData(@"..\..\windows\win.ini.pdf", "win.ini.pdf")]
    [InlineData(@"C:\fakepath\Bằng cử nhân.pdf", "Bằng cử nhân.pdf")]
    [InlineData("/etc/../bang.pdf", "bang.pdf")]
    [InlineData("bang\r\nSet-Cookie: x=1.pdf", "bangSet-Cookie: x=1.pdf")]
    [InlineData("a\0b\tc.pdf", "abc.pdf")]
    [InlineData("  ../  ", "certificate.pdf")]
    public void SafeFileName_StripsPathAndUnsafeChars(string input, string expected) =>
        UploadTutorCertificateCommandHandler
            .SafeFileName(input, FileSignature.Pdf)
            .ShouldBe(expected);

    [Theory]
    [InlineData("..")]
    [InlineData("../..")]
    [InlineData("...")]
    public void SafeFileName_DotsOnly_FallsBackToDefaultName(string input) =>
        UploadTutorCertificateCommandHandler
            .SafeFileName(input, FileSignature.Pdf)
            .ShouldBe("certificate.pdf");

    [Fact]
    public void SafeFileName_LongName_IsTruncatedTo255_KeepingExtension()
    {
        var name = UploadTutorCertificateCommandHandler.SafeFileName(
            new string('ắ', 400) + ".pdf",
            FileSignature.Pdf
        );

        name.Length.ShouldBe(TutorCertificate.FileNameMaxLength);
        name.ShouldEndWith(".pdf");
    }

    [Fact]
    public void SafeFileName_ExtensionLongerThanLimit_DoesNotThrow_AndFitsLimit()
    {
        // Tên do client gửi: "a." + 300 ký tự → phần "đuôi" dài hơn giới hạn 255.
        var name = UploadTutorCertificateCommandHandler.SafeFileName(
            "a." + new string('x', 300),
            FileSignature.Pdf
        );

        name.Length.ShouldBeLessThanOrEqualTo(TutorCertificate.FileNameMaxLength);
    }

    [Fact]
    public void UploadValidator_TitleRequired() =>
        new UploadTutorCertificateCommandValidator()
            .Validate(new UploadTutorCertificateCommand(" ", null, null, 0))
            .IsValid.ShouldBeFalse();

    [Fact]
    public async Task Delete_OwnCertificate_RemovesAndDeletesFile()
    {
        var profile = _ctx.AddOwnProfile();
        var cert = profile.AddCertificate(
            "B",
            "certificates/" + new string('a', 32) + ".pdf",
            "a.pdf",
            "application/pdf",
            10,
            _time.GetUtcNow()
        );

        var result = await DeleteHandler().Handle(new DeleteTutorCertificateCommand(cert.Id), Ct);

        result.IsSuccess.ShouldBeTrue();
        profile.Certificates.ShouldBeEmpty();
        await _storage.Received(1).DeleteAsync(cert.StorageKey, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_OtherTutorsCertificate_ReturnsNotFound()
    {
        _ctx.AddOwnProfile();
        var other = _ctx.AddProfile(Guid.CreateVersion7());
        var cert = other.AddCertificate(
            "B",
            "certificates/" + new string('b', 32) + ".pdf",
            "a.pdf",
            "application/pdf",
            10,
            _time.GetUtcNow()
        );

        var result = await DeleteHandler().Handle(new DeleteTutorCertificateCommand(cert.Id), Ct);

        result.Error!.Code.ShouldBe("tutor.certificate_not_found");
        other.Certificates.ShouldHaveSingleItem();
        await _storage.DidNotReceiveWithAnyArgs().DeleteAsync(default!, Ct);
    }

    [Fact]
    public async Task Delete_FileDeleteFails_StillSucceeds()
    {
        var profile = _ctx.AddOwnProfile();
        var cert = profile.AddCertificate(
            "B",
            "certificates/" + new string('c', 32) + ".pdf",
            "a.pdf",
            "application/pdf",
            10,
            _time.GetUtcNow()
        );
        _storage
            .DeleteAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new IOException("locked"));

        var result = await DeleteHandler().Handle(new DeleteTutorCertificateCommand(cert.Id), Ct);

        result.IsSuccess.ShouldBeTrue();
    }

    private DeleteTutorCertificateCommandHandler DeleteHandler() =>
        new(
            _ctx.Repository,
            _ctx.Db,
            _storage,
            _ctx.CurrentUser,
            NullLogger<DeleteTutorCertificateCommandHandler>.Instance
        );

    [Fact]
    public async Task DownloadMine_OtherTutorsCertificate_ReturnsNotFound()
    {
        _ctx.AddOwnProfile();
        var other = _ctx.AddProfile(Guid.CreateVersion7());
        var cert = other.AddCertificate(
            "B",
            "certificates/" + new string('d', 32) + ".pdf",
            "a.pdf",
            "application/pdf",
            10,
            _time.GetUtcNow()
        );

        var result = await new GetMyCertificateFileQueryHandler(
            _ctx.Db,
            _ctx.Executor,
            _storage,
            _ctx.CurrentUser
        ).Handle(new GetMyCertificateFileQuery(cert.Id), Ct);

        result.Error!.Code.ShouldBe("tutor.certificate_not_found");
        await _storage.DidNotReceiveWithAnyArgs().OpenReadAsync(default!, Ct);
    }

    [Fact]
    public async Task DownloadMine_Own_ReturnsStreamWithStoredType()
    {
        var profile = _ctx.AddOwnProfile();
        var cert = profile.AddCertificate(
            "B",
            "certificates/" + new string('e', 32) + ".png",
            "anh.png",
            "image/png",
            10,
            _time.GetUtcNow()
        );
        _storage
            .OpenReadAsync(cert.StorageKey, Arg.Any<CancellationToken>())
            .Returns(new MemoryStream([1, 2]));

        var result = await new GetMyCertificateFileQueryHandler(
            _ctx.Db,
            _ctx.Executor,
            _storage,
            _ctx.CurrentUser
        ).Handle(new GetMyCertificateFileQuery(cert.Id), Ct);

        result.Value.ContentType.ShouldBe("image/png");
        result.Value.FileName.ShouldBe("anh.png");
        await result.Value.Content.DisposeAsync();
    }

    [Fact]
    public async Task AdminDownload_CertificateOfDifferentProfile_ReturnsNotFound()
    {
        var a = _ctx.AddProfile(Guid.CreateVersion7());
        var b = _ctx.AddProfile(Guid.CreateVersion7());
        var cert = b.AddCertificate(
            "B",
            "certificates/" + new string('f', 32) + ".pdf",
            "a.pdf",
            "application/pdf",
            10,
            _time.GetUtcNow()
        );

        var result = await new GetTutorCertificateFileQueryHandler(
            _ctx.Db,
            _ctx.Executor,
            _storage
        ).Handle(new GetTutorCertificateFileQuery(a.Id, cert.Id), Ct);

        result.Error!.Code.ShouldBe("tutor.certificate_not_found");
    }

    [Fact]
    public async Task AdminDownload_FileMissingOnDisk_ReturnsFileNotFound()
    {
        var a = _ctx.AddProfile(Guid.CreateVersion7());
        var cert = a.AddCertificate(
            "B",
            "certificates/" + new string('0', 32) + ".pdf",
            "a.pdf",
            "application/pdf",
            10,
            _time.GetUtcNow()
        );

        var result = await new GetTutorCertificateFileQueryHandler(
            _ctx.Db,
            _ctx.Executor,
            _storage
        ).Handle(new GetTutorCertificateFileQuery(a.Id, cert.Id), Ct);

        result.Error!.Code.ShouldBe("file.not_found");
    }

    private sealed class NonSeekableStream(byte[] data) : MemoryStream(data)
    {
        public override bool CanSeek => false;
    }
}
