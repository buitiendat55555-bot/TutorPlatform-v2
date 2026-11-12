using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

public class AiAdminOverviewTests(ApiFactory factory) : AiTestBase(factory)
{
    private const string Url = "/api/admin/ai/overview";

    [Fact]
    public async Task Anonymous_Returns401()
    {
        using var response = await Factory.CreateClient().GetAsync(Url, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("Tutor")]
    public async Task NonAdmin_Returns403(string role)
    {
        using var client = Factory.CreateAuthenticatedClient(role);

        using var response = await client.GetAsync(Url, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public async Task DaysOutOfRange_Returns400(int days)
    {
        using var client = Factory.CreateAuthenticatedClient("Admin");

        using var response = await client.GetAsync($"{Url}?days={days}", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Admin_Returns200_WithAggregatesOnly_NoContent()
    {
        using var student = await NewUserAsync();
        const string secret = "NOI-DUNG-RIENG-TU-KHONG-DUOC-LO";
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = Factory.Time.GetUtcNow();
            var conversation = AiConversation.Start(student.Id, secret, null, null, now);
            db.Add(conversation);
            AiMessageStatus[] statuses =
            [
                AiMessageStatus.Completed,
                AiMessageStatus.Completed,
                AiMessageStatus.Moderated,
                AiMessageStatus.Failed,
                AiMessageStatus.Cancelled,
            ];
            var ttft = 100L;
            foreach (var status in statuses)
            {
                db.Add(
                    AiMessage.FromAssistant(
                        Guid.CreateVersion7(),
                        conversation.Id,
                        AiMode.Hint,
                        secret,
                        status,
                        "v1",
                        "fake",
                        10,
                        20,
                        ttft += 100,
                        500,
                        now
                    )
                );
            }

            db.AiMessages.Add(AiMessage.FromUser(conversation.Id, AiMode.Hint, secret, now));
            db.Add(
                LearningDocument.CreateNote(
                    student.Id,
                    null,
                    secret,
                    secret,
                    new string((char)97, 64),
                    now
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        using var admin = Factory.CreateAuthenticatedClient("Admin");
        using var response = await admin.GetAsync($"{Url}?days=3", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var raw = await response.Content.ReadAsStringAsync(Ct);
        raw.ShouldNotContain(secret);
        var json = JsonDocument.Parse(raw).RootElement;
        json.GetProperty("days").GetInt32().ShouldBe(3);
        json.GetProperty("requests").GetInt32().ShouldBe(5);
        json.GetProperty("completed").GetInt32().ShouldBe(2);
        json.GetProperty("moderated").GetInt32().ShouldBe(1);
        json.GetProperty("failed").GetInt32().ShouldBe(1);
        json.GetProperty("cancelled").GetInt32().ShouldBe(1);
        json.GetProperty("ttft").GetProperty("samples").GetInt32().ShouldBe(5);
        json.GetProperty("ttft").GetProperty("p50Ms").GetInt64().ShouldBe(400);
        json.GetProperty("ttft").GetProperty("p95Ms").GetInt64().ShouldBe(600);
        var perDay = json.GetProperty("perDay");
        perDay.GetArrayLength().ShouldBe(3);
        perDay[2].GetProperty("requests").GetInt32().ShouldBe(5);
        perDay[2].GetProperty("outputTokens").GetInt64().ShouldBe(100);
        perDay[0].GetProperty("requests").GetInt32().ShouldBe(0);
        json.GetProperty("documents").GetProperty("pending").GetInt32().ShouldBe(1);
        json.GetProperty("health").GetProperty("chatModel").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Admin_NoData_ReturnsZerosAndNullTtft()
    {
        using var admin = Factory.CreateAuthenticatedClient("Admin");

        var json = await admin.GetFromJsonAsync<JsonElement>(Url, Ct);

        json.GetProperty("days").GetInt32().ShouldBe(7);
        json.GetProperty("perDay").GetArrayLength().ShouldBe(7);
        json.GetProperty("requests").GetInt32().ShouldBe(0);
        json.GetProperty("ttft").GetProperty("p50Ms").ValueKind.ShouldBe(JsonValueKind.Null);
    }
}
