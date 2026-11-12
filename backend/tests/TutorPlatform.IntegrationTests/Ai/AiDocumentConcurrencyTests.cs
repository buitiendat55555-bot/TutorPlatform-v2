using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>
/// T4/L3: tải/tạo tài liệu song song không sinh bản trùng, không vượt hạn mức dung lượng, không để tệp mồ côi. Có test tắt hẳn
/// khoá theo người dùng để chứng minh unique index (23505) + nhánh "trả bản đã có và xoá tệp mới lưu" là chốt cuối.
/// </summary>
public class AiDocumentConcurrencyTests(ApiFactory factory) : AiTestBase(factory)
{
    private const string Docs = "/api/ai/documents";
    private const int Parallel = 5;

    /// <summary>Khoá không làm gì: mô phỏng nhiều tiến trình/máy chủ để buộc đường 23505.</summary>
    private sealed class NoLock : IDocumentUserLock
    {
        public Task LockAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private static byte[] BuildPdf(string text)
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        builder.AddPage(595, 842).AddText(text, 12, new PdfPoint(40, 780), font);
        return builder.Build();
    }

    private static MultipartFormDataContent Form(byte[] bytes, string fileName)
    {
        var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", fileName);
        return form;
    }

    private int _baseFiles;

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _baseFiles = StoredFileCount(); // thư mục tệp dùng chung cả lớp test: đếm phần chênh
    }

    private int StoredFileCount()
    {
        var dir = Path.Combine(Factory.UploadRoot, UploadDocumentCommandHandler.StorageCategory);
        return Directory.Exists(dir)
            ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Length
            : 0;
    }

    private async Task<int> DocCountAsync(Guid ownerId)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.LearningDocuments.CountAsync(d => d.OwnerId == ownerId, Ct);
    }

    private static async Task<(HttpStatusCode Status, Guid? Id)> ReadAsync(HttpResponseMessage r)
    {
        if (!r.IsSuccessStatusCode)
        {
            return (r.StatusCode, null);
        }

        using var json = JsonDocument.Parse(await r.Content.ReadAsStringAsync(Ct));
        return (r.StatusCode, json.RootElement.GetProperty("id").GetGuid());
    }

    private async Task AssertSameFileUploadedInParallelAsync(HttpClient client, Guid ownerId)
    {
        var bytes = BuildPdf("noi dung giong het nhau");
        var results = await Task.WhenAll(
            Enumerable
                .Range(0, Parallel)
                .Select(async i =>
                {
                    using var response = await client.PostAsync(
                        Docs,
                        Form(bytes, $"ban-{i}.pdf"),
                        Ct
                    );
                    return await ReadAsync(response);
                })
        );

        results.ShouldAllBe(r => r.Status == HttpStatusCode.Accepted);
        results.Select(r => r.Id).Distinct().Count().ShouldBe(1);
        (await DocCountAsync(ownerId)).ShouldBe(1);
        (StoredFileCount() - _baseFiles).ShouldBe(1); // tệp của các lần trùng đã bị xoá, không mồ côi
    }

    [Fact]
    public async Task Upload_SameFileInParallel_CreatesOneDocumentAndOneFile()
    {
        using var user = await NewUserAsync();

        await AssertSameFileUploadedInParallelAsync(user.Client, user.Id);
    }

    [Fact]
    public async Task Upload_SameFileInParallel_WithoutLock_UniqueIndexStillYieldsOneDocumentAndNoOrphanFile()
    {
        using var user = await NewUserAsync();
        using var noLock = Factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s =>
            {
                s.RemoveAll<IDocumentUserLock>();
                s.AddScoped<IDocumentUserLock, NoLock>();
            })
        );
        using var client = noLock.CreateClient();
        client.DefaultRequestHeaders.Authorization = user.Client
            .DefaultRequestHeaders
            .Authorization;

        await AssertSameFileUploadedInParallelAsync(client, user.Id);
    }

    [Fact]
    public async Task Note_SameTextInParallel_CreatesOneDocument()
    {
        using var user = await NewUserAsync();

        var results = await Task.WhenAll(
            Enumerable
                .Range(0, Parallel)
                .Select(async _ =>
                {
                    using var response = await user.Client.PostAsJsonAsync(
                        Docs + "/notes",
                        new { title = "Ghi chú", text = "cùng một nội dung ghi chú" },
                        Ct
                    );
                    return await ReadAsync(response);
                })
        );

        results.ShouldAllBe(r => r.Status == HttpStatusCode.Accepted);
        results.Select(r => r.Id).Distinct().Count().ShouldBe(1);
        (await DocCountAsync(user.Id)).ShouldBe(1);
    }

    [Fact]
    public async Task Notes_DifferentTextsNearQuota_NeverExceedQuota()
    {
        using var user = await NewUserAsync();
        const int noteBytes = 10_000;
        const int fit = 3;
        var quota = 100L * 1024 * 1024;
        await SeedUsageAsync(user.Id, quota - (fit * noteBytes) - (noteBytes / 2));

        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 10)
                .Select(async i =>
                {
                    var text =
                        i.ToString("D3", System.Globalization.CultureInfo.InvariantCulture)
                        + new string('x', noteBytes - 3);
                    using var response = await user.Client.PostAsJsonAsync(
                        Docs + "/notes",
                        new { title = $"Ghi chú {i}", text },
                        Ct
                    );
                    return await ReadAsync(response);
                })
        );

        results.Count(r => r.Status == HttpStatusCode.Accepted).ShouldBe(fit);
        results.Count(r => r.Status == HttpStatusCode.TooManyRequests).ShouldBe(10 - fit);
        (await UsedBytesAsync(user.Id)).ShouldBeLessThanOrEqualTo(quota);
    }

    [Fact]
    public async Task Uploads_DifferentFilesNearQuota_NeverExceedQuota_AndRejectedLeaveNoFile()
    {
        using var user = await NewUserAsync();
        var files = Enumerable
            .Range(0, 8)
            .Select(i => BuildPdf($"tai lieu so {i} " + new string('y', 200)))
            .ToList();
        var size = files.Max(f => f.Length);
        const int fit = 3;
        var quota = 100L * 1024 * 1024;
        await SeedUsageAsync(user.Id, quota - (fit * size) - 1);

        var results = await Task.WhenAll(
            files.Select(
                async (bytes, i) =>
                {
                    using var response = await user.Client.PostAsync(
                        Docs,
                        Form(bytes, $"f{i}.pdf"),
                        Ct
                    );
                    return await ReadAsync(response);
                }
            )
        );

        var accepted = results.Count(r => r.Status == HttpStatusCode.Accepted);
        accepted.ShouldBeGreaterThan(0);
        accepted.ShouldBeLessThanOrEqualTo(fit);
        results
            .Count(r => r.Status == HttpStatusCode.TooManyRequests)
            .ShouldBe(files.Count - accepted);
        (await UsedBytesAsync(user.Id)).ShouldBeLessThanOrEqualTo(quota);
        (StoredFileCount() - _baseFiles).ShouldBe(accepted);
    }

    private async Task SeedUsageAsync(Guid ownerId, long bytes)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(
            LearningDocument.UploadFile(
                ownerId,
                null,
                DocumentKind.Pdf,
                "Đã dùng",
                "dung.pdf",
                "application/pdf",
                bytes,
                new string('f', 64),
                "ai-documents/none.pdf",
                Factory.Time.GetUtcNow()
            )
        );
        await db.SaveChangesAsync(Ct);
    }

    private async Task<long> UsedBytesAsync(Guid ownerId)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db
            .LearningDocuments.Where(d => d.OwnerId == ownerId)
            .SumAsync(d => d.SizeBytes, Ct);
    }
}
