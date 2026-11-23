using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Infrastructure.Files;

namespace TutorPlatform.UnitTests.Infrastructure;

public class CloudinaryFileStorageTests
{
    private const string Secret = "s3cr3t-api-secret-value";
    private const string Url = "cloudinary://123456:" + Secret + "@democloud";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly FakeTimeProvider _time = new(
        DateTimeOffset.FromUnixTimeSeconds(1_700_000_000)
    );

    private CloudinaryFileStorage Create(StubHttpHandler handler, string? folder = null) =>
        new(
            new StubHttpClientFactory(handler),
            Options.Create(
                new StorageOptions
                {
                    Provider = StorageProvider.Cloudinary,
                    Cloudinary = { Url = Url, Folder = folder },
                }
            ),
            _time
        );

    private static string Sha1Hex(string input) =>
#pragma warning disable CA5350 // Kiểm chứng độc lập công thức chữ ký SHA-1 của Cloudinary.
        Convert.ToHexStringLower(SHA1.HashData(Encoding.UTF8.GetBytes(input)));
#pragma warning restore CA5350

    private static Dictionary<string, string> Form(string body) =>
        body.Split('&')
            .Select(p => p.Split('=', 2))
            .ToDictionary(p => p[0], p => Uri.UnescapeDataString(p[1].Replace('+', ' ')));

    [Fact]
    public void Credentials_Parse_AndNeverPrintSecret()
    {
        CloudinaryCredentials.TryParse(Url, out var credentials).ShouldBeTrue();

        credentials!.ApiKey.ShouldBe("123456");
        credentials.ApiSecret.ShouldBe(Secret);
        credentials.CloudName.ShouldBe("democloud");
        credentials.ToString().ShouldNotContain(Secret);
    }

    [Theory]
    [InlineData("")]
    [InlineData("https://key:secret@cloud")]
    [InlineData("cloudinary://keyonly@cloud")]
    [InlineData("cloudinary://key:secret@")]
    [InlineData("cloudinary://key:secret@cloud/extra")]
    [InlineData("not a url")]
    public void Credentials_Invalid_AreRejected(string value) =>
        CloudinaryCredentials.TryParse(value, out _).ShouldBeFalse();

    [Fact]
    public async Task Save_SendsSignedMultipartUpload_ReturnsKey()
    {
        string? publicId = null;
        var handler = new StubHttpHandler(
            (request, body) =>
            {
                // Lấy public_id từ phần multipart.
                var marker = "name=public_id";
                var start = body.IndexOf(marker, StringComparison.Ordinal);
                publicId = body[(start + marker.Length)..].Trim().Split('\r')[0];
                return StubHttpHandler.Json(
                    HttpStatusCode.OK,
                    $$"""{"public_id":"{{publicId}}","type":"authenticated"}"""
                );
            }
        );
        var storage = Create(handler);

        var key = await storage.SaveAsync("certificates", new MemoryStream([1, 2, 3]), ".PDF", Ct);

        key.ShouldMatch(@"^certificates/[0-9a-f]{32}\.pdf$");
        var (request, body) = handler.Calls.ShouldHaveSingleItem();
        request
            .RequestUri!.ToString()
            .ShouldBe("https://api.cloudinary.com/v1_1/democloud/raw/upload");
        request.Method.ShouldBe(HttpMethod.Post);
        publicId.ShouldBe(key);
        body.ShouldContain("authenticated");
        body.ShouldContain("123456");
        var expected = Sha1Hex($"public_id={key}&timestamp=1700000000&type=authenticated" + Secret);
        body.ShouldContain(expected);
        body.ShouldNotContain(Secret);
    }

