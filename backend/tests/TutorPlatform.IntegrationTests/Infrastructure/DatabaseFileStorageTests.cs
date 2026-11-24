using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Infrastructure.Files;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>Kho file lưu trong PostgreSQL (<c>Storage:Provider=Database</c>): ghi, đọc, xoá, khoá sai.</summary>
public class DatabaseFileStorageTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private DatabaseFileStorage Storage =>
        new DatabaseFileStorage(
            Factory.Services.GetRequiredService<IServiceScopeFactory>(),
            TimeProvider.System
        );

    [Fact]
    public async Task Save_Read_Delete_RoundTrips()
    {
        var bytes = new byte[] { 1, 2, 3, 250 };

        var key = await Storage.SaveAsync("avatars", new MemoryStream(bytes), ".png", Ct);
        await using var read = (await Storage.OpenReadAsync(key, Ct))!;
        using var copy = new MemoryStream();
        await read.CopyToAsync(copy, Ct);

        key.ShouldMatch(@"^avatars/[0-9a-f]{32}\.png$");
        copy.ToArray().ShouldBe(bytes);

        await Storage.DeleteAsync(key, Ct);
        (await Storage.OpenReadAsync(key, Ct)).ShouldBeNull();
        await Storage.DeleteAsync(key, Ct); // idempotent
    }

    [Theory]
    [InlineData("../etc/passwd")]
    [InlineData("avatars/abc.png")]
    [InlineData("")]
    public async Task OpenRead_InvalidKey_Throws(string key) =>
        await Should.ThrowAsync<ArgumentException>(() => Storage.OpenReadAsync(key, Ct));

    [Fact]
    public async Task Save_InvalidCategoryOrExtension_Throws()
    {
        await Should.ThrowAsync<ArgumentException>(() =>
            Storage.SaveAsync("../x", new MemoryStream(), ".png", Ct)
        );
        await Should.ThrowAsync<ArgumentException>(() =>
            Storage.SaveAsync("avatars", new MemoryStream(), "png", Ct)
        );
    }
}
