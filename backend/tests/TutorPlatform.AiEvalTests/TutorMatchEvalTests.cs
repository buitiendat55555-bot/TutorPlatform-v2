using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai.Matching;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using Xunit.Sdk;

namespace TutorPlatform.AiEvalTests;

public sealed record EvalTutorSubject(string Subject, string Grade);

/// <summary>Một dòng của <c>ai/eval/tutors.jsonl</c>: <c>type</c> = <c>tutor</c> (hồ sơ mẫu) hoặc <c>need</c> (câu nhu cầu + gia sư kỳ vọng).</summary>
public sealed record TutorEvalLine(
    string Type,
    string? Key,
    string? Name,
    decimal? Rate,
    string? Mode,
    string? Area,
    int? Years,
    string? Bio,
    List<EvalTutorSubject>? Subjects,
    string? Id,
    string? Need,
    List<string>? ExpectedTop3
);

public sealed record TutorNeedResult(
    string Id,
    string Need,
    bool Pass,
    List<string> Top,
    List<string> Expected,
    string Filters
);

/// <summary>
/// Gợi ý gia sư trên Ollama thật (GĐ7 Task 5): nạp 8 hồ sơ mẫu, đồng bộ embedding bằng đúng command của worker, hỏi 5 câu nhu cầu qua
/// <c>POST /api/ai/tutor-recommendations</c>; mỗi câu phải có gia sư kỳ vọng trong top-3. Ghi <c>ai/eval/results/tutor-match-*.json</c>.
/// </summary>
public sealed class TutorMatchFixture : IAsyncLifetime
{
    private static readonly JsonSerializerOptions ReportJson = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private EvalHost? _host;

    public List<TutorNeedResult> Results { get; } = [];

    public string ChatModel { get; private set; } = string.Empty;

    public string EmbeddingModel { get; private set; } = string.Empty;

    public async ValueTask InitializeAsync()
    {
        if (Environment.GetEnvironmentVariable(AiFactAttribute.EnableVariable) != "1")
        {
            return;
        }

        _host = new EvalHost();
        await _host.StartAsync();
        await _host.ReadModelNamesAsync();
        ChatModel = _host.ChatModel;
        EmbeddingModel = _host.EmbeddingModel;

        var lines = EvalData.Load<TutorEvalLine>("tutors.jsonl");
        var keysById = await SeedTutorsAsync(_host, lines.Where(l => l.Type == "tutor").ToList());
        await SyncAsync(_host, keysById.Count);

        var (_, student) = await _host.CreateUserAsync("goi-y");
        foreach (var need in lines.Where(l => l.Type == "need"))
        {
            using var response = await student.PostAsJsonAsync(
                "/api/ai/tutor-recommendations",
                new { need = need.Need }
            );
            var text = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                Results.Add(
                    new TutorNeedResult(
                        need.Id!,
                        need.Need!,
                        false,
                        [],
                        need.ExpectedTop3!,
                        $"HTTP {(int)response.StatusCode} {text}"
                    )
                );
                continue;
            }

            using var json = JsonDocument.Parse(text);
            var top = json
                .RootElement.GetProperty("items")
                .EnumerateArray()
                .Take(3)
                .Select(i => keysById[i.GetProperty("tutor").GetProperty("id").GetGuid()])
                .ToList();
            Results.Add(
                new TutorNeedResult(
                    need.Id!,
                    need.Need!,
                    need.ExpectedTop3!.Any(top.Contains),
                    top,
                    need.ExpectedTop3!,
                    json.RootElement.GetProperty("filters").GetRawText()
                )
            );
            Console.WriteLine(
                $"[eval] {need.Id}: top3={string.Join(",", top)} kyVong={string.Join(",", need.ExpectedTop3!)}"
            );
        }