    [Fact]
    public async Task Save_WithFolder_PrefixesPublicIdButReturnsPlainKey()
    {
        var handler = new StubHttpHandler(
            (_, body) =>
            {
                var marker = "name=public_id";
                var id = body[(body.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..]
                    .Trim()
                    .Split('\r')[0];
                id.ShouldStartWith("prod/avatars/");
                return StubHttpHandler.Json(HttpStatusCode.OK, $$"""{"public_id":"{{id}}"}""");
            }
        );

        var key = await Create(handler, folder: "prod")
            .SaveAsync("avatars", new MemoryStream([1]), ".png", Ct);

        key.ShouldStartWith("avatars/");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Save_HttpError_ThrowsIoExceptionWithoutSecret(HttpStatusCode status)
    {
        var handler = new StubHttpHandler(
            (_, _) => StubHttpHandler.Json(status, "{\"error\":{\"message\":\"" + Secret + "\"}}")
        );

        var ex = await Should.ThrowAsync<IOException>(() =>
            Create(handler).SaveAsync("avatars", new MemoryStream([1]), ".png", Ct)
        );

        ex.Message.ShouldContain(
            ((int)status).ToString(System.Globalization.CultureInfo.InvariantCulture)
        );
        ex.Message.ShouldNotContain(Secret);
    }

    [Fact]
    public async Task Save_NetworkFailure_ThrowsIoException()
    {
        var handler = new StubHttpHandler((_, _) => throw new HttpRequestException("boom " + Url));

        var ex = await Should.ThrowAsync<IOException>(() =>
            Create(handler).SaveAsync("avatars", new MemoryStream([1]), ".png", Ct)
        );

        ex.Message.ShouldNotContain(Secret);
    }

    [Fact]
    public async Task Save_MismatchedResponse_Throws()
    {
        var handler = new StubHttpHandler(
            (_, _) => StubHttpHandler.Json(HttpStatusCode.OK, """{"public_id":"other/x"}""")
        );

        await Should.ThrowAsync<IOException>(() =>
            Create(handler).SaveAsync("avatars", new MemoryStream([1]), ".png", Ct)
        );
    }

    [Theory]
    [InlineData("Bad Category", ".pdf")]
    [InlineData("avatars", "pdf")]
    [InlineData("avatars", ".p/df")]
    public async Task Save_InvalidInput_Throws(string category, string extension)
    {
        var storage = Create(new StubHttpHandler((_, _) => new HttpResponseMessage()));

        await Should.ThrowAsync<ArgumentException>(() =>
            storage.SaveAsync(category, new MemoryStream([1]), extension, Ct)
        );
    }

    [Fact]
    public async Task OpenRead_UsesSignedAuthenticatedUrl_AndStreamsContent()
    {
        const string key = "certificates/0123456789abcdef0123456789abcdef.pdf";
        var handler = new StubHttpHandler(
            (_, _) =>
                new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent([9, 8, 7]),
                }
        );
        var storage = Create(handler);

        await using var stream = (await storage.OpenReadAsync(key, Ct)).ShouldNotBeNull();
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, Ct);

        copy.ToArray().ShouldBe([9, 8, 7]);
        var expectedSig = Convert
            .ToBase64String(
#pragma warning disable CA5350
                SHA1.HashData(Encoding.UTF8.GetBytes(key + Secret))
#pragma warning restore CA5350
            )
            .Replace('+', '-')
            .Replace('/', '_')[..8];
        handler
            .Calls.ShouldHaveSingleItem()
            .Request.RequestUri!.ToString()
            .ShouldBe(
                $"https://res.cloudinary.com/democloud/raw/authenticated/s--{expectedSig}--/{key}"
            );
        storage.DeliverySignature(key).ShouldBe(expectedSig);
    }

    [Fact]
    public async Task OpenRead_NotFound_ReturnsNull()
    {
        var handler = new StubHttpHandler(
            (_, _) => new HttpResponseMessage(HttpStatusCode.NotFound)
        );

        var stream = await Create(handler)
            .OpenReadAsync("avatars/0123456789abcdef0123456789abcdef.png", Ct);

        stream.ShouldBeNull();
    }

    [Fact]
    public async Task OpenRead_ServerError_Throws()
    {
        var handler = new StubHttpHandler(
            (_, _) => new HttpResponseMessage(HttpStatusCode.BadGateway)
        );

        await Should.ThrowAsync<IOException>(() =>
            Create(handler).OpenReadAsync("avatars/0123456789abcdef0123456789abcdef.png", Ct)
        );
    }

    [Theory]
    [InlineData("../etc/passwd")]
    [InlineData("avatars/../x.png")]
    [InlineData("avatars/short.png")]
    [InlineData("")]
    public async Task OpenReadAndDelete_InvalidKey_Throws(string key)
    {
        var storage = Create(new StubHttpHandler((_, _) => new HttpResponseMessage()));

        await Should.ThrowAsync<ArgumentException>(() => storage.OpenReadAsync(key, Ct));
        await Should.ThrowAsync<ArgumentException>(() => storage.DeleteAsync(key, Ct));
    }

    [Fact]
    public async Task Delete_SendsSignedDestroy()
    {
        const string key = "avatars/0123456789abcdef0123456789abcdef.png";
        var handler = new StubHttpHandler(
            (_, _) => StubHttpHandler.Json(HttpStatusCode.OK, """{"result":"not found"}""")
        );

        await Create(handler).DeleteAsync(key, Ct);

        var (request, body) = handler.Calls.ShouldHaveSingleItem();
        request
            .RequestUri!.ToString()
            .ShouldBe("https://api.cloudinary.com/v1_1/democloud/raw/destroy");
        var form = Form(body);
        form["public_id"].ShouldBe(key);
        form["type"].ShouldBe("authenticated");
        form["signature"]
            .ShouldBe(
                Sha1Hex(
                    $"invalidate=true&public_id={key}&timestamp=1700000000&type=authenticated"
                        + Secret
                )
            );
        body.ShouldNotContain(Secret);
    }

    [Fact]
    public async Task Delete_HttpError_Throws()
    {
        var handler = new StubHttpHandler(
            (_, _) => new HttpResponseMessage(HttpStatusCode.Unauthorized)
        );

        await Should.ThrowAsync<IOException>(() =>
            Create(handler).DeleteAsync("avatars/0123456789abcdef0123456789abcdef.png", Ct)
        );
    }
}
