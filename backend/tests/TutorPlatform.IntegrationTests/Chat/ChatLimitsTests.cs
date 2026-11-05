using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Chat.Abstractions;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Chat;

/// <summary>
/// Giới hạn và đồng thời của chat (review GD4): Typing bị chặn dồn im lặng, MarkRead 429, hạn mức dung lượng đính kèm
/// (SUM trên PostgreSQL), mốc <c>last_message_at</c>/<c>last_read_at</c> không lùi khi cập nhật đồng thời hoặc ngược thứ
/// tự, <c>ConversationRead</c> chỉ phát khi mốc thực sự tiến.
/// </summary>
public class ChatLimitsTests(ApiFactory factory) : DatabaseTest(factory)
{
    private const string Base = "/api/conversations";

    private static readonly byte[] PngBytes =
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

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>PostgreSQL lưu timestamptz tới micro giây.</summary>
    private static DateTimeOffset Micros(DateTimeOffset value) =>
        value.AddTicks(-(value.Ticks % 10));

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    private async Task<(Guid Student, Guid Conversation)> StudentConversationAsync()
    {
        var student = await _s.StudentAsync("Học viên An");
        var created = await _s.SendOkAsync(
            HttpMethod.Post,
            Base,
            _s.StudentToken(student),
            new { tutorId = _s.Tutor.Id },
            HttpStatusCode.Created
        );
        return (student, created.GetProperty("id").GetGuid());
    }