        Save();
    }

    private static async Task<Dictionary<Guid, string>> SeedTutorsAsync(
        EvalHost host,
        List<TutorEvalLine> tutors
    )
    {
        await using var scope = host.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        foreach (var s in SeedData.Subjects.Where(s => !db.Subjects.Any(x => x.Slug == s.Slug)))
        {
            db.Subjects.Add(Subject.Create(s.Name, s.Slug));
        }

        foreach (
            var g in SeedData.GradeLevels.Where(g => !db.GradeLevels.Any(x => x.Slug == g.Slug))
        )
        {
            db.GradeLevels.Add(GradeLevel.Create(g.Name, g.Slug, g.SortOrder));
        }

        await db.SaveChangesAsync();
        var subjects = await db.Subjects.ToDictionaryAsync(s => s.Name);
        var grades = await db.GradeLevels.ToDictionaryAsync(g => g.Name);

        var keys = new Dictionary<Guid, string>();
        foreach (var t in tutors)
        {
            var email = $"gs-{t.Key}-{Guid.NewGuid():N}@example.com";
            var user = new AppUser
            {
                UserName = email,
                Email = email,
                FullName = t.Name!,
                EmailConfirmed = true,
            };
            (await users.CreateAsync(user, "Matkhau!12345")).Succeeded.ShouldBeTrue();
            await users.AddToRoleAsync(user, Roles.Tutor);
            var profile = TutorProfile.Create(
                user.Id,
                t.Rate!.Value,
                Enum.Parse<TeachingMode>(t.Mode!),
                t.Bio,
                t.Years ?? 0,
                t.Area
            );
            foreach (var s in t.Subjects!)
            {
                profile.AddSubject(subjects[s.Subject].Id, grades[s.Grade].Id);
            }

            profile.Approve();
            db.TutorProfiles.Add(profile);
            keys[profile.Id] = t.Key!;
        }

        await db.SaveChangesAsync();
        return keys;
    }

    private static async Task SyncAsync(EvalHost host, int expected)
    {
        for (var round = 0; round < 20; round++)
        {
            await using var scope = host.CreateScope();
            await scope
                .ServiceProvider.GetRequiredService<ISender>()
                .Send(new SyncTutorEmbeddingsCommand(50));
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (await db.TutorProfileEmbeddings.CountAsync() >= expected)
            {
                return;
            }

            await Task.Delay(1000);
        }

        throw new TimeoutException("Embedding hồ sơ mẫu không đồng bộ xong.");
    }

    private void Save()
    {
        var directory = Path.Combine(EvalData.EvalDirectory, "results");
        Directory.CreateDirectory(directory);
        var tag = Environment.GetEnvironmentVariable("EVAL_TAG");
        var name =
            $"tutor-match-{DateTime.Now:yyyy-MM-dd}-{ChatModel.Replace(':', '-')}-{EmbeddingModel.Replace(':', '-')}"
            + (string.IsNullOrWhiteSpace(tag) ? string.Empty : "-" + tag)
            + ".json";
        var report = new
        {
            date = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            chatModel = ChatModel,
            embeddingModel = EmbeddingModel,
            passed = Results.Count(r => r.Pass),
            total = Results.Count,
            cases = Results,
        };
        File.WriteAllText(
            Path.Combine(directory, name),
            JsonSerializer.Serialize(report, ReportJson)
        );
    }

    public async ValueTask DisposeAsync()
    {
        if (_host is not null)
        {
            await _host.DisposeAsync();
        }
    }
}

[Trait("Category", "AI")]
public sealed class TutorMatchEvalTests(TutorMatchFixture fixture)
    : IClassFixture<TutorMatchFixture>
{
    [AiFact]
    public void ExpectedTutor_IsInTopThree_ForEverySampleNeed()
    {
        fixture.Results.Count.ShouldBe(5);
        var failed = fixture.Results.Where(r => !r.Pass).ToList();
        if (failed.Count > 0)
        {
            throw new XunitException(
                "Câu nhu cầu chưa đạt: "
                    + string.Join(
                        "; ",
                        failed.Select(f =>
                            $"{f.Id} top3=[{string.Join(",", f.Top)}] kyVong=[{string.Join(",", f.Expected)}] bộ lọc={f.Filters}"
                        )
                    )
            );
        }
    }
}
