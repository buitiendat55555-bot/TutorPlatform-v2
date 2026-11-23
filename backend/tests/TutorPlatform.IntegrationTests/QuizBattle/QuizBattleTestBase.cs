using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.QuizBattle;

/// <summary>Dụng cụ chung cho test Quiz Battle: tạo học viên, gọi REST, đọc/ghi CSDL, nạp ngân hàng câu hỏi mẫu.</summary>
public abstract class QuizBattleTestBase(ApiFactory factory) : DatabaseTest(factory)
{
    protected const string Rest = "/api/quiz-battle";
    protected const string AdminRest = "/api/admin/quiz-battle/questions";

    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    private int _counter;

    public sealed record Student(Guid Id, string Name)
    {
        public string Token { get; set; } = string.Empty;
    }

    protected async Task<Student> StudentAsync(string? name = null)
    {
        name ??= $"Học viên {++_counter}";
        var id = await Factory.CreateUserAsync(
            $"qb{Guid.NewGuid():N}@example.com",
            Roles.Student,
            name
        );
        return new Student(id, name) { Token = Factory.TokenFor(id, Roles.Student) };
    }

    /// <summary>Cấp lại token (token cũ hết hạn khi test tiến đồng hồ giả hàng phút).</summary>
    protected void Refresh(Student student) =>
        student.Token = Factory.TokenFor(student.Id, Roles.Student);

    protected async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string? token,
        object? body = null
    )
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        using var client = Factory.CreateClient();
        return await client.SendAsync(request, Ct);
    }

    protected static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync(Ct);
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    protected async Task<JsonElement> OkAsync(
        HttpMethod method,
        string url,
        string token,
        object? body = null
    )
    {
        using var response = await SendAsync(method, url, token, body);
        var json = await ReadAsync(response);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, json.ToString());
        return json;
    }

    protected async Task<string> ErrorCodeAsync(
        HttpMethod method,
        string url,
        string? token,
        System.Net.HttpStatusCode expected,
        object? body = null
    )
    {
        using var response = await SendAsync(method, url, token, body);
        var json = await ReadAsync(response);
        response.StatusCode.ShouldBe(expected, json.ToString());
        return json.TryGetProperty("code", out var code) ? code.GetString()! : string.Empty;
    }

    protected Task<JsonElement> CreateMatchAsync(Student host, string? subjectKey = null) =>
        OkAsync(HttpMethod.Post, $"{Rest}/matches", host.Token, new { subjectKey });

    protected Task<JsonElement> JoinAsync(Student student, string code) =>
        OkAsync(HttpMethod.Post, $"{Rest}/matches/join", student.Token, new { code });

    protected Task<JsonElement> QuickAsync(Student student, string? subjectKey = null) =>
        OkAsync(HttpMethod.Post, $"{Rest}/matches/quick", student.Token, new { subjectKey });

    protected static Guid IdOf(JsonElement ticket) => ticket.GetProperty("matchId").GetGuid();

    protected static string CodeOf(JsonElement ticket) => ticket.GetProperty("code").GetString()!;

    protected async Task<T> WithDbAsync<T>(Func<AppDbContext, Task<T>> action)
    {
        await using var scope = Factory.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected Task<QuizBattleMatch> MatchAsync(Guid id) =>
        WithDbAsync(db => db.QuizBattleMatches.AsNoTracking().SingleAsync(m => m.Id == id, Ct));

    /// <summary>Tạo trận ĐÃ KẾT THÚC thẳng trong CSDL (dữ liệu nền cho bảng xếp hạng/lịch sử).</summary>
    protected async Task<Guid> FinishedMatchAsync(
        Student winner,
        Student loser,
        int winnerScore,
        int loserScore,
        DateTimeOffset? finishedAt = null,
        bool draw = false,
        QuizBattleEndReason reason = QuizBattleEndReason.Completed
    )
    {
        var now = finishedAt ?? Factory.Time.GetUtcNow();
        return await WithDbAsync(async db =>
        {
            var match = QuizBattleMatch.Create(
                QuizBattleCodes.NewCode(),
                winner.Id,
                null,
                false,
                5,
                now.AddMinutes(-5)
            );
            match.Start(now.AddMinutes(-4));
            if (reason == QuizBattleEndReason.Completed)
            {
                match.Finish(now);
            }
            else
            {
                match.Abandon(now, reason);
            }

            var a = QuizBattleParticipant.Create(match.Id, winner.Id, 1, now.AddMinutes(-5));
            var b = QuizBattleParticipant.Create(match.Id, loser.Id, 2, now.AddMinutes(-5));
            a.SetResult(winnerScore, winnerScore / 100, 1, !draw);
            b.SetResult(loserScore, loserScore / 100, draw ? 1 : 2, false);
            db.AddRange(match, a, b);
            await db.SaveChangesAsync(Ct);
            return match.Id;
        });
    }

    protected static string QuestionText(string subject, int n) => $"[test] {subject} #{n}";

    /// <summary>Nạp <paramref name="count"/> câu hỏi riêng cho môn (không phụ thuộc seed mẫu).</summary>
    protected async Task AddQuestionsAsync(string subject, int count)
    {
        await WithDbAsync(async db =>
        {
            for (var i = 0; i < count; i++)
            {
                db.QuizBattleQuestions.Add(
                    QuizBattleQuestion.Create(
                        subject,
                        null,
                        QuestionText(subject, i),
                        ["A", "B", "C", "D"],
                        i % 4,
                        "Vì thế."
                    )
                );
            }

            await db.SaveChangesAsync(Ct);
            return 0;
        });
    }
}