    private async Task<JsonElement> SendTextAsync(Guid conversation, string token, string text) =>
        await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/messages",
            token,
            new { type = "Text", content = text },
            HttpStatusCode.Created
        );

    [Fact]
    public async Task Typing_Spam_DeliversOncePer2Seconds_StopAfterStartStillDelivered()
    {
        var (student, conversation) = await StudentConversationAsync();
        await using var studentHub = await HubClient.ConnectAsync(
            Factory,
            ChatHub.Path,
            _s.StudentToken(student)
        );
        await using var tutorHub = await HubClient.ConnectAsync(
            Factory,
            ChatHub.Path,
            _s.TutorToken()
        );

        for (var i = 0; i < 5; i++)
        {
            // Bị chặn ⇒ không lỗi.
            await studentHub.Connection.InvokeAsync("Typing", conversation, true, Ct);
        }

        (await tutorHub.WaitForAsync(RealtimeEventNames.TypingChanged))
            .GetProperty("isTyping")
            .GetBoolean()
            .ShouldBeTrue();
        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.TypingChanged);

        await studentHub.Connection.InvokeAsync("Typing", conversation, false, Ct);
        (await tutorHub.WaitForAsync(RealtimeEventNames.TypingChanged))
            .GetProperty("isTyping")
            .GetBoolean()
            .ShouldBeFalse();

        Factory.Time.Advance(TimeSpan.FromSeconds(2));
        await studentHub.Connection.InvokeAsync("Typing", conversation, true, Ct);
        await tutorHub.WaitForAsync(RealtimeEventNames.TypingChanged);
    }

    [Fact]
    public async Task MarkRead_21stIn10Seconds_Is429()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        for (var i = 0; i < 20; i++)
        {
            using var ok = await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/read",
                token,
                new { }
            );
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var limited = await _s.SendAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/read",
            token,
            new { }
        );
        await PaymentScenario.ShouldBeProblemAsync(
            limited,
            HttpStatusCode.TooManyRequests,
            "chat.rate_limited"
        );
    }

    [Fact]
    public async Task Upload_OverPendingQuota_Is429_NothingStored()
    {
        var (student, conversation) = await StudentConversationAsync();
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var c = await db
                .Conversations.Include(x => x.Participants)
                .SingleAsync(x => x.Id == conversation, Ct);
            // 5 tệp × 10 MB chưa gắn tin = đúng 50 MB (chỉ bản ghi, không cần file).
            for (var i = 0; i < 5; i++)
            {
                db.ChatAttachments.Add(
                    ChatAttachment.Upload(
                        c,
                        student,
                        $"chat/quota-{i}-{Guid.NewGuid():N}.png",
                        "a.png",
                        "image/png",
                        ChatAttachment.MaxFileSizeBytes,
                        Factory.Time.GetUtcNow()
                    )
                );
            }

            await db.SaveChangesAsync(Ct);
        }

        using var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _s.StudentToken(student)
        );
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(PngBytes), "file", "b.png");
        using var response = await client.PostAsync($"{Base}/{conversation}/attachments", form, Ct);

        await PaymentScenario.ShouldBeProblemAsync(
            response,
            HttpStatusCode.TooManyRequests,
            "chat.attachment_quota_exceeded"
        );
        await using var check = Factory.CreateScope();
        (
            await check
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .ChatAttachments.CountAsync(a => a.UploaderId == student, Ct)
        ).ShouldBe(5);
    }

    [Fact]
    public async Task LastMessageAt_ConcurrentAdvances_EndsAtMax_NeverGoesBack()
    {
        var (_, conversation) = await StudentConversationAsync();
        var start = Factory.Time.GetUtcNow();
        var times = Enumerable.Range(0, 20).Select(i => start.AddSeconds(i * 7 % 20)).ToList();

        await Task.WhenAll(
            times.Select(async t =>
            {
                await using var scope = Factory.CreateScope();
                await scope
                    .ServiceProvider.GetRequiredService<IChatRepository>()
                    .AdvanceLastMessageAtAsync(conversation, t, Ct);
            })
        );

        await using var verify = Factory.CreateScope();
        var repo = verify.ServiceProvider.GetRequiredService<IChatRepository>();
        (await repo.AdvanceLastMessageAtAsync(conversation, start, Ct)).ShouldBeFalse();
        var stored = await verify
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Conversations.AsNoTracking()
            .Where(c => c.Id == conversation)
            .Select(c => c.LastMessageAt)
            .SingleAsync(Ct);
        stored.ShouldBe(Micros(times.Max()));
    }

    [Fact]
    public async Task LastReadAt_ConcurrentMarks_EndsAtMax_OlderMarkDoesNotRegressOrNotify()
    {
        var (student, conversation) = await StudentConversationAsync();
        var studentToken = _s.StudentToken(student);
        var older = (await SendTextAsync(conversation, studentToken, "một"))
            .GetProperty("id")
            .GetGuid();
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        var newerMessage = await SendTextAsync(conversation, studentToken, "hai");
        var newer = newerMessage.GetProperty("id").GetGuid();
        var newerSentAt = newerMessage.GetProperty("sentAt").GetDateTimeOffset();
        await using var studentHub = await HubClient.ConnectAsync(
            Factory,
            ChatHub.Path,
            studentToken
        );

        var tutorToken = _s.TutorToken();
        var read = await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/read",
            tutorToken,
            new { upToMessageId = newer }
        );
        read.GetProperty("lastReadAt").GetDateTimeOffset().ShouldBe(Micros(newerSentAt));
        await studentHub.WaitForAsync(RealtimeEventNames.ConversationRead);

        // Đánh dấu tới tin cũ hơn ⇒ mốc giữ nguyên, không phát sự kiện.
        var stale = await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/read",
            tutorToken,
            new { upToMessageId = older }
        );
        stale.GetProperty("lastReadAt").GetDateTimeOffset().ShouldBe(Micros(newerSentAt));
        await studentHub.ShouldNotReceiveAsync(RealtimeEventNames.ConversationRead);

        // Cập nhật đồng thời với nhiều mốc: kết quả là mốc lớn nhất.
        var participant = _s.Tutor.UserId;
        var marks = Enumerable
            .Range(1, 15)
            .Select(i => newerSentAt.AddSeconds(i * 4 % 15 + 1))
            .ToList();
        await Task.WhenAll(
            marks.Select(async t =>
            {
                await using var scope = Factory.CreateScope();
                await scope
                    .ServiceProvider.GetRequiredService<IChatRepository>()
                    .AdvanceLastReadAtAsync(conversation, participant, t, Ct);
            })
        );
        await using var verify = Factory.CreateScope();
        (
            await verify
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .ConversationParticipants.AsNoTracking()
                .Where(p => p.ConversationId == conversation && p.UserId == participant)
                .Select(p => p.LastReadAt)
                .SingleAsync(Ct)
        ).ShouldBe(Micros(marks.Max()));
    }
}
