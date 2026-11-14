using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Users;

/// <summary>Ảnh đại diện: tải/đổi/gỡ (chỉ của chính mình), allowlist PNG/JPEG/WebP bằng magic bytes, giới hạn dung lượng, xem ảnh.</summary>
public class AvatarEndpointsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Me = "/api/users/me";
    private const string MeAvatar = "/api/users/me/avatar";

    private static readonly byte[] Png =
    [
        0x89,
        0x50,
        0x4E,
        0x47,
        0x0D,
        0x0A,
        0x1A,
        0x0A,
        .. new byte[64],
    ];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, .. new byte[64]];
    private static readonly byte[] WebP = [.. "RIFF"u8, 1, 0, 0, 0, .. "WEBP"u8, .. new byte[64]];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly TutorApi _api = new(factory.CreateClient());

    private async Task<(Guid Id, string Token)> UserAsync(string role = Roles.Student)
    {
        var id = await Factory.CreateUserAsync(
            $"u-{Guid.NewGuid():N}@example.com",
            role,
            "Người dùng"
        );
        return (id, Factory.TokenFor(id, role));
    }

    private Task<HttpResponseMessage> UploadAsync(
        string? token,
        byte[] bytes,
        string fileName = "avatar.png"
    )
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        return _api.SendAsync(HttpMethod.Put, MeAvatar, token, form);
    }

    private async Task<JsonElement> GetMeAsync(string token)
    {
        using var response = await _api.SendAsync(HttpMethod.Get, Me, token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await TutorApi.ReadAsync(response);
    }

    [Theory]
    [InlineData("png", "image/png")]
    [InlineData("jpeg", "image/jpeg")]
    [InlineData("webp", "image/webp")]
    public async Task Upload_AllowedImage_SetsAvatarUrl_AndOwnerCanReadItBack(
        string kind,
        string contentType
    )
    {
        var (id, token) = await UserAsync();
        var bytes = kind switch
        {
            "png" => Png,
            "jpeg" => Jpeg,
            _ => WebP,
        };

        using var response = await UploadAsync(token, bytes, "anh-dai-dien.dat");

        response.StatusCode.ShouldBe(
            HttpStatusCode.OK,
            await response.Content.ReadAsStringAsync(Ct)
        );
        var url = (await TutorApi.ReadAsync(response)).GetProperty("avatarUrl").GetString()!;
        url.ShouldStartWith($"/api/users/{id:D}/avatar?v=");
        (await GetMeAsync(token)).GetProperty("avatarUrl").GetString().ShouldBe(url);

        using var file = await _api.SendAsync(HttpMethod.Get, url, token);
        file.StatusCode.ShouldBe(HttpStatusCode.OK);
        file.Content.Headers.ContentType!.MediaType.ShouldBe(contentType);
        file.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");
        file.Headers.GetValues("Content-Security-Policy").ShouldContain("sandbox");
        (await file.Content.ReadAsByteArrayAsync(Ct)).ShouldBe(bytes);
    }

    [Fact]
    public async Task Me_AvatarUrl_IsNull_WhenNoPhoto_AndGetAvatarIs404()
    {
        var (id, token) = await UserAsync();

        (await GetMeAsync(token)).GetProperty("avatarUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        using var response = await _api.SendAsync(HttpMethod.Get, $"/api/users/{id}/avatar", token);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Upload_Replacing_ChangesUrl_AndDeletesOldFile()
    {
        var (_, token) = await UserAsync();
        using var first = await UploadAsync(token, Png);
        var firstUrl = (await TutorApi.ReadAsync(first)).GetProperty("avatarUrl").GetString()!;
        var firstKey = await AvatarKeyAsync(token);

        using var second = await UploadAsync(token, Jpeg, "b.jpg");
        var secondUrl = (await TutorApi.ReadAsync(second)).GetProperty("avatarUrl").GetString()!;

        secondUrl.ShouldNotBe(firstUrl);
        (await AvatarKeyAsync(token)).ShouldNotBe(firstKey);
        await using var scope = Factory.CreateScope();
        var storage =
            scope.ServiceProvider.GetRequiredService<TutorPlatform.Application.Common.Abstractions.IFileStorage>();
        (await storage.OpenReadAsync(firstKey!, Ct)).ShouldBeNull();
    }

    [Theory]
    [InlineData("svg", "avatar.svg")]
    [InlineData("gif", "avatar.gif")]
    [InlineData("pdf", "avatar.pdf")]
    [InlineData("html", "avatar.png")]
    [InlineData("text", "avatar.png")]
    public async Task Upload_DisallowedContent_Returns400_EvenWithImageExtension(
        string kind,
        string fileName
    )
    {
        var (_, token) = await UserAsync();
        var bytes = kind switch
        {
            "svg" => "<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"alert(1)\"/>"u8.ToArray(),
            "gif" => [.. "GIF89a"u8, .. new byte[32]],
            "pdf" => TutorApi.PdfBytes,
            "html" => "<html><script>alert(1)</script></html>"u8.ToArray(),
            _ => "không phải ảnh"u8.ToArray(),
        };

        using var response = await UploadAsync(token, bytes, fileName);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("avatar.invalid_type");
        (await GetMeAsync(token)).GetProperty("avatarUrl").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Upload_TooLarge_Returns400_ExactlyMaxIsAccepted()
    {
        var (_, token) = await UserAsync();
        var max = (int)TutorPlatform.Application.Users.Avatar.AvatarSignature.MaxBytes;

        using var tooBig = await UploadAsync(token, [.. Png, .. new byte[max - Png.Length + 1]]);
        tooBig.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(tooBig)).ShouldBe("avatar.file_too_large");

        using var exact = await UploadAsync(token, [.. Png, .. new byte[max - Png.Length]]);
        exact.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Upload_MissingFile_Returns400()
    {
        var (_, token) = await UserAsync();

        using var response = await _api.SendAsync(
            HttpMethod.Put,
            MeAvatar,
            token,
            new MultipartFormDataContent()
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Anonymous_CannotUploadDeleteOrReadUserAvatar_Returns401()
    {
        var (id, token) = await UserAsync();
        using var upload = await UploadAsync(token, Png);
        upload.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await UploadAsync(null, Png)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await _api.SendAsync(HttpMethod.Delete, MeAvatar, null)).StatusCode.ShouldBe(
            HttpStatusCode.Unauthorized
        );
        (await _api.SendAsync(HttpMethod.Get, $"/api/users/{id}/avatar", null)).StatusCode.ShouldBe(
            HttpStatusCode.Unauthorized
        );
    }

    [Fact]
    public async Task Upload_AndDelete_OnlyAffectTheCaller_NotOtherUsers()
    {
        var (_, alice) = await UserAsync();
        var (_, bob) = await UserAsync();
        using var bobUpload = await UploadAsync(bob, Jpeg, "b.jpg");
        var bobUrl = (await TutorApi.ReadAsync(bobUpload)).GetProperty("avatarUrl").GetString();

        using var aliceUpload = await UploadAsync(alice, Png);
        using var aliceDelete = await _api.SendAsync(HttpMethod.Delete, MeAvatar, alice);

        aliceDelete.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await GetMeAsync(alice)).GetProperty("avatarUrl").ValueKind.ShouldBe(JsonValueKind.Null);
        (await GetMeAsync(bob)).GetProperty("avatarUrl").GetString().ShouldBe(bobUrl);
    }

    [Fact]
    public async Task Delete_RemovesFile_AndIsIdempotent()
    {
        var (id, token) = await UserAsync();
        using var upload = await UploadAsync(token, Png);
        var key = await AvatarKeyAsync(token);

        using var first = await _api.SendAsync(HttpMethod.Delete, MeAvatar, token);
        using var second = await _api.SendAsync(HttpMethod.Delete, MeAvatar, token);

        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (
            await _api.SendAsync(HttpMethod.Get, $"/api/users/{id}/avatar", token)
        ).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await using var scope = Factory.CreateScope();
        var storage =
            scope.ServiceProvider.GetRequiredService<TutorPlatform.Application.Common.Abstractions.IFileStorage>();
        (await storage.OpenReadAsync(key!, Ct)).ShouldBeNull();
    }

    [Fact]
    public async Task TutorAvatar_ApprovedIsPublic_AndShownInSearch_WithoutLeakingUserId()
    {
        var (userId, token) = await UserAsync(Roles.Tutor);
        var profileId = await CreateTutorProfileAsync(userId, approve: true);
        using var upload = await UploadAsync(token, Png);
        upload.StatusCode.ShouldBe(HttpStatusCode.OK);

        using var anonymous = await _api.SendAsync(
            HttpMethod.Get,
            $"/api/tutors/{profileId}/avatar",
            null
        );
        anonymous.StatusCode.ShouldBe(HttpStatusCode.OK);
        anonymous.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");

        using var search = await _api.SendAsync(HttpMethod.Get, "/api/tutors", null);
        var raw = await search.Content.ReadAsStringAsync(Ct);
        using var doc = JsonDocument.Parse(raw);
        doc.RootElement.GetProperty("items")[0]
            .GetProperty("avatarUrl")
            .GetString()
            .ShouldStartWith($"/api/tutors/{profileId:D}/avatar?v=");
        raw.ShouldNotContain(userId.ToString("D"));
        (
            await _api.SendAsync(HttpMethod.Get, $"/api/tutors/{profileId}", null)
        ).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task TutorAvatar_NotApprovedOrWithoutPhoto_Returns404_ForAnonymous()
    {
        var (pendingUser, pendingToken) = await UserAsync(Roles.Tutor);
        var pending = await CreateTutorProfileAsync(pendingUser, approve: false);
        using var upload = await UploadAsync(pendingToken, Png);
        var (approvedUser, _) = await UserAsync(Roles.Tutor);
        var approvedNoPhoto = await CreateTutorProfileAsync(approvedUser, approve: true);

        (
            await _api.SendAsync(HttpMethod.Get, $"/api/tutors/{pending}/avatar", null)
        ).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (
            await _api.SendAsync(HttpMethod.Get, $"/api/tutors/{approvedNoPhoto}/avatar", null)
        ).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (
            await _api.SendAsync(HttpMethod.Get, $"/api/tutors/{Guid.NewGuid()}/avatar", null)
        ).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    private async Task<string?> AvatarKeyAsync(string token)
    {
        var url = (await GetMeAsync(token)).GetProperty("avatarUrl").GetString();
        await using var scope = Factory.CreateScope();
        var id = Guid.Parse(url!.Split('/')[3]);
        return await scope
            .ServiceProvider.GetRequiredService<TutorPlatform.Application.Users.Avatar.IUserAvatars>()
            .GetKeyAsync(id, Ct);
    }

    private async Task<Guid> CreateTutorProfileAsync(Guid userId, bool approve)
    {
        var profile = TutorProfile.Create(userId, 200_000m, TeachingMode.Online, "Gia sư", 3, null);
        if (approve)
        {
            profile.Approve();
        }

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(profile);
        await db.SaveChangesAsync(Ct);
        return profile.Id;
    }
}
