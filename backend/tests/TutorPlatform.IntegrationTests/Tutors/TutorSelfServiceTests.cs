using System.Net;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Tutors;

/// <summary><c>/api/tutors/me/*</c>: hồ sơ, môn dạy, lịch rảnh, bằng cấp của gia sư đang đăng nhập.</summary>
public class TutorSelfServiceTests(ApiFactory factory) : DatabaseTest(factory)
{
    private AuthApi Auth { get; } = new(factory, factory.CreateClient());

    private TutorApi Tutors { get; } = new(factory.CreateClient());

    private async Task<string> TutorTokenAsync(string email = "giasu@example.com") =>
        (await Auth.SignUpAndLoginAsync(email, "Tutor")).AccessToken;

    [Theory]
    [InlineData("GET", "/api/tutors/me/profile")]
    [InlineData("PUT", "/api/tutors/me/profile")]
    [InlineData("PUT", "/api/tutors/me/subjects")]
    [InlineData("GET", "/api/tutors/me/availability")]
    [InlineData("PUT", "/api/tutors/me/availability")]
    [InlineData("POST", "/api/tutors/me/certificates")]
    [InlineData("DELETE", "/api/tutors/me/certificates/0196f0a8-0000-7000-8000-000000000001")]
    [InlineData("GET", "/api/tutors/me/certificates/0196f0a8-0000-7000-8000-000000000001/file")]
    public async Task MeEndpoints_Anonymous401_Student403_Admin403(string method, string url)
    {
        using var anonymous = await Factory
            .CreateClient()
            .SendAsync(
                new HttpRequestMessage(new HttpMethod(method), url),
                TestContext.Current.CancellationToken
            );
        using var student = Factory.CreateAuthenticatedClient("Student");
        using var asStudent = await student.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), url),
            TestContext.Current.CancellationToken
        );
        using var admin = Factory.CreateAuthenticatedClient("Admin");
        using var asAdmin = await admin.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), url),
            TestContext.Current.CancellationToken
        );

        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        asStudent.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        asAdmin.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetProfile_BeforeCreating_Returns404()
    {
        var token = await TutorTokenAsync();

        using var response = await Tutors.GetProfileAsync(token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("tutor.profile_not_found");
    }

    [Fact]
    public async Task PutProfile_FirstTime_Creates201Pending_ThenUpdates200()
    {
        var token = await TutorTokenAsync();

        using var created = await Tutors.PutProfileAsync(token);
        using var updated = await Tutors.PutProfileAsync(
            token,
            TutorApi.ValidProfile(hourlyRate: 300_000m, introVideoUrl: null)
        );
        using var get = await Tutors.GetProfileAsync(token);

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        created.Headers.Location!.OriginalString.ShouldBe("/api/tutors/me/profile");
        var createdJson = await TutorApi.ReadAsync(created);
        createdJson.GetProperty("status").GetString().ShouldBe("Pending");
        createdJson.GetProperty("teachingMode").GetString().ShouldBe("Both");
        createdJson
            .GetProperty("introVideoUrl")
            .GetString()
            .ShouldBe("https://www.youtube.com/watch?v=abc");
        updated.StatusCode.ShouldBe(HttpStatusCode.OK);
        get.StatusCode.ShouldBe(HttpStatusCode.OK);
        var profile = await TutorApi.ReadAsync(get);
        profile.GetProperty("hourlyRate").GetDecimal().ShouldBe(300_000m);
        profile
            .GetProperty("introVideoUrl")
            .ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Null);
        profile.GetProperty("id").GetGuid().ShouldBe(createdJson.GetProperty("id").GetGuid());
        get.Headers.CacheControl!.NoStore.ShouldBeTrue();
    }

    [Theory]
    [InlineData("http://www.youtube.com/watch?v=abc")]
    [InlineData("https://evil.example.com/video.mp4")]
    public async Task PutProfile_IntroVideoNotHttpsYoutubeVimeo_Returns400(string url)
    {
        var token = await TutorTokenAsync();

        using var response = await Tutors.PutProfileAsync(
            token,
            TutorApi.ValidProfile(introVideoUrl: url)
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var json = await TutorApi.ReadAsync(response);
        json.GetProperty("errors").TryGetProperty("introVideoUrl", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task PutProfile_InvalidRateAndMissingArea_Returns400WithFieldErrors()
    {
        var token = await TutorTokenAsync();

        using var response = await Tutors.PutProfileAsync(
            token,
            new
            {
                hourlyRate = 0,
                teachingMode = "Offline",
                yearsOfExperience = 1,
            }
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await TutorApi.ReadAsync(response)).GetProperty("errors");
        errors.TryGetProperty("hourlyRate", out _).ShouldBeTrue();
        errors.TryGetProperty("area", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task PutSubjects_UnknownSubject_Returns400_ValidSet_Returns200WithNames()
    {
        await Factory.SeedReferenceDataAsync();
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);
        var (subject, grade) = await Tutors.FirstCatalogItemsAsync();

        using var unknown = await Tutors.PutSubjectsAsync(
            token,
            new[] { new { subjectId = Guid.CreateVersion7(), gradeLevelId = grade.Id } }
        );
        using var unknownGrade = await Tutors.PutSubjectsAsync(
            token,
            new[] { new { subjectId = subject.Id, gradeLevelId = Guid.CreateVersion7() } }
        );
        using var empty = await Tutors.PutSubjectsAsync(token, Array.Empty<object>());
        using var ok = await Tutors.PutSubjectsAsync(
            token,
            new[] { new { subjectId = subject.Id, gradeLevelId = grade.Id } }
        );

        unknown.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(unknown)).ShouldBe("tutor.invalid_subject");
        (await AuthApi.ReadProblemCodeAsync(unknownGrade)).ShouldBe("tutor.invalid_grade_level");
        empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        var item = (await TutorApi.ReadAsync(ok))[0];
        item.GetProperty("subjectName").GetString().ShouldBe(subject.Name);
        item.GetProperty("gradeLevelName").GetString().ShouldBe(grade.Name);
    }

    [Fact]
    public async Task PutSubjects_WithoutProfile_Returns404()
    {
        await Factory.SeedReferenceDataAsync();
        var token = await TutorTokenAsync();
        var (subject, grade) = await Tutors.FirstCatalogItemsAsync();

        using var response = await Tutors.PutSubjectsAsync(
            token,
            new[] { new { subjectId = subject.Id, gradeLevelId = grade.Id } }
        );

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Availability_Overlapping_Returns400_Valid_RoundTrips()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);

        using var overlap = await Tutors.PutAvailabilityAsync(
            token,
            new[]
            {
                new
                {
                    dayOfWeek = "Monday",
                    startTime = "08:00:00",
                    endTime = "11:00:00",
                },
                new
                {
                    dayOfWeek = "Monday",
                    startTime = "10:00:00",
                    endTime = "12:00:00",
                },
            }
        );
        using var ok = await Tutors.PutAvailabilityAsync(
            token,
            new[]
            {
                new
                {
                    dayOfWeek = "Wednesday",
                    startTime = "18:00:00",
                    endTime = "21:30:00",
                },
                new
                {
                    dayOfWeek = "Monday",
                    startTime = "17:00:00",
                    endTime = "19:00:00",
                },
            }
        );
        using var get = await Tutors.SendAsync(
            HttpMethod.Get,
            "/api/tutors/me/availability",
            token
        );

        overlap.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        var slots = await TutorApi.ReadAsync(get);
        slots.GetArrayLength().ShouldBe(2);
        slots[0].GetProperty("dayOfWeek").GetString().ShouldBe("Monday");
        slots[0].GetProperty("startTime").GetString().ShouldBe("17:00:00");
        slots[1].GetProperty("endTime").GetString().ShouldBe("21:30:00");
    }

    [Fact]
    public async Task UploadCertificate_ValidPdf_201_DownloadAsAttachment()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);

        using var upload = await Tutors.UploadAsync(token, TutorApi.PdfBytes, "Bằng cử nhân.pdf");
        var id = (await TutorApi.ReadAsync(upload)).GetProperty("id").GetGuid();
        using var download = await Tutors.SendAsync(
            HttpMethod.Get,
            $"/api/tutors/me/certificates/{id}/file",
            token
        );

        upload.StatusCode.ShouldBe(HttpStatusCode.Created);
        upload.Headers.Location!.OriginalString.ShouldBe($"/api/tutors/me/certificates/{id}/file");
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.ShouldBe("application/pdf");
        download.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
        download.Headers.GetValues("X-Content-Type-Options").ShouldBe(["nosniff"]);
        download.Headers.GetValues("Content-Security-Policy").ShouldBe(["sandbox"]);
        (
            await download.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken)
        ).ShouldBe(TutorApi.PdfBytes);
    }

    [Theory]
    [InlineData("../../../../etc/passwd.pdf", "passwd.pdf")]
    [InlineData(@"..\..\Windows\win.ini.pdf", "win.ini.pdf")]
    [InlineData("Bằng cử nhân; loại A.pdf", "Bằng cử nhân; loại A.pdf")]
    public async Task UploadCertificate_PathTraversalOrOddFileName_StoresInsideUploadRoot_WithSafeName(
        string fileName,
        string expected
    )
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);

        using var upload = await Tutors.UploadAsync(token, TutorApi.PdfBytes, fileName);

        upload.StatusCode.ShouldBe(
            HttpStatusCode.Created,
            await upload.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)
        );
        var json = await TutorApi.ReadAsync(upload);
        json.GetProperty("fileName").GetString().ShouldBe(expected);
        using var download = await Tutors.SendAsync(
            HttpMethod.Get,
            $"/api/tutors/me/certificates/{json.GetProperty("id").GetGuid()}/file",
            token
        );
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        var disposition = download.Content.Headers.ContentDisposition!;
        (disposition.FileNameStar ?? disposition.FileName!.Trim('"')).ShouldBe(expected);
        // Tên client gửi không quyết định chỗ lưu: file nằm dưới thư mục upload với khoá do server sinh.
        Directory
            .EnumerateFiles(Factory.UploadRoot, "*", SearchOption.AllDirectories)
            .Select(Path.GetFileName)
            .ShouldAllBe(n =>
                !n!.Contains("passwd") && !n.Contains("win.ini") && !n.Contains("Bằng")
            );
    }

    [Fact]
    public async Task UploadCertificate_HugeFileNames_LongPdfTruncated201_HugeExtension400_Never500()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);

        using (
            var longName = await Tutors.UploadAsync(
                token,
                TutorApi.PdfBytes,
                new string('ắ', 400) + ".pdf"
            )
        )
        {
            longName.StatusCode.ShouldBe(
                HttpStatusCode.Created,
                await longName.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)
            );
            var name = (await TutorApi.ReadAsync(longName)).GetProperty("fileName").GetString()!;
            name.Length.ShouldBe(255);
            name.ShouldEndWith(".pdf");
        }

        // Đuôi dài bất thường không khớp loại file → bị chặn ở bước kiểm đuôi (400), không lọt tới bước cắt tên.
        using var hugeExtension = await Tutors.UploadAsync(
            token,
            TutorApi.PdfBytes,
            "bang." + new string('x', 300)
        );
        hugeExtension.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(hugeExtension)).ShouldBe("file.invalid_type");
    }

    [Fact]
    public async Task UploadCertificate_ExeRenamedPdf_Returns400InvalidType_AndStoresNothing()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);
        byte[] exe = [0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00];

        using var response = await Tutors.UploadAsync(token, exe, "bang.pdf");
        using var profile = await Tutors.GetProfileAsync(token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("file.invalid_type");
        (await TutorApi.ReadAsync(profile))
            .GetProperty("certificates")
            .GetArrayLength()
            .ShouldBe(0);
    }

    [Fact]
    public async Task UploadCertificate_BodyOverLimit_Returns413()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);
        var big = new byte[(5 * 1024 * 1024) + (100 * 1024)];
        TutorApi.PdfBytes.CopyTo(big, 0);

        using var response = await Tutors.UploadAsync(token, big);

        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    [Fact]
    public async Task UploadCertificate_FileJustOver5MB_Returns400TooLarge()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);
        var big = new byte[(5 * 1024 * 1024) + 1];
        TutorApi.PdfBytes.CopyTo(big, 0);

        using var response = await Tutors.UploadAsync(token, big);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("file.too_large");
    }

    [Fact]
    public async Task UploadCertificate_MissingTitle_Returns400()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);

        using var response = await Tutors.UploadAsync(token, TutorApi.PdfBytes, title: null);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await TutorApi.ReadAsync(response))
            .GetProperty("errors")
            .TryGetProperty("title", out _)
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Certificates_OfAnotherTutor_CannotBeDownloadedOrDeleted()
    {
        var tokenA = await TutorTokenAsync("a@example.com");
        var tokenB = await TutorTokenAsync("b@example.com");
        await Tutors.CreateProfileAsync(tokenA);
        await Tutors.CreateProfileAsync(tokenB);
        var certA = await Tutors.UploadValidAsync(tokenA);

        using var download = await Tutors.SendAsync(
            HttpMethod.Get,
            $"/api/tutors/me/certificates/{certA}/file",
            tokenB
        );
        using var delete = await Tutors.SendAsync(
            HttpMethod.Delete,
            $"/api/tutors/me/certificates/{certA}",
            tokenB
        );
        using var stillThere = await Tutors.SendAsync(
            HttpMethod.Get,
            $"/api/tutors/me/certificates/{certA}/file",
            tokenA
        );

        download.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(download)).ShouldBe("tutor.certificate_not_found");
        delete.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        stillThere.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task DeleteCertificate_Own_204_RemovesRecordAndFile()
    {
        var token = await TutorTokenAsync();
        await Tutors.CreateProfileAsync(token);
        var id = await Tutors.UploadValidAsync(token);
        var filesBefore = Directory
            .GetFiles(Factory.UploadRoot, "*", SearchOption.AllDirectories)
            .Length;

        using var delete = await Tutors.SendAsync(
            HttpMethod.Delete,
            $"/api/tutors/me/certificates/{id}",
            token
        );
        using var download = await Tutors.SendAsync(
            HttpMethod.Get,
            $"/api/tutors/me/certificates/{id}/file",
            token
        );

        delete.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        download.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        Directory
            .GetFiles(Factory.UploadRoot, "*", SearchOption.AllDirectories)
            .Length.ShouldBe(filesBefore - 1);
    }
}
