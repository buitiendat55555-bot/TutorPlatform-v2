using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NSubstitute;
using TutorPlatform.Infrastructure.Files;

namespace TutorPlatform.UnitTests.Infrastructure;

public sealed class LocalFileStorageTests : IDisposable
{
    private readonly string _contentRoot = Path.Combine(
        Path.GetTempPath(),
        "tutorplatform-tests",
        Guid.NewGuid().ToString("N")
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private LocalFileStorage CreateStorage(string rootPath = "uploads")
    {
        var environment = Substitute.For<IHostEnvironment>();
        environment.ContentRootPath.Returns(_contentRoot);
        return new LocalFileStorage(
            Options.Create(new FileStorageOptions { RootPath = rootPath }),
            environment
        );
    }

    [Fact]
    public void RelativeRoot_IsResolvedAgainstContentRoot()
    {
        CreateStorage().RootPath.ShouldBe(Path.GetFullPath(Path.Combine(_contentRoot, "uploads")));
    }

    [Fact]
    public async Task Save_Open_Delete_RoundTrips()
    {
        var storage = CreateStorage();
        byte[] content = [1, 2, 3, 4, 5];

        var key = await storage.SaveAsync("certificates", new MemoryStream(content), ".PDF", Ct);

        key.ShouldMatch("^certificates/[0-9a-f]{32}\\.pdf$");
        File.Exists(Path.Combine(storage.RootPath, key)).ShouldBeTrue();
        Directory
            .GetFiles(Path.Combine(storage.RootPath, "certificates"))
            .ShouldHaveSingleItem()
            .ShouldNotEndWith(".tmp");

        await using (var stream = await storage.OpenReadAsync(key, Ct))
        {
            using var copy = new MemoryStream();
            await stream.ShouldNotBeNull().CopyToAsync(copy, Ct);
            copy.ToArray().ShouldBe(content);
        }

        await storage.DeleteAsync(key, Ct);
        (await storage.OpenReadAsync(key, Ct)).ShouldBeNull();
        // Xoá lần hai không lỗi.
        await storage.DeleteAsync(key, Ct);
    }

    [Fact]
    public async Task Save_TwoFiles_GetDistinctKeys()
    {
        var storage = CreateStorage();

        var first = await storage.SaveAsync("certificates", new MemoryStream([1]), ".png", Ct);
        var second = await storage.SaveAsync("certificates", new MemoryStream([1]), ".png", Ct);

        first.ShouldNotBe(second);
    }

    [Fact]
    public async Task OpenRead_MissingFile_ReturnsNull()
    {
        var stream = await CreateStorage()
            .OpenReadAsync($"certificates/{Guid.NewGuid():N}.pdf", Ct);

        stream.ShouldBeNull();
    }

    [Theory]
    [InlineData("../secret.pdf")]
    [InlineData("certificates/../../appsettings.json")]
    [InlineData("certificates/..\\..\\x.pdf")]
    [InlineData("/etc/passwd")]
    [InlineData("C:\\Windows\\win.ini")]
    [InlineData("certificates/abc.pdf")]
    [InlineData("Certificates/0123456789abcdef0123456789abcdef.pdf")]
    [InlineData("certificates/0123456789abcdef0123456789abcdef.pdf/../x")]
    [InlineData("")]
    public async Task InvalidKey_IsRejected_ForReadAndDelete(string key)
    {
        var storage = CreateStorage();

        await Should.ThrowAsync<ArgumentException>(() => storage.OpenReadAsync(key, Ct));
        await Should.ThrowAsync<ArgumentException>(() => storage.DeleteAsync(key, Ct));
    }

    [Theory]
    [InlineData("../x", ".pdf")]
    [InlineData("certificates/sub", ".pdf")]
    [InlineData("Certificates", ".pdf")]
    [InlineData("certificates", "pdf")]
    [InlineData("certificates", ".p/df")]
    [InlineData("certificates", "..")]
    public async Task Save_InvalidCategoryOrExtension_IsRejected(string category, string extension)
    {
        await Should.ThrowAsync<ArgumentException>(() =>
            CreateStorage().SaveAsync(category, new MemoryStream([1]), extension, Ct)
        );
    }

    [Fact]
    public async Task Save_StreamFails_LeavesNoFileBehind()
    {
        var storage = CreateStorage();

        await Should.ThrowAsync<IOException>(() =>
            storage.SaveAsync("certificates", new FailingStream(), ".pdf", Ct)
        );

        Directory.GetFiles(Path.Combine(storage.RootPath, "certificates")).ShouldBeEmpty();
    }

    public void Dispose()
    {
        if (Directory.Exists(_contentRoot))
        {
            Directory.Delete(_contentRoot, recursive: true);
        }
    }

    private sealed class FailingStream : MemoryStream
    {
        public override Task CopyToAsync(
            Stream destination,
            int bufferSize,
            CancellationToken cancellationToken
        ) => throw new IOException("Lỗi đọc giả lập.");
    }
}
