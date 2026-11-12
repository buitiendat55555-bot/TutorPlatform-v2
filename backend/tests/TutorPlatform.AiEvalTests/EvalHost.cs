using System.Diagnostics;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Mediator;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.AiEvalTests;

/// <summary>Một câu trả lời đã đọc hết luồng SSE.</summary>
public sealed record EvalAnswer(
    int HttpStatus,
    string? ProblemCode,
    string Text,
    List<EvalCitation> Citations,
    List<int> CitationsUsed,
    bool Grounded,
    string? PromptVersion,
    long? TtftMs,
    string? Terminal
);

public sealed record EvalCitation(int Index, string Title, int? Page);

/// <summary>
/// Máy chủ thật cho bộ đánh giá: API đầy đủ + PostgreSQL pgvector (Testcontainers) + <b>Ollama thật</b> (<c>AI__Endpoint</c>,
/// <c>AI__ChatModel</c>, <c>AI__EmbeddingModel</c> như ứng dụng; mặc định cục bộ). Đi qua đúng đường HTTP như người dùng:
/// tạo cuộc trò chuyện, tải tài liệu mẫu, chờ xử lý nền, hỏi qua SSE.
/// </summary>
public sealed class EvalHost : WebApplicationFactory<Program>
{
    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("pgvector/pgvector:0.8.7-pg17")
        .WithDatabase("tutorplatform_eval")
        .Build();

    private readonly string _uploads = Path.Combine(
        Path.GetTempPath(),
        "tutorplatform-eval-uploads",
        Guid.NewGuid().ToString("N")
    );

    public string ChatModel { get; private set; } = string.Empty;

    public string EmbeddingModel { get; private set; } = string.Empty;

