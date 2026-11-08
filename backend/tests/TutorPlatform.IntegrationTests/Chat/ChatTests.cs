using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Chat;

/// <summary>
/// Chat 1-1 (GD4 Task 3 — tiêu chí xong): hai <see cref="HubConnection"/> thật (học viên + gia sư) qua TestServer; REST và
/// hub dùng chung Command; IDOR (REST 404, hub HubException); quyền mở hội thoại (R1); đính kèm (R4); rate limit (R6);
/// phân trang con trỏ (R2).
/// </summary>
public class ChatTests(ApiFactory factory) : DatabaseTest(factory)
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
        .. new byte[256],
    ];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    // ---------- Realtime: tiêu chí xong ----------

    [Fact]
    public async Task HubSend_DeliversToCounterpart_AndSendersOtherConnection_NotToThirdUser()
    {
        var (student, conversation) = await StudentConversationAsync();
        var outsider = await _s.StudentAsync("Người ngoài");

        await using var studentPhone = await ChatClientAsync(_s.StudentToken(student));
        await using var studentLaptop = await ChatClientAsync(_s.StudentToken(student));
        await using var tutor = await ChatClientAsync(_s.TutorToken());
        await using var third = await ChatClientAsync(_s.StudentToken(outsider));

        var sent = await studentPhone.Connection.InvokeAsync<JsonElement>(
            "SendMessage",
            conversation,
            new
            {
                type = "Text",
                content = "Chào thầy, em muốn hỏi lịch học <b>",
                clientMessageId = "tmp-1",
            },
            Ct
        );

        var id = sent.GetProperty("id").GetGuid();
        sent.GetProperty("clientMessageId").GetString().ShouldBe("tmp-1");
        var received = await tutor.WaitForAsync(RealtimeEventNames.MessageReceived);
        received.GetProperty("id").GetGuid().ShouldBe(id);
        received.GetProperty("conversationId").GetGuid().ShouldBe(conversation);
        received.GetProperty("senderId").GetGuid().ShouldBe(student);
        received.GetProperty("type").GetString().ShouldBe("Text");
        // Văn bản thuần, lưu nguyên văn — client tự escape.
        received
            .GetProperty("content")
            .GetString()
            .ShouldBe("Chào thầy, em muốn hỏi lịch học <b>");
        received.GetProperty("clientMessageId").GetString().ShouldBe("tmp-1");
        (await studentLaptop.WaitForAsync(RealtimeEventNames.MessageReceived))
            .GetProperty("id")
            .GetGuid()
            .ShouldBe(id);
        (await studentPhone.WaitForAsync(RealtimeEventNames.MessageReceived))
            .GetProperty("id")
            .GetGuid()
            .ShouldBe(id);
        await third.ShouldNotReceiveAsync(RealtimeEventNames.MessageReceived);

        // Gia sư trả lời qua hub.
        var reply = await tutor.Connection.InvokeAsync<JsonElement>(
            "SendMessage",
            conversation,
            new { type = "Text", content = "Chào em" },
            Ct
        );
        (
            await studentLaptop.WaitForAsync(
                RealtimeEventNames.MessageReceived,
                p => p.GetProperty("senderId").GetGuid() == _s.Tutor.UserId
            )
        )
            .GetProperty("id")
            .GetGuid()
            .ShouldBe(reply.GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task RestSend_PushesMessageReceived_ToCounterpart()
    {
        var (student, conversation) = await StudentConversationAsync();
        await using var tutor = await ChatClientAsync(_s.TutorToken());

        var dto = await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/messages",
            _s.StudentToken(student),
            new { type = "Text", content = "Gửi qua REST" },
            HttpStatusCode.Created
        );

        var received = await tutor.WaitForAsync(RealtimeEventNames.MessageReceived);
        received.GetProperty("id").GetGuid().ShouldBe(dto.GetProperty("id").GetGuid());
        received.GetProperty("content").GetString().ShouldBe("Gửi qua REST");
    }

    [Fact]
    public async Task Typing_AndRead_GoOnlyToCounterpart()
    {
        var (student, conversation) = await StudentConversationAsync();
        var outsider = await _s.StudentAsync();
        await using var s = await ChatClientAsync(_s.StudentToken(student));
        await using var t = await ChatClientAsync(_s.TutorToken());
        await using var third = await ChatClientAsync(_s.StudentToken(outsider));

        await s.Connection.InvokeAsync("Typing", conversation, true, Ct);

        var typing = await t.WaitForAsync(RealtimeEventNames.TypingChanged);
        typing.GetProperty("conversationId").GetGuid().ShouldBe(conversation);
        typing.GetProperty("userId").GetGuid().ShouldBe(student);
        typing.GetProperty("isTyping").GetBoolean().ShouldBeTrue();
        await s.ShouldNotReceiveAsync(RealtimeEventNames.TypingChanged);
        await third.ShouldNotReceiveAsync(RealtimeEventNames.TypingChanged);

        var message = await SendTextAsync(conversation, _s.StudentToken(student), "Em chào thầy");
        var read = await t.Connection.InvokeAsync<JsonElement>(
            "MarkRead",
            conversation,
            (Guid?)message,
            Ct
        );
        read.GetProperty("userId").GetGuid().ShouldBe(_s.Tutor.UserId);

        var readEvent = await s.WaitForAsync(RealtimeEventNames.ConversationRead);
        readEvent.GetProperty("conversationId").GetGuid().ShouldBe(conversation);
        readEvent.GetProperty("userId").GetGuid().ShouldBe(_s.Tutor.UserId);
        await t.ShouldNotReceiveAsync(RealtimeEventNames.ConversationRead);
        await third.ShouldNotReceiveAsync(RealtimeEventNames.ConversationRead);

        // REST read lần nữa (không đổi mốc) → không phát lại.
        await PaymentScenario.ShouldSucceedAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/read",
                _s.TutorToken(),
                new { }
            )
        );
        await s.ShouldNotReceiveAsync(RealtimeEventNames.ConversationRead);
    }

    // ---------- IDOR ----------

    [Fact]
    public async Task NonParticipant_GetsNotFound_OnRest_AndHubException_OnHub()
    {
        var (student, conversation) = await StudentConversationAsync();
        await SendTextAsync(conversation, _s.StudentToken(student), "Bí mật");
        var outsider = _s.StudentToken(await _s.StudentAsync());
        var otherTutor = _s.TutorToken(await _s.TutorAsync(150_000m));

        foreach (var token in new[] { outsider, otherTutor })
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(HttpMethod.Get, $"{Base}/{conversation}/messages", token),
                HttpStatusCode.NotFound,
                "chat.conversation_not_found"
            );
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(
                    HttpMethod.Post,
                    $"{Base}/{conversation}/messages",
                    token,
                    new { type = "Text", content = "chen ngang" }
                ),
                HttpStatusCode.NotFound,
                "chat.conversation_not_found"
            );
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(HttpMethod.Post, $"{Base}/{conversation}/read", token, new { }),
                HttpStatusCode.NotFound,
                "chat.conversation_not_found"
            );
            using var upload = await UploadAsync(conversation, token, PngBytes, "a.png");
            upload.StatusCode.ShouldBe(HttpStatusCode.NotFound);

            await using var hub = await ChatClientAsync(token);
            var unknown = Guid.CreateVersion7();
            foreach (var target in new[] { conversation, unknown })
            {
                (
                    await Should.ThrowAsync<HubException>(() =>
                        hub.Connection.InvokeAsync<JsonElement>(
                            "SendMessage",
                            target,
                            new { type = "Text", content = "x" },
                            Ct
                        )
                    )
                ).Message.ShouldContain("chat.conversation_not_found");
                (
                    await Should.ThrowAsync<HubException>(() =>
                        hub.Connection.InvokeAsync("Typing", target, true, Ct)
                    )
                ).Message.ShouldContain("chat.conversation_not_found");
                (
                    await Should.ThrowAsync<HubException>(() =>
                        hub.Connection.InvokeAsync<JsonElement>("MarkRead", target, (Guid?)null, Ct)
                    )
                ).Message.ShouldContain("chat.conversation_not_found");
            }
        }

        (await CountRowsAsync("messages")).ShouldBe(1);
    }

    [Fact]
    public async Task Admin_IsForbidden()
    {
        var admin = await _s.AdminAsync();
        using var response = await _s.SendAsync(HttpMethod.Get, Base, _s.AdminToken(admin));
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    // ---------- Mở hội thoại (R1) ----------

    [Fact]
    public async Task Student_StartConversation_IsIdempotent_EvenInParallel()
    {
        var student = await _s.StudentAsync();
        var token = _s.StudentToken(student);

        using var first = await _s.SendAsync(
            HttpMethod.Post,
            Base,
            token,
            new { tutorId = _s.Tutor.Id }
        );
        first.StatusCode.ShouldBe(HttpStatusCode.Created, await PaymentScenario.TextAsync(first));
        var created = await TutorApi_ReadAsync(first);
        created.GetProperty("counterpart").GetProperty("id").GetGuid().ShouldBe(_s.Tutor.UserId);
        created
            .GetProperty("counterpart")
            .GetProperty("fullName")
            .GetString()
            .ShouldBe("Gia sư Toán");
        created
            .GetProperty("counterpart")
            .GetProperty("tutorProfileId")
            .GetGuid()
            .ShouldBe(_s.Tutor.Id);

        var again = await _s.SendOkAsync(
            HttpMethod.Post,
            Base,
            token,
            new { tutorId = _s.Tutor.Id }
        );
        again.GetProperty("id").GetGuid().ShouldBe(created.GetProperty("id").GetGuid());

        // Song song từ học viên khác: đúng một hội thoại, mọi request thành công cùng id.
        var other = _s.StudentToken(await _s.StudentAsync());
        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 6)
                .Select(_ =>
                    _s.SendAsync(HttpMethod.Post, Base, other, new { tutorId = _s.Tutor.Id })
                )
        );
        var ids = new HashSet<Guid>();
        foreach (var response in responses)
        {
            using (response)
            {
                response.IsSuccessStatusCode.ShouldBeTrue(
                    await PaymentScenario.TextAsync(response)
                );
                ids.Add((await TutorApi_ReadAsync(response)).GetProperty("id").GetGuid());
            }
        }

        ids.Count.ShouldBe(1);
        (await CountRowsAsync("conversations")).ShouldBe(2);
    }

    [Fact]
    public async Task Student_CannotOpen_WithUnapprovedOrUnknownTutor()
    {
        var student = _s.StudentToken(await _s.StudentAsync());
        var pendingTutorUser = await Factory.CreateUserAsync(
            $"gs-cho-{Guid.NewGuid():N}@example.com",
            Roles.Tutor,
            "Gia sư chờ duyệt"
        );
        var pending = TutorProfile.Create(pendingTutorUser, 100_000m, TeachingMode.Online);
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Add(pending);
            await db.SaveChangesAsync(Ct);
        }

        foreach (var tutorId in new[] { pending.Id, Guid.CreateVersion7() })
        {
            await PaymentScenario.ShouldBeProblemAsync(
                await _s.SendAsync(HttpMethod.Post, Base, student, new { tutorId }),
                HttpStatusCode.NotFound,
                "chat.tutor_not_found"
            );
        }

        // Học viên gửi studentId → sai trường theo vai trò.
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                Base,
                student,
                new { studentId = Guid.CreateVersion7() }
            ),
            HttpStatusCode.BadRequest,
            "chat.invalid_target"
        );
    }

    /// <summary>
    /// Quyết định R1: gia sư chỉ mở hội thoại với học viên có lịch ĐÃ THANH TOÁN với mình; ngược lại 404 (không lộ tài khoản
    /// học viên tồn tại).
    /// </summary>
    [Fact]
    public async Task Tutor_CanOpen_OnlyWithStudentWhoPaidABooking()
    {
        var student = await _s.StudentAsync("Học viên Lan");
        var tutorToken = _s.TutorToken();

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, Base, tutorToken, new { studentId = student }),
            HttpStatusCode.NotFound,
            "chat.student_not_found"
        );

        var booking = await _s.BookAsync(student);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, Base, tutorToken, new { studentId = student }),
            HttpStatusCode.NotFound,
            "chat.student_not_found"
        );

        // Lịch với gia sư khác không tính.
        var otherTutor = await _s.TutorAsync(180_000m);
        await _s.BookPaidAsync(student, _s.Start(3), tutor: otherTutor);
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Post, Base, tutorToken, new { studentId = student }),
            HttpStatusCode.NotFound,
            "chat.student_not_found"
        );

        await Factory.MarkBookingPaidAsync(booking);
        var created = await _s.SendOkAsync(
            HttpMethod.Post,
            Base,
            tutorToken,
            new { studentId = student },
            HttpStatusCode.Created
        );
        created.GetProperty("counterpart").GetProperty("id").GetGuid().ShouldBe(student);
        created
            .GetProperty("counterpart")
            .GetProperty("fullName")
            .GetString()
            .ShouldBe("Học viên Lan");
    }

    // ---------- Danh sách hội thoại ----------

    [Fact]
    public async Task ListConversations_ShowsLastMessage_UnreadCount_AndNoStore()
    {
        var (student, conversation) = await StudentConversationAsync();
        await SendTextAsync(conversation, _s.StudentToken(student), "Tin 1");
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        await SendTextAsync(conversation, _s.StudentToken(student), new string('a', 150));

        using var response = await _s.SendAsync(
            HttpMethod.Get,
            $"{Base}?page=1&pageSize=10",
            _s.TutorToken()
        );
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl?.NoStore.ShouldBeTrue();
        var page = await TutorApi_ReadAsync(response);
        page.GetProperty("totalCount").GetInt32().ShouldBe(1);
        var item = page.GetProperty("items")[0];
        item.GetProperty("unreadCount").GetInt32().ShouldBe(2);
        item.GetProperty("counterpart").GetProperty("id").GetGuid().ShouldBe(student);
        item.GetProperty("lastMessage").GetProperty("preview").GetString()!.Length.ShouldBe(101);

        await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/read",
            _s.TutorToken(),
            new { }
        );
        var after = await _s.SendOkAsync(HttpMethod.Get, Base, _s.TutorToken());
        after.GetProperty("items")[0].GetProperty("unreadCount").GetInt32().ShouldBe(0);
        // Người gửi không có tin chưa đọc của chính mình.
        var mine = await _s.SendOkAsync(HttpMethod.Get, Base, _s.StudentToken(student));
        mine.GetProperty("items")[0].GetProperty("unreadCount").GetInt32().ShouldBe(0);
    }

    // ---------- Phân trang con trỏ (R2) ----------

    [Fact]
    public async Task CursorPaging_HasNoDuplicatesOrGaps_WhenNewMessagesArrive()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        var sent = new List<Guid>();
        for (var i = 0; i < 7; i++)
        {
            // Một số tin cùng thời điểm để thử khoá phụ (id).
            if (i % 2 == 0)
            {
                Factory.Time.Advance(TimeSpan.FromSeconds(1));
            }

            sent.Add(await SendTextAsync(conversation, token, $"Tin {i}"));
        }

        var seen = new List<Guid>();
        var first = await _s.SendOkAsync(
            HttpMethod.Get,
            $"{Base}/{conversation}/messages?limit=3",
            token
        );
        seen.AddRange(Ids(first));
        first.GetProperty("hasMore").GetBoolean().ShouldBeTrue();

        // Tin mới chen vào giữa hai lần tải trang.
        Factory.Time.Advance(TimeSpan.FromSeconds(1));
        var late = await SendTextAsync(conversation, token, "Tin mới");

        var before = first.GetProperty("nextBefore").GetGuid();
        while (true)
        {
            var page = await _s.SendOkAsync(
                HttpMethod.Get,
                $"{Base}/{conversation}/messages?limit=3&before={before}",
                token
            );
            seen.AddRange(Ids(page));
            if (!page.GetProperty("hasMore").GetBoolean())
            {
                page.GetProperty("nextBefore").ValueKind.ShouldBe(JsonValueKind.Null);
                break;
            }

            before = page.GetProperty("nextBefore").GetGuid();
        }

        seen.ShouldBeUnique();
        seen.ShouldBe(sent, ignoreOrder: true);
        seen.ShouldNotContain(late);
        // Trang đầu (không con trỏ) có tin mới nhất trước.
        var latest = await _s.SendOkAsync(HttpMethod.Get, $"{Base}/{conversation}/messages", token);
        Ids(latest)[0].ShouldBe(late);

        // Thứ tự mới nhất trước theo (sentAt, id).
        var ordered = await OrderedIdsFromDbAsync(conversation);
        seen.ShouldBe(ordered.Where(id => id != late).ToList());

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, $"{Base}/{conversation}/messages?limit=101", token),
            HttpStatusCode.BadRequest
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Get,
                $"{Base}/{conversation}/messages?before={Guid.CreateVersion7()}",
                token
            ),
            HttpStatusCode.BadRequest,
            "chat.invalid_cursor"
        );
    }

    // ---------- Rate limit (R6) ----------

    [Fact]
    public async Task MessageRateLimit_IsSharedByRestAndHub()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        for (var i = 0; i < ChatSettings.DefaultMessagePermitLimit; i++)
        {
            await SendTextAsync(conversation, token, $"Tin {i}");
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/messages",
                token,
                new { type = "Text", content = "quá nhanh" }
            ),
            HttpStatusCode.TooManyRequests,
            "chat.rate_limited"
        );
        await using var hub = await ChatClientAsync(token);
        (
            await Should.ThrowAsync<HubException>(() =>
                hub.Connection.InvokeAsync<JsonElement>(
                    "SendMessage",
                    conversation,
                    new { type = "Text", content = "quá nhanh" },
                    Ct
                )
            )
        ).Message.ShouldContain("chat.rate_limited");

        Factory.Time.Advance(TimeSpan.FromSeconds(ChatSettings.DefaultMessageWindowSeconds + 1));
        await hub.Connection.InvokeAsync<JsonElement>(
            "SendMessage",
            conversation,
            new { type = "Text", content = "đã hết cửa sổ" },
            Ct
        );
    }

    [Fact]
    public async Task RestStartAndUpload_HavePerUserRateLimitPolicies()
    {
        var (student, conversation) = await StudentConversationAsync();
        await using var limited = Factory.WithWebHostBuilder(b =>
            b.UseSetting("RateLimiting:ChatConversationCreate:PermitLimit", "2")
                .UseSetting("RateLimiting:ChatAttachmentUpload:PermitLimit", "1")
        );
        using var client = limited.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _s.StudentToken(student)
        );

        for (var i = 0; i < 2; i++)
        {
            using var ok = await client.PostAsJsonAsync(Base, new { tutorId = _s.Tutor.Id }, Ct);
            ok.IsSuccessStatusCode.ShouldBeTrue();
        }

        using var limitedStart = await client.PostAsJsonAsync(
            Base,
            new { tutorId = _s.Tutor.Id },
            Ct
        );
        limitedStart.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        (await AuthApi.ReadProblemCodeAsync(limitedStart)).ShouldBe("rate_limited");

        for (var i = 0; i < 2; i++)
        {
            using var form = new MultipartFormDataContent();
            form.Add(new ByteArrayContent(PngBytes), "file", "a.png");
            using var upload = await client.PostAsync(
                $"{Base}/{conversation}/attachments",
                form,
                Ct
            );
            upload.StatusCode.ShouldBe(
                i == 0 ? HttpStatusCode.Created : HttpStatusCode.TooManyRequests
            );
        }
    }

    // ---------- Đính kèm (R4) ----------

    [Fact]
    public async Task ImageAttachment_UploadSendDownload_InlineWithSandbox()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        await using var tutorHub = await ChatClientAsync(_s.TutorToken());

        var attachment = await UploadOkAsync(
            conversation,
            token,
            PngBytes,
            "C:\\fakepath\\anh bai tap.png"
        );
        attachment.GetProperty("contentType").GetString().ShouldBe("image/png");
        attachment.GetProperty("isImage").GetBoolean().ShouldBeTrue();
        attachment.GetProperty("fileName").GetString().ShouldBe("anh bai tap.png");
        var attachmentId = attachment.GetProperty("id").GetGuid();
        var downloadUrl = $"{Base}/{conversation}/attachments/{attachmentId}";

        // Chưa gắn tin: chỉ người tải lên xem được.
        using (var early = await _s.SendAsync(HttpMethod.Get, downloadUrl, _s.TutorToken()))
        {
            early.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/messages",
            token,
            new
            {
                type = "Image",
                attachmentId,
                content = "Bài 3 ạ",
            },
            HttpStatusCode.Created
        );
        var pushed = await tutorHub.WaitForAsync(RealtimeEventNames.MessageReceived);
        pushed.GetProperty("attachment").GetProperty("id").GetGuid().ShouldBe(attachmentId);

        using var download = await _s.SendAsync(HttpMethod.Get, downloadUrl, _s.TutorToken());
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        download.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        download.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("inline");
        download.Headers.GetValues("Content-Security-Policy").ShouldContain("sandbox");
        download.Headers.GetValues("X-Content-Type-Options").ShouldContain("nosniff");
        (await download.Content.ReadAsByteArrayAsync(Ct)).ShouldBe(PngBytes);

        // Dùng lại đính kèm đã gắn → 400.
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/messages",
                token,
                new { type = "Image", attachmentId }
            ),
            HttpStatusCode.BadRequest,
            "chat.invalid_attachment"
        );
    }

    [Fact]
    public async Task OfficeDocument_IsAccepted_AndDownloadedAsAttachment()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);

        var docx = await UploadOkAsync(conversation, token, Docx(), "de-cuong.docx");
        docx.GetProperty("isImage").GetBoolean().ShouldBeFalse();
        var attachmentId = docx.GetProperty("id").GetGuid();
        var txt = await UploadOkAsync(
            conversation,
            token,
            "Ghi chú tiếng Việt"u8.ToArray(),
            "ghi-chu.txt"
        );
        txt.GetProperty("contentType").GetString().ShouldBe("text/plain");

        // Tệp không phải ảnh không gửi được dạng Image.
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/messages",
                token,
                new { type = "Image", attachmentId }
            ),
            HttpStatusCode.BadRequest,
            "chat.invalid_attachment"
        );
        await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/messages",
            token,
            new { type = "File", attachmentId },
            HttpStatusCode.Created
        );

        using var download = await _s.SendAsync(
            HttpMethod.Get,
            $"{Base}/{conversation}/attachments/{attachmentId}",
            _s.TutorToken()
        );
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
        download.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("attachment");
        download.Content.Headers.ContentDisposition.FileNameStar.ShouldBe("de-cuong.docx");
        download.Headers.GetValues("Content-Security-Policy").ShouldContain("sandbox");
    }

    public static TheoryData<string, string> ForgedFiles =>
        new()
        {
            { "html", "anh.png" },
            { "png", "tai-lieu.pdf" },
            { "zip", "bai.docx" },
            { "docx", "bang.xlsx" },
            { "html", "trang.html" },
            { "svg", "logo.svg" },
            { "binary", "ghi-chu.txt" },
            { "png", "khong-duoi" },
        };

    [Theory]
    [MemberData(nameof(ForgedFiles))]
    public async Task ForgedOrUnsupportedFile_IsRejected(string content, string fileName)
    {
        var (student, conversation) = await StudentConversationAsync();
        byte[] bytes = content switch
        {
            "html" => "<html><script>alert(1)</script></html>"u8.ToArray(),
            "png" => PngBytes,
            "zip" => Zip(("readme.txt", "x")),
            "docx" => Docx(),
            "svg" =>
                "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>"u8.ToArray(),
            _ => [0x00, 0x01, 0xFF, 0xFE, 0x00],
        };

        using var response = await UploadAsync(
            conversation,
            _s.StudentToken(student),
            bytes,
            fileName
        );

        response.StatusCode.ShouldBe(
            HttpStatusCode.BadRequest,
            await PaymentScenario.TextAsync(response)
        );
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("chat.file_invalid_type");
        (await CountRowsAsync("chat_attachments")).ShouldBe(0);
    }

    [Fact]
    public async Task AttachmentOfAnotherConversation_IsRejected()
    {
        var (student, conversation) = await StudentConversationAsync();
        var otherTutor = await _s.TutorAsync(170_000m);
        var other = await _s.SendOkAsync(
            HttpMethod.Post,
            Base,
            _s.StudentToken(student),
            new { tutorId = otherTutor.Id },
            HttpStatusCode.Created
        );
        var otherConversation = other.GetProperty("id").GetGuid();
        var foreign = (
            await UploadOkAsync(otherConversation, _s.StudentToken(student), PngBytes, "a.png")
        )
            .GetProperty("id")
            .GetGuid();

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/messages",
                _s.StudentToken(student),
                new { type = "Image", attachmentId = foreign }
            ),
            HttpStatusCode.BadRequest,
            "chat.invalid_attachment"
        );
        using var download = await _s.SendAsync(
            HttpMethod.Get,
            $"{Base}/{conversation}/attachments/{foreign}",
            _s.StudentToken(student)
        );
        download.StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Gia sư (thành viên) không dùng được đính kèm học viên tải lên.
        var mine = (await UploadOkAsync(conversation, _s.StudentToken(student), PngBytes, "b.png"))
            .GetProperty("id")
            .GetGuid();
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/messages",
                _s.TutorToken(),
                new { type = "Image", attachmentId = mine }
            ),
            HttpStatusCode.BadRequest,
            "chat.invalid_attachment"
        );
    }

    [Fact]
    public async Task OrphanAttachments_OlderThanOrphanAge1h_AreCleanedUp()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        var orphan = (await UploadOkAsync(conversation, token, PngBytes, "mo-coi.png"))
            .GetProperty("id")
            .GetGuid();
        var used = (await UploadOkAsync(conversation, token, PngBytes, "da-gui.png"))
            .GetProperty("id")
            .GetGuid();
        await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/messages",
            token,
            new { type = "Image", attachmentId = used },
            HttpStatusCode.Created
        );
        var orphanKey = await StorageKeyAsync(orphan);

        Factory.Time.Advance(TimeSpan.FromMinutes(59));
        (await CleanupAsync()).ShouldBe(0);

        Factory.Time.Advance(TimeSpan.FromMinutes(2));
        (await CleanupAsync()).ShouldBe(1);

        (await CountRowsAsync("chat_attachments")).ShouldBe(1);
        File.Exists(Path.Combine(Factory.UploadRoot, orphanKey)).ShouldBeFalse();
        using var download = await _s.SendAsync(
            HttpMethod.Get,
            $"{Base}/{conversation}/attachments/{used}",
            _s.TutorToken()
        );
        download.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // ---------- Helpers ----------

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

    private Task<HubClient> ChatClientAsync(string token) =>
        HubClient.ConnectAsync(Factory, RealtimeHubPaths.Chat, token);

    private async Task<Guid> SendTextAsync(Guid conversation, string token, string content) =>
        (
            await _s.SendOkAsync(
                HttpMethod.Post,
                $"{Base}/{conversation}/messages",
                token,
                new { type = "Text", content },
                HttpStatusCode.Created
            )
        )
            .GetProperty("id")
            .GetGuid();

    private async Task<HttpResponseMessage> UploadAsync(
        Guid conversation,
        string token,
        byte[] bytes,
        string fileName
    )
    {
        using var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        // Content-Type do client khai báo bị bỏ qua — server nhận diện bằng nội dung.
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        form.Add(file, "file", fileName);
        return await client.PostAsync($"{Base}/{conversation}/attachments", form, Ct);
    }

    private async Task<JsonElement> UploadOkAsync(
        Guid conversation,
        string token,
        byte[] bytes,
        string fileName
    )
    {
        using var response = await UploadAsync(conversation, token, bytes, fileName);
        response.StatusCode.ShouldBe(
            HttpStatusCode.Created,
            await PaymentScenario.TextAsync(response)
        );
        return await TutorApi_ReadAsync(response);
    }

    private static Task<JsonElement> TutorApi_ReadAsync(HttpResponseMessage response) =>
        Tutors.TutorApi.ReadAsync(response);

    private static List<Guid> Ids(JsonElement page) =>
        page.GetProperty("items")
            .EnumerateArray()
            .Select(m => m.GetProperty("id").GetGuid())
            .ToList();

    private static byte[] Docx() =>
        Zip(("[Content_Types].xml", "<Types/>"), ("word/document.xml", "<w:document/>"));

    private static byte[] Zip(params (string Name, string Content)[] entries)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                writer.Write(content);
            }
        }

        return memory.ToArray();
    }

    private async Task<int> CleanupAsync()
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new CleanupOrphanChatAttachmentsCommand(), Ct);
    }

    private async Task<string> StorageKeyAsync(Guid attachmentId)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db
            .ChatAttachments.Where(a => a.Id == attachmentId)
            .Select(a => a.StorageKey)
            .SingleAsync(Ct);
    }

    private async Task<List<Guid>> OrderedIdsFromDbAsync(Guid conversation)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db
            .Database.SqlQuery<Guid>(
                $"SELECT id AS \"Value\" FROM messages WHERE conversation_id = {conversation} ORDER BY sent_at DESC, id DESC"
            )
            .ToListAsync(Ct);
    }

    private async Task<int> CountRowsAsync(string table)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (
            await db
                .Database.SqlQueryRaw<int>(
                    table switch
                    {
                        "messages" => "SELECT count(*)::int AS \"Value\" FROM messages",
                        "conversations" => "SELECT count(*)::int AS \"Value\" FROM conversations",
                        _ => "SELECT count(*)::int AS \"Value\" FROM chat_attachments",
                    }
                )
                .ToListAsync(Ct)
        ).Single();
    }
}
