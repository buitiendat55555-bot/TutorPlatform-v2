using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TutorPlatform.Application.Catalog;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Tutors;

/// <summary>Gọi các endpoint hồ sơ gia sư qua HTTP thật với access token của một người dùng.</summary>
public sealed class TutorApi(HttpClient client)
{
    public static readonly byte[] PdfBytes = [.. "%PDF-1.7\n"u8, .. new byte[1024]];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public static object ValidProfile(
        decimal hourlyRate = 250_000m,
        string? introVideoUrl = "https://www.youtube.com/watch?v=abc"
    ) =>
        new
        {
            hourlyRate,
            teachingMode = "Both",
            bio = "Gia sư Toán 5 năm kinh nghiệm",
            yearsOfExperience = 5,
            area = "Cầu Giấy, Hà Nội",
            introVideoUrl,
        };

    public Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token,
        HttpContent? content = null
    )
    {
        var request = new HttpRequestMessage(method, url) { Content = content };
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client.SendAsync(request, Ct);
    }

    public Task<HttpResponseMessage> PutProfileAsync(string token, object? body = null) =>
        SendAsync(
            HttpMethod.Put,
            "/api/tutors/me/profile",
            token,
            JsonContent.Create(body ?? ValidProfile())
        );

    public Task<HttpResponseMessage> GetProfileAsync(string token) =>
        SendAsync(HttpMethod.Get, "/api/tutors/me/profile", token);

    public Task<HttpResponseMessage> PutSubjectsAsync(string token, object items) =>
        SendAsync(
            HttpMethod.Put,
            "/api/tutors/me/subjects",
            token,
            JsonContent.Create(new { items })
        );

    public Task<HttpResponseMessage> PutAvailabilityAsync(string token, object slots) =>
        SendAsync(
            HttpMethod.Put,
            "/api/tutors/me/availability",
            token,
            JsonContent.Create(new { slots })
        );

    public Task<HttpResponseMessage> UploadAsync(
        string token,
        byte[] content,
        string fileName = "bang.pdf",
        string? title = "Bằng cử nhân Sư phạm Toán",
        string contentType = "application/pdf"
    )
    {
        var form = new MultipartFormDataContent();
        if (title is not null)
        {
            form.Add(new StringContent(title), "title");
        }

        var file = new ByteArrayContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return SendAsync(HttpMethod.Post, "/api/tutors/me/certificates", token, form);
    }

    /// <summary>Tải bằng cấp hợp lệ; trả id.</summary>
    public async Task<Guid> UploadValidAsync(string token)
    {
        using var response = await UploadAsync(token, PdfBytes);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var json = await AuthApi.ReadJsonAsync(response);
        return json.RootElement.GetProperty("id").GetGuid();
    }

    /// <summary>Tạo hồ sơ hợp lệ; trả id hồ sơ.</summary>
    public async Task<Guid> CreateProfileAsync(string token)
    {
        using var response = await PutProfileAsync(token);
        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        using var json = await AuthApi.ReadJsonAsync(response);
        return json.RootElement.GetProperty("id").GetGuid();
    }

    public async Task<(SubjectDto Subject, GradeLevelDto Grade)> FirstCatalogItemsAsync()
    {
        var subjects = await client.GetFromJsonAsync<List<SubjectDto>>("/api/catalog/subjects", Ct);
        var grades = await client.GetFromJsonAsync<List<GradeLevelDto>>(
            "/api/catalog/grade-levels",
            Ct
        );
        return (subjects![0], grades![0]);
    }

    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using var json = await AuthApi.ReadJsonAsync(response);
        return json.RootElement.Clone();
    }
}