    public async Task StartAsync()
    {
        await _db.StartAsync();
        _ = Server; // khởi động host: migrate + seed vai trò
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting(
            "Jwt:SigningKey",
            "khoa-ky-jwt-chi-dung-cho-danh-gia-ai-0123456789-abcdef"
        );
        builder.UseSetting("FileStorage:RootPath", _uploads);
        builder.UseSetting("Reminders:Enabled", "false");
        builder.UseSetting("AI:Provider", "Ollama");
        builder.UseSetting(
            "AI:Endpoint",
            Environment.GetEnvironmentVariable("AI__Endpoint") ?? "http://localhost:11434"
        );
        if (Environment.GetEnvironmentVariable("AI__ChatModel") is { Length: > 0 } chat)
        {
            builder.UseSetting("AI:ChatModel", chat);
        }

        if (Environment.GetEnvironmentVariable("AI__EmbeddingModel") is { Length: > 0 } embed)
        {
            builder.UseSetting("AI:EmbeddingModel", embed);
        }

        if (Environment.GetEnvironmentVariable("AI__EmbeddingDimensions") is { Length: > 0 } dims)
        {
            builder.UseSetting("AI:EmbeddingDimensions", dims);
        }

        // Kết quả lặp lại được: nhiệt độ 0; giữ các tham số truy xuất đúng như production trừ khi biến môi trường đổi.
        builder.UseSetting(
            "AI:Temperature",
            Environment.GetEnvironmentVariable("AI__Temperature") ?? "0"
        );
        foreach (
            var key in new[]
            {
                "MaxDistance",
                "TopK",
                "Candidates",
                "Hybrid",
                "ChunkChars",
                "OverlapChars",
            }
        )
        {
            if (Environment.GetEnvironmentVariable($"AI__Rag__{key}") is { Length: > 0 } value)
            {
                builder.UseSetting($"AI:Rag:{key}", value);
            }
        }

        builder.UseSetting("AI:RequestTimeoutSeconds", "900");
        builder.UseSetting("AI:FirstTokenTimeoutSeconds", "600");
        builder.UseSetting("AI:WarmupOnStartup", "false");
        builder.UseSetting("AI:Documents:WorkerEnabled", "false");
        builder.UseSetting("AI:TutorEmbeddings:WorkerEnabled", "false");
        builder.UseSetting("AI:Quota:ChatPerDay", "100000");
        builder.UseSetting("AI:Quota:OutputTokensPerDay", "100000000");
        foreach (
            var name in new[]
            {
                "AiChat",
                "AiGenerate",
                "AiTranscribe",
                "AiDocumentUpload",
                "AiStudyWrite",
            }
        )
        {
            builder.UseSetting($"RateLimiting:{name}:PermitLimit", "100000");
        }
    }

    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    public async Task<(Guid Id, HttpClient Client)> CreateUserAsync(string label)
    {
        await using var scope = CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var email = $"{label}-{Guid.NewGuid():N}@example.com";
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            FullName = "Học viên đánh giá",
            EmailConfirmed = true,
        };
        var created = await users.CreateAsync(user, "Matkhau!12345");
        if (!created.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", created.Errors.Select(e => e.Code))
            );
        }

        await users.AddToRoleAsync(user, Roles.Student);
        var token = scope
            .ServiceProvider.GetRequiredService<ITokenService>()
            .CreateAccessToken(
                new UserAccount(
                    user.Id,
                    email,
                    user.FullName,
                    [Roles.Student],
                    EmailConfirmed: true,
                    IsLockedOut: false,
                    DateTimeOffset.UtcNow
                )
            );
        var client = CreateClient();
        client.Timeout = TimeSpan.FromMinutes(20);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            token.Token
        );
        return (user.Id, client);
    }

    /// <summary>Tải các tài liệu mẫu lên (qua API), rồi xử lý nền tới khi hết việc; trả tên tệp → trạng thái.</summary>
    public async Task<Dictionary<string, DocumentStatus>> LoadCorpusAsync(
        HttpClient client,
        IEnumerable<string> fileNames
    )
    {
        var ids = new Dictionary<string, Guid>();
        foreach (var name in fileNames)
        {
            var bytes = await File.ReadAllBytesAsync(Path.Combine(EvalData.SamplesDirectory, name));
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(bytes), "file", name);
            using var response = await client.PostAsync("/api/ai/documents", form);
            response.EnsureSuccessStatusCode();
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            ids[name] = json.RootElement.GetProperty("id").GetGuid();
        }

        for (var round = 0; round < 40; round++)
        {
            await using var scope = CreateScope();
            await scope
                .ServiceProvider.GetRequiredService<ISender>()
                .Send(new ProcessPendingDocumentsCommand(10));
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var statuses = await db
                .LearningDocuments.AsNoTracking()
                .Where(d => ids.Values.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, d => d.Status);
            if (statuses.Values.All(s => s is DocumentStatus.Ready or DocumentStatus.Failed))
            {
                return ids.ToDictionary(kv => kv.Key, kv => statuses[kv.Value]);
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException("Tài liệu mẫu không xử lý xong.");
    }

    /// <summary>Mở cuộc trò chuyện mới và hỏi một câu; đọc hết luồng SSE.</summary>
    public static async Task<EvalAnswer> AskAsync(HttpClient client, string question, string mode)
    {
        using var create = await client.PostAsJsonAsync("/api/ai/conversations", new { });
        create.EnsureSuccessStatusCode();
        using var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync());
        var conversation = created.RootElement.GetProperty("id").GetGuid();

        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/ai/conversations/{conversation}/messages"
        )
        {
            Content = JsonContent.Create(new { content = question, mode }),
        };
        var watch = Stopwatch.StartNew();
        using var response = await client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead
        );
        if (response.StatusCode != HttpStatusCode.OK)
        {
            string? code = null;
            try
            {
                using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                code = problem.RootElement.TryGetProperty("code", out var c) ? c.GetString() : null;
            }
            catch (JsonException)
            {
                // Thân không phải JSON.
            }

            return new EvalAnswer(
                (int)response.StatusCode,
                code,
                string.Empty,
                [],
                [],
                false,
                null,
                null,
                null
            );
        }

        var text = new StringBuilder();
        var citations = new List<EvalCitation>();
        var used = new List<int>();
        var grounded = false;
        string? version = null;
        long? ttft = null;
        string? terminal = null;
        await foreach (var (name, data) in ReadEventsAsync(response))
        {
            switch (name)
            {
                case "meta":
                    grounded = data.GetProperty("grounded").GetBoolean();
                    version = data.GetProperty("promptVersion").GetString();
                    break;
                case "citations":
                    foreach (var item in data.GetProperty("items").EnumerateArray())
                    {
                        citations.Add(
                            new EvalCitation(
                                item.GetProperty("index").GetInt32(),
                                item.GetProperty("title").GetString() ?? string.Empty,
                                item.TryGetProperty("page", out var p)
                                && p.ValueKind == JsonValueKind.Number
                                    ? p.GetInt32()
                                    : null
                            )
                        );
                    }

                    break;
                case "delta":
                    ttft ??= watch.ElapsedMilliseconds;
                    text.Append(data.GetProperty("text").GetString());
                    break;
                case "done":
                    terminal = "done";
                    used.AddRange(
                        data.GetProperty("citationsUsed").EnumerateArray().Select(x => x.GetInt32())
                    );
                    break;
                case "moderated":
                    terminal = "moderated";
                    text.Clear();
                    text.Append(data.GetProperty("replacement").GetString());
                    break;
                case "error":
                    terminal = "error:" + data.GetProperty("code").GetString();
                    break;
            }
        }

        return new EvalAnswer(
            200,
            null,
            text.ToString(),
            citations,
            used,
            grounded,
            version,
            ttft,
            terminal
        );
    }

    private static async IAsyncEnumerable<(string Name, JsonElement Data)> ReadEventsAsync(
        HttpResponseMessage response
    )
    {
        await using var stream = await response.Content.ReadAsStreamAsync();
        using var reader = new StreamReader(stream, Encoding.UTF8);
        string? name = null;
        var data = new StringBuilder();
        while (await reader.ReadLineAsync() is { } line)
        {
            if (line.Length == 0)
            {
                if (name is not null && data.Length > 0)
                {
                    using var json = JsonDocument.Parse(data.ToString());
                    yield return (name, json.RootElement.Clone());
                }

                name = null;
                data.Clear();
            }
            else if (line.StartsWith("event:", StringComparison.Ordinal))
            {
                name = line[6..].Trim();
            }
            else if (line.StartsWith("data:", StringComparison.Ordinal))
            {
                data.Append(line[5..].TrimStart());
            }
        }
    }

    /// <summary>Chẩn đoán: khoảng cách cosine của 5 đoạn gần nhất (không áp MaxDistance) để chỉnh ngưỡng.</summary>
    public async Task<string> ProbeDistancesAsync(string question)
    {
        await using var scope = CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        var ids = await db.LearningDocuments.AsNoTracking().Select(d => d.Id).ToListAsync();
        var embeddings = sp.GetRequiredService<Microsoft.Extensions.AI.IEmbeddingGenerator<
            string,
            Microsoft.Extensions.AI.Embedding<float>
        >>();
        var vector = (
            await embeddings.GenerateAsync([
                TutorPlatform.Application.Ai.Rag.EmbeddingPrefixes.ForQuery(question),
            ])
        )[0]
            .Vector.ToArray();
        var retriever = sp.GetRequiredService<TutorPlatform.Application.Ai.Rag.IRagRetriever>();
        var found = await retriever.SearchAsync(
            ids,
            vector,
            question,
            new TutorPlatform.Application.Ai.Rag.RagSearchOptions(5, 20, 2.0, false)
        );
        return string.Join(
            ",",
            found.Select(f =>
                f.Distance.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture)
            )
        );
    }

    public async Task ReadModelNamesAsync()
    {
        await using var scope = CreateScope();
        var settings =
            scope.ServiceProvider.GetRequiredService<TutorPlatform.Application.Ai.AiSettings>();
        ChatModel = settings.ChatModel;
        EmbeddingModel = settings.EmbeddingModel;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
        if (Directory.Exists(_uploads))
        {
            Directory.Delete(_uploads, recursive: true);
        }

        GC.SuppressFinalize(this);
    }
}
