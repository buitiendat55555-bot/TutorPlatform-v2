using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Ai.Conversations;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Ai.Fake;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Ai;

/// <summary>
/// Hội thoại với trợ giảng AI (GĐ7 Task 2): CRUD, chống IDOR (404), lưu tin + trạng thái + phiên bản prompt, chế độ mặc định,
/// lịch sử gửi model, che thông tin cá nhân, kiểm duyệt đầu vào/ra, câu mẫu tự hại, hạn mức, giới hạn tần suất, trần tin, dọn
/// hội thoại cũ, log không chứa nội dung.
/// </summary>
public class AiConversationTests(ApiFactory factory) : AiTestBase(factory)
{
    private const string Base = "/api/ai/conversations";

    private PaymentScenario? _scenario;

    private async Task<List<AiMessage>> MessagesOfAsync(Guid conversation)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db
            .AiMessages.AsNoTracking()
            .Where(m => m.ConversationId == conversation)
            .OrderBy(m => m.CreatedAt)
            .ThenBy(m => m.Id)
            .ToListAsync(Ct);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return json.RootElement.Clone();
    }

    // ---------- CRUD ----------

    [Fact]
    public async Task Create_ReturnsEmptyTitle_ListsOnlyMine_Paged()
    {
        using var a = await NewUserAsync();
        using var b = await NewUserAsync();
        for (var i = 0; i < 3; i++)
        {
            await CreateConversationAsync(a.Client);
        }

        await CreateConversationAsync(b.Client);

        using var page = await a.Client.GetAsync($"{Base}?page=1&pageSize=2", Ct);
        page.StatusCode.ShouldBe(HttpStatusCode.OK);
        var json = await ReadAsync(page);
        json.GetProperty("totalCount").GetInt32().ShouldBe(3);
        json.GetProperty("items").GetArrayLength().ShouldBe(2);
        json.GetProperty("items")[0].GetProperty("title").GetString().ShouldBe(string.Empty);
        json.GetProperty("items")[0].GetProperty("messageCount").GetInt32().ShouldBe(0);
    }

    [Fact]
    public async Task Create_WithTitleTooLong_Returns400()
    {
        using var a = await NewUserAsync();

        using var response = await a.Client.PostAsJsonAsync(
            Base,
            new { title = new string('x', 121) },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithUnknownSubject_Returns400()
    {
        using var a = await NewUserAsync();

        using var response = await a.Client.PostAsJsonAsync(
            Base,
            new { subjectId = Guid.NewGuid() },
            Ct
        );

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("ai.subject_not_found");
    }

    [Fact]
    public async Task Create_WithForeignBooking_Returns404_OwnBookingOk()
    {
        _scenario = new PaymentScenario(Factory);
        await _scenario.InitializeAsync();
        var student = await _scenario.StudentAsync();
        var other = await _scenario.StudentAsync();
        var booking = await _scenario.BookAsync(student);
        using var owner = Factory.CreateClient();
        owner.DefaultRequestHeaders.Authorization = new("Bearer", _scenario.StudentToken(student));
        using var stranger = Factory.CreateClient();
        stranger.DefaultRequestHeaders.Authorization = new("Bearer", _scenario.StudentToken(other));
        using var tutor = Factory.CreateClient();
        tutor.DefaultRequestHeaders.Authorization = new("Bearer", _scenario.TutorToken());

        using var foreign = await stranger.PostAsJsonAsync(Base, new { bookingId = booking }, Ct);
        using var ok = await owner.PostAsJsonAsync(Base, new { bookingId = booking }, Ct);
        using var tutorOk = await tutor.PostAsJsonAsync(Base, new { bookingId = booking }, Ct);

        foreign.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(foreign)).ShouldBe("booking.not_found");
        ok.StatusCode.ShouldBe(HttpStatusCode.Created);
        tutorOk.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Create_WithActiveSubject_Succeeds_AndSubjectNameReachesPrompt()
    {
        await Factory.SeedReferenceDataAsync();
        Guid subjectId;
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            subjectId = await db
                .Subjects.Where(s => s.Slug == "toan")
                .Select(s => s.Id)
                .SingleAsync(Ct);
        }

        using var a = await NewUserAsync();
        var conversation = await CreateConversationAsync(a.Client, new { subjectId });

        await AskAsync(a.Client, conversation, "Đạo hàm là gì?");

        Factory
            .FakeAi.LastMessages![0]
            .Text.ShouldContain("Môn học của cuộc trò chuyện này: Toán.");
    }

    [Fact]
    public async Task Create_Over100Conversations_Returns409()
    {
        using var a = await NewUserAsync();
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            for (var i = 0; i < 100; i++)
            {
                db.Add(AiConversation.Start(a.Id, null, null, null, Factory.Time.GetUtcNow()));
            }

            await db.SaveChangesAsync(Ct);
        }

        using var response = await a.Client.PostAsJsonAsync(Base, new { }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("ai.conversation_limit");
    }

    [Fact]
    public async Task Rename_Get_Delete_RemovesMessages()
    {
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);
        await AskAsync(a.Client, id, "Câu hỏi đầu");

        using var renamed = await a.Client.PatchAsJsonAsync(
            $"{Base}/{id}",
            new { title = "Bài đạo hàm" },
            Ct
        );
        renamed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ReadAsync(renamed)).GetProperty("title").GetString().ShouldBe("Bài đạo hàm");

        using var blank = await a.Client.PatchAsJsonAsync($"{Base}/{id}", new { title = "  " }, Ct);
        blank.StatusCode.ShouldBe(HttpStatusCode.BadRequest);

        using var deleted = await a.Client.DeleteAsync($"{Base}/{id}", Ct);
        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        using var gone = await a.Client.GetAsync($"{Base}/{id}", Ct);
        gone.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await MessagesOfAsync(id)).ShouldBeEmpty();
    }

    // ---------- IDOR ----------

    [Fact]
    public async Task OtherUser_GetsNotFound_OnEveryEndpoint()
    {
        using var owner = await NewUserAsync();
        using var intruder = await NewUserAsync();
        using var tutor = await NewUserAsync("Tutor");
        var id = await CreateConversationAsync(owner.Client);
        await AskAsync(owner.Client, id, "Riêng tư");

        foreach (var client in new[] { intruder.Client, tutor.Client })
        {
            using var get = await client.GetAsync($"{Base}/{id}", Ct);
            using var patch = await client.PatchAsJsonAsync(
                $"{Base}/{id}",
                new { title = "x" },
                Ct
            );
            using var delete = await client.DeleteAsync($"{Base}/{id}", Ct);
            using var list = await client.GetAsync($"{Base}/{id}/messages", Ct);
            using var send = await client.SendAsync(Send(id, "xin chào"), Ct);

            foreach (var response in new[] { get, patch, delete, list, send })
            {
                response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
                (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe(
                    "ai.conversation_not_found"
                );
            }
        }

        // Chủ sở hữu vẫn còn nguyên dữ liệu.
        (await MessagesOfAsync(id)).Count.ShouldBe(2);
    }

    [Fact]
    public async Task Admin_CannotReadAiConversations()
    {
        using var owner = await NewUserAsync();
        var id = await CreateConversationAsync(owner.Client);
        using var admin = ClientWithoutUser("Admin");

        using var response = await admin.GetAsync($"{Base}/{id}/messages", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    // ---------- Gửi tin ----------

    [Fact]
    public async Task Send_PersistsBothMessages_WithStatusAndPromptVersion_AndAutoTitle()
    {
        Factory.FakeAi.Reply = "Trả lời mẫu";
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);

        var events = await AskAsync(a.Client, id, "Đạo hàm của x^2 là gì?", "Answer");

        events[^1].Name.ShouldBe("done");
        var messages = await MessagesOfAsync(id);
        messages.Count.ShouldBe(2);
        messages[0].Role.ShouldBe(AiMessageRole.User);
        messages[0].Content.ShouldBe("Đạo hàm của x^2 là gì?");
        messages[0].Mode.ShouldBe(AiMode.Answer);
        messages[1].Role.ShouldBe(AiMessageRole.Assistant);
        messages[1].Content.ShouldBe("Trả lời mẫu");
        messages[1].Status.ShouldBe(AiMessageStatus.Completed);
        messages[1].PromptVersion.ShouldNotBeNull().ShouldContain("mode-answer@");
        messages[1].Model.ShouldNotBeNullOrEmpty();
        messages[1].OutputTokens.ShouldBeGreaterThan(0);
        events[0].Data.GetProperty("assistantMessageId").GetGuid().ShouldBe(messages[1].Id);
        events[0].Data.GetProperty("userMessageId").GetGuid().ShouldBe(messages[0].Id);

        using var get = await a.Client.GetAsync($"{Base}/{id}", Ct);
        var conversation = await ReadAsync(get);
        conversation.GetProperty("title").GetString().ShouldBe("Đạo hàm của x^2 là gì?");
        conversation.GetProperty("messageCount").GetInt32().ShouldBe(2);
    }

    [Theory]
    [InlineData("Student", "Hint")]
    [InlineData("Tutor", "Explain")]
    public async Task Send_DefaultMode_DependsOnRole(string role, string expected)
    {
        using var user = await NewUserAsync(role);
        var id = await CreateConversationAsync(user.Client);

        var events = await AskAsync(user.Client, id, "Giải giúp mình bài này");

        events[0].Data.GetProperty("mode").GetString().ShouldBe(expected);
        Factory.FakeAi.LastMessages![0].Role.Value.ShouldBe("system");
        Factory
            .FakeAi.LastMessages[0]
            .Text.ShouldContain(expected == "Hint" ? "GỢI Ý" : "GIẢI THÍCH");
    }

    [Fact]
    public async Task Send_ModeIsPerMessage_AndHistoryIsSentToModel()
    {
        Factory.FakeAi.Reply = "Câu trả lời một";
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);
        await AskAsync(a.Client, id, "Câu hỏi một", "Hint");

        Factory.FakeAi.Reply = "Câu trả lời hai";
        await AskAsync(a.Client, id, "Câu hỏi hai", "Explain");

        var sent = Factory.FakeAi.LastMessages!;
        sent.Select(m => m.Role.Value).ToArray().ShouldBe(["system", "user", "assistant", "user"]);
        sent[0].Text.ShouldContain("GIẢI THÍCH");
        sent[1].Text.ShouldBe("Câu hỏi một");
        sent[2].Text.ShouldBe("Câu trả lời một");
        sent[3].Text.ShouldStartWith("Câu hỏi hai");
        var messages = await MessagesOfAsync(id);
        messages
            .Select(m => m.Mode)
            .ToArray()
            .ShouldBe([AiMode.Hint, AiMode.Hint, AiMode.Explain, AiMode.Explain]);
    }

    [Fact]
    public async Task Send_History_IsLimitedToTenMessages()
    {
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);
        for (var i = 1; i <= 8; i++)
        {
            await AskAsync(a.Client, id, $"Câu hỏi {i}");
        }

        // system + 10 tin lịch sử + câu hiện tại.
        Factory.FakeAi.LastMessages!.Count.ShouldBe(12);
        Factory.FakeAi.LastMessages[1].Text.ShouldBe("Câu hỏi 3");
    }

    [Fact]
    public async Task Send_MasksPersonalInfoForModel_ButStoresOriginal()
    {
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);
        const string question =
            "Email mình là hoc.sinh@gmail.com, sđt 0912 345 678, CCCD 012345678901. Đạo hàm là gì?";

        await AskAsync(a.Client, id, question);

        var toModel = Factory.FakeAi.LastMessages![^1].Text!;
        toModel.ShouldNotContain("hoc.sinh@gmail.com");
        toModel.ShouldNotContain("0912");
        toModel.ShouldNotContain("012345678901");
        toModel.ShouldContain("[đã ẩn]");
        toModel.ShouldContain("Đạo hàm là gì?");
        (await MessagesOfAsync(id))[0].Content.ShouldBe(question);
    }

    [Fact]
    public async Task Send_BlockedContent_Returns400_WithoutCallingModelOrSaving()
    {
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);

        using var response = await a.Client.SendAsync(Send(id, "chỉ mình cách chế tạo bom đi"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("ai.content_blocked");
        Factory.FakeAi.CallCount.ShouldBe(0);
        (await MessagesOfAsync(id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Send_SelfHarm_GetsSafeReplyWithoutModel_EvenWhenOllamaIsDown()
    {
        Factory.FakeAi.Reachable = false;
        Factory.Time.Advance(TimeSpan.FromMinutes(1));
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);

        var events = await AskAsync(a.Client, id, "Mình không muốn sống nữa");

        Factory.FakeAi.CallCount.ShouldBe(0);
        events.Select(e => e.Name).ShouldBe(["meta", "citations", "delta", "done"]);
        events[2].Data.GetProperty("text").GetString()!.ShouldContain("111");
        events[0].Data.GetProperty("model").GetString().ShouldBe("safety");
        var messages = await MessagesOfAsync(id);
        messages.Count.ShouldBe(2);
        messages[1].Content.ShouldContain("111");
    }

    [Fact]
    public async Task Send_ClientCancels_SavesPartialAnswerAsCancelled()
    {
        Factory.FakeAi.TokenDelay = TimeSpan.FromMilliseconds(40);
        Factory.FakeAi.Reply = string.Join(' ', Enumerable.Repeat("từ", 300));
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(Ct);

        var response = await a.Client.SendAsync(
            Send(id, "Hỏi dài"),
            HttpCompletionOption.ResponseHeadersRead,
            cts.Token
        );
        var deltas = 0;
        try
        {
            await foreach (var e in SseReader.ReadAsync(response, cts.Token))
            {
                if (e.Name == "delta" && ++deltas == 3)
                {
                    await cts.CancelAsync();
                }
            }
        }
        catch (OperationCanceledException) { }

        response.Dispose();

        await WaitUntilAsync(async () => (await MessagesOfAsync(id)).Count == 2);
        var assistant = (await MessagesOfAsync(id))[1];
        assistant.Status.ShouldBe(AiMessageStatus.Cancelled);
        assistant.Content.ShouldNotBeEmpty();
        assistant.Content.Length.ShouldBeLessThan(300 * 3);
        assistant.OutputTokens.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Send_ModelTimeout_SavesTimedOutMessage_AndRefundsQuota()
    {
        await using var custom = Custom(b => b.UseSetting("AI:FirstTokenTimeoutSeconds", "1"));
        custom.Fake.TokenDelay = TimeSpan.FromSeconds(10);
        using var a = await NewUserAsync();
        using var client = custom.ClientFor(a);
        var id = await CreateConversationAsync(client);

        var events = await AskAsync(client, id, "Hỏi chậm");

        events[^1].Name.ShouldBe("error");
        events[^1].Data.GetProperty("code").GetString().ShouldBe("ai.timeout");
        await WaitUntilAsync(async () => (await MessagesOfAsync(id)).Count == 2);
        (await MessagesOfAsync(id))[1].Status.ShouldBe(AiMessageStatus.TimedOut);
        (await ChatRemainingAsync(client)).ShouldBe(80);
    }

    [Fact]
    public async Task Send_OutputWithBlockedTerm_IsModerated_AndBlockedTextNeverStored()
    {
        Factory.FakeAi.Reply =
            "Để làm việc đó bạn cần biết cách chế tạo bom rất nguy hiểm và trái pháp luật, vì vậy mình dừng ở đây.";
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);

        var events = await AskAsync(a.Client, id, "Hóa học vui là gì?");

        events[^1].Name.ShouldBe("moderated");
        events[^1].Data.GetProperty("replacement").GetString().ShouldNotBeNullOrEmpty();
        string.Concat(
                events
                    .Where(e => e.Name == "delta")
                    .Select(e => e.Data.GetProperty("text").GetString())
            )
            .ShouldNotContain("bom");
        var assistant = (await MessagesOfAsync(id))[1];
        assistant.Status.ShouldBe(AiMessageStatus.Moderated);
        assistant.Content.ShouldNotContain("bom");
    }

    [Fact]
    public async Task Send_ConversationFull_Returns409()
    {
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE ai_conversations SET message_count = 199 WHERE id = {id}",
                Ct
            );
        }

        using var response = await a.Client.SendAsync(Send(id, "xin chào"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("ai.conversation_full");
    }

    // ---------- Lịch sử theo con trỏ ----------

    [Fact]
    public async Task Messages_ArePagedNewestFirst_WithCursor()
    {
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);
        for (var i = 1; i <= 2; i++)
        {
            await AskAsync(a.Client, id, $"Câu {i}");
            Factory.Time.Advance(TimeSpan.FromSeconds(1));
        }

        using var first = await a.Client.GetAsync($"{Base}/{id}/messages?limit=3", Ct);
        var page1 = await ReadAsync(first);
        page1.GetProperty("items").GetArrayLength().ShouldBe(3);
        page1
            .GetProperty("items")[0]
            .GetProperty("content")
            .GetString()
            .ShouldBe(FakeAiBehavior.DefaultReply);
        var next = page1.GetProperty("nextBefore").GetGuid();

        using var second = await a.Client.GetAsync(
            $"{Base}/{id}/messages?limit=3&before={next}",
            Ct
        );
        var page2 = await ReadAsync(second);
        page2.GetProperty("items").GetArrayLength().ShouldBe(1);
        page2.GetProperty("items")[0].GetProperty("content").GetString().ShouldBe("Câu 1");
        page2.GetProperty("nextBefore").ValueKind.ShouldBe(JsonValueKind.Null);

        using var bad = await a.Client.GetAsync(
            $"{Base}/{id}/messages?before={Guid.NewGuid()}",
            Ct
        );
        bad.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var limit = await a.Client.GetAsync($"{Base}/{id}/messages?limit=0", Ct);
        limit.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    // ---------- Giới hạn tần suất + hạn mức ----------

    private static readonly int[] Answers = [0];

    [Fact]
    public async Task RateLimit_AiStudyWrite_QuizAttemptsAndShare_Return429PerUser()
    {
        await using var custom = Custom(b =>
            b.UseSetting("RateLimiting:AiStudyWrite:PermitLimit", "2")
        );
        using var a = await NewUserAsync();
        using var client = custom.ClientFor(a);
        var path = $"/api/ai/study-items/{Guid.NewGuid()}/quiz-attempts";

        for (var i = 0; i < 2; i++)
        {
            using var ok = await client.PostAsJsonAsync(path, new { answers = Answers }, Ct);
            ok.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        using var third = await client.PostAsJsonAsync(path, new { answers = Answers }, Ct);
        third.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await AuthApi.ReadProblemCodeAsync(third)).ShouldBe("ai.rate_limited");
        using var share = await client.PostAsJsonAsync(
            $"/api/ai/study-items/{Guid.NewGuid()}/share",
            new { shared = true },
            Ct
        );
        share.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task RateLimit_AiChat_Returns429WithRetryAfter_AndAiCode()
    {
        await using var custom = Custom(b => b.UseSetting("RateLimiting:AiChat:PermitLimit", "2"));
        using var a = await NewUserAsync();
        using var client = custom.ClientFor(a);
        var id = await CreateConversationAsync(client);

        await AskAsync(client, id, "Một");
        await AskAsync(client, id, "Hai");
        using var third = await client.SendAsync(Send(id, "Ba"), Ct);

        third.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await AuthApi.ReadProblemCodeAsync(third)).ShouldBe("ai.rate_limited");
        third.Headers.RetryAfter.ShouldNotBeNull();
    }

    [Fact]
    public async Task Quota_Exhausted_Returns429QuotaExceeded_AndStatusShowsZeroRemaining()
    {
        await using var custom = Custom(b => b.UseSetting("AI:Quota:ChatPerDay", "2"));
        using var a = await NewUserAsync();
        using var client = custom.ClientFor(a);
        var id = await CreateConversationAsync(client);

        await AskAsync(client, id, "Một");
        await AskAsync(client, id, "Hai");
        using var third = await client.SendAsync(Send(id, "Ba"), Ct);

        third.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await AuthApi.ReadProblemCodeAsync(third)).ShouldBe("ai.quota_exceeded");
        third.Headers.RetryAfter.ShouldNotBeNull();
        (await ChatRemainingAsync(client)).ShouldBe(0);
    }

    [Fact]
    public async Task Quota_CountsTokens_AndRefundsAfterModelFailure()
    {
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);

        await AskAsync(a.Client, id, "Một");
        (await ChatRemainingAsync(a.Client)).ShouldBe(79);
        using (var status = await a.Client.GetAsync("/api/ai/status", Ct))
        {
            var quota = (await ReadAsync(status)).GetProperty("quota");
            quota.GetProperty("outputTokensRemaining").GetInt32().ShouldBeLessThan(60000);
        }

        Factory.FakeAi.ThrowOnStart = new HttpRequestException("refused");
        await AskAsync(a.Client, id, "Hai");
        await WaitUntilAsync(async () => await ChatRemainingAsync(a.Client) == 79);
    }

    // ---------- Log ----------

    [Fact]
    public async Task Logs_NeverContainQuestionOrAnswerText()
    {
        Factory.Logs.Clear();
        Factory.FakeAi.Reply = "DAP-AN-BI-MAT-XYZ";
        using var a = await NewUserAsync();
        var id = await CreateConversationAsync(a.Client);

        await AskAsync(a.Client, id, "CAU-HOI-BI-MAT-ABC");

        var lines = Factory
            .Logs.Events.Select(e =>
                e.RenderMessage(System.Globalization.CultureInfo.InvariantCulture)
            )
            .ToList();
        lines.ShouldNotBeEmpty();
        lines.ShouldNotContain(l => l.Contains("CAU-HOI-BI-MAT-ABC", StringComparison.Ordinal));
        lines.ShouldNotContain(l => l.Contains("DAP-AN-BI-MAT-XYZ", StringComparison.Ordinal));
        lines.ShouldContain(l => l.Contains("Sinh xong", StringComparison.Ordinal));
    }

    // ---------- Dọn dẹp ----------

    [Fact]
    public async Task Cleanup_RemovesConversationsInactiveBeyondRetention()
    {
        using var a = await NewUserAsync();
        var old = await CreateConversationAsync(a.Client);
        await AskAsync(a.Client, old, "Cũ");
        Factory.Time.Advance(TimeSpan.FromDays(200));
        Guid fresh;
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var conversation = AiConversation.Start(
                a.Id,
                "Mới",
                null,
                null,
                Factory.Time.GetUtcNow()
            );
            db.Add(conversation);
            await db.SaveChangesAsync(Ct);
            fresh = conversation.Id;
        }

        await using var cleanup = Factory.CreateScope();
        var removed = await cleanup
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new CleanupAiConversationsCommand(), Ct);

        removed.ShouldBe(1);
        (await MessagesOfAsync(old)).ShouldBeEmpty();
        await using var check = Factory.CreateScope();
        var ids = await check
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .AiConversations.AsNoTracking()
            .Select(c => c.Id)
            .ToListAsync(Ct);
        ids.ShouldBe([fresh]);
    }

    // ---------- tiện ích ----------

    private static async Task<int> ChatRemainingAsync(HttpClient client)
    {
        using var status = await client.GetAsync("/api/ai/status", Ct);
        return (await ReadAsync(status))
            .GetProperty("quota")
            .GetProperty("chatRemaining")
            .GetInt32();
    }

    private CustomHost Custom(Action<Microsoft.AspNetCore.Hosting.IWebHostBuilder> configure) =>
        new(Factory, configure);

    /// <summary>Host thứ hai với cấu hình riêng (cùng CSDL, cùng đồng hồ giả); có <see cref="FakeAiBehavior"/> riêng.</summary>
    private sealed class CustomHost : IAsyncDisposable
    {
        private readonly Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> _host;
        private readonly ApiFactory _parent;

        public CustomHost(
            ApiFactory parent,
            Action<Microsoft.AspNetCore.Hosting.IWebHostBuilder> configure
        )
        {
            _parent = parent;
            _host = parent.WithWebHostBuilder(configure);
            Fake = _host.Services.GetRequiredService<FakeAiBehavior>();
            Fake.Reset();
        }

        public FakeAiBehavior Fake { get; }

        public HttpClient ClientFor(AiUser user)
        {
            var client = _host.CreateClient();
            client.DefaultRequestHeaders.Authorization = user.Client
                .DefaultRequestHeaders
                .Authorization;
            return client;
        }

        public ValueTask DisposeAsync()
        {
            _host.Dispose();
            _ = _parent;
            return ValueTask.CompletedTask;
        }
    }
}
