using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Chat;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Chat;

/// <summary>
/// Kịch bản biên/đồng thời bổ sung cho chat (GD4 Task 3, R2–R7) qua HubConnection thật trên TestServer: lưu lỗi (rollback)
/// ⇒ không đẩy sự kiện; người thứ ba không nhận gì; rate limit đồng thời và theo người dùng (không theo hội thoại); kiểm
/// hợp lệ qua hub; con trỏ của hội thoại khác; đính kèm Office giả/ZIP thường, rỗng, quá cỡ; presence nhiều kết nối quyết
/// định thông báo <c>NewMessage</c>; mở hội thoại đồng thời từ hai phía; message hub vượt 64 KB.
/// </summary>
public class ChatEdgeCaseTests(ApiFactory factory) : DatabaseTest(factory)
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

    // ---------- Rollback ⇒ không đẩy sự kiện (R2) ----------

    /// <summary>
    /// Hai tin song song dùng chung một đính kèm: đúng một tin được lưu; request thua bị rollback (unique/concurrency) và
    /// KHÔNG phát <c>MessageReceived</c> nào cho tin không tồn tại.
    /// </summary>
    [Fact]
    public async Task ParallelSends_WithSameAttachment_OneWins_LoserIsRolledBack_AndPushesNothing()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        await using var tutorHub = await ChatClientAsync(_s.TutorToken());
        var attachmentId = (await UploadOkAsync(conversation, token, PngBytes, "bai.png"))
            .GetProperty("id")
            .GetGuid();

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 4)
                .Select(i =>
                    _s.SendAsync(
                        HttpMethod.Post,
                        $"{Base}/{conversation}/messages",
                        token,
                        new
                        {
                            type = "Image",
                            attachmentId,
                            content = $"lần {i}",
                        }
                    )
                )
        );

        var created = new List<Guid>();
        foreach (var response in responses)
        {
            using (response)
            {
                if (response.StatusCode == HttpStatusCode.Created)
                {
                    created.Add((await ReadAsync(response)).GetProperty("id").GetGuid());
                    continue;
                }

                // Bên thua: đính kèm đã dùng (400) hoặc xung đột ghi đồng thời (409) — không bao giờ 500.
                response.StatusCode.ShouldBeOneOf(
                    [HttpStatusCode.BadRequest, HttpStatusCode.Conflict],
                    await PaymentScenario.TextAsync(response)
                );
                (await AuthApi.ReadProblemCodeAsync(response)).ShouldBeOneOf(
                    "chat.invalid_attachment",
                    "chat.conflict"
                );
            }
        }

        var winner = created.ShouldHaveSingleItem();
        (await tutorHub.WaitForAsync(RealtimeEventNames.MessageReceived))
            .GetProperty("id")
            .GetGuid()
            .ShouldBe(winner);
        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.MessageReceived);
        (await MessageIdsAsync(conversation)).ShouldBe([winner]);
    }

    /// <summary>
    /// Đợt 10 (rà luồng cũ #1): gửi lại sau lỗi mơ hồ (server đã lưu, client mất phản hồi) với cùng <c>clientMessageId</c> ⇒
    /// trả đúng tin cũ, không lưu bản thứ hai; tin có tệp không còn bị báo nhầm <c>chat.invalid_attachment</c>. Mã chỉ
    /// trùng theo người gửi: đối phương dùng cùng mã vẫn là tin mới.
    /// </summary>
    [Fact]
    public async Task Resend_WithSameClientMessageId_ReturnsSameMessage_NoDuplicate()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        var url = $"{Base}/{conversation}/messages";
        var text = new
        {
            type = "Text",
            content = "Em chào thầy",
            clientMessageId = "c-1",
        };

        var first = await _s.SendOkAsync(HttpMethod.Post, url, token, text, HttpStatusCode.Created);
        var again = await _s.SendOkAsync(HttpMethod.Post, url, token, text, HttpStatusCode.Created);
        again.GetProperty("id").GetGuid().ShouldBe(first.GetProperty("id").GetGuid());
        again.GetProperty("clientMessageId").GetString().ShouldBe("c-1");
        await using (var hub = await ChatClientAsync(token))
        {
            (await SendViaHubAsync(hub, conversation, text))
                .GetProperty("id")
                .GetGuid()
                .ShouldBe(first.GetProperty("id").GetGuid());
        }

        var attachmentId = (await UploadOkAsync(conversation, token, PngBytes, "bai.png"))
            .GetProperty("id")
            .GetGuid();
        var image = new
        {
            type = "Image",
            attachmentId,
            clientMessageId = "c-2",
        };
        var withFile = await _s.SendOkAsync(
            HttpMethod.Post,
            url,
            token,
            image,
            HttpStatusCode.Created
        );
        var withFileAgain = await _s.SendOkAsync(
            HttpMethod.Post,
            url,
            token,
            image,
            HttpStatusCode.Created
        );
        withFileAgain.GetProperty("id").GetGuid().ShouldBe(withFile.GetProperty("id").GetGuid());
        withFileAgain.GetProperty("attachment").GetProperty("id").GetGuid().ShouldBe(attachmentId);

        var fromTutor = await _s.SendOkAsync(
            HttpMethod.Post,
            url,
            _s.TutorToken(),
            text,
            HttpStatusCode.Created
        );
        fromTutor.GetProperty("id").GetGuid().ShouldNotBe(first.GetProperty("id").GetGuid());
        (await MessageIdsAsync(conversation)).Count.ShouldBe(3);

        // Lịch sử trả lại mã client để app khớp bong bóng đang chờ.
        var history = await _s.SendOkAsync(HttpMethod.Get, url, token);
        history
            .GetProperty("items")
            .EnumerateArray()
            .Count(m => m.GetProperty("clientMessageId").GetString() == "c-1")
            .ShouldBe(2);
    }

    /// <summary>Bốn lần gửi lại song song cùng mã client ⇒ một dòng, mọi request nhận cùng tin (không 500, không lỗi).</summary>
    [Fact]
    public async Task ParallelResends_WithSameClientMessageId_AllGetTheSingleStoredMessage()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, 4)
                .Select(_ =>
                    _s.SendAsync(
                        HttpMethod.Post,
                        $"{Base}/{conversation}/messages",
                        token,
                        new
                        {
                            type = "Text",
                            content = "Gửi lại",
                            clientMessageId = "song-song",
                        }
                    )
                )
        );
        var ids = new List<Guid>();
        foreach (var response in responses)
        {
            using (response)
            {
                response.StatusCode.ShouldBe(
                    HttpStatusCode.Created,
                    await PaymentScenario.TextAsync(response)
                );
                ids.Add((await ReadAsync(response)).GetProperty("id").GetGuid());
            }
        }

        ids.Distinct().ShouldHaveSingleItem();
        (await MessageIdsAsync(conversation)).ShouldBe([ids[0]]);
    }

    /// <summary>Tin bị chặn bởi rate limit/kiểm hợp lệ không được lưu, không đẩy, không tạo thông báo.</summary>
    [Fact]
    public async Task RejectedMessages_AreNotSaved_NotPushed_NotNotified()
    {
        var (student, conversation) = await StudentConversationAsync();
        await using var tutorNotifications = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Notifications,
            _s.TutorToken()
        );
        await using var studentHub = await ChatClientAsync(_s.StudentToken(student));

        // Hub: dữ liệu sai ⇒ HubException, không có gì được lưu/đẩy.
        await ShouldFailAsync(
            () => SendViaHubAsync(studentHub, conversation, new { content = "thiếu type" }),
            "validation_failed"
        );
        await ShouldFailAsync(
            () =>
                SendViaHubAsync(
                    studentHub,
                    conversation,
                    new { type = "Text", content = new string('a', Message.ContentMaxLength + 1) }
                ),
            "validation_failed"
        );
        await ShouldFailAsync(
            () =>
                SendViaHubAsync(
                    studentHub,
                    conversation,
                    new
                    {
                        type = "Text",
                        content = "ok",
                        clientMessageId = new string(
                            'c',
                            SendMessageCommand.ClientMessageIdMaxLength + 1
                        ),
                    }
                ),
            "validation_failed"
        );
        // Text rỗng/chỉ khoảng trắng: lỗi miền (mã chat.*), không lưu.
        (
            await Should.ThrowAsync<HubException>(() =>
                SendViaHubAsync(studentHub, conversation, new { type = "Text", content = "   " })
            )
        ).Message.ShouldContain("chat.");
        await ShouldFailAsync(
            () =>
                SendViaHubAsync(
                    studentHub,
                    conversation,
                    new { type = "Image", attachmentId = Guid.CreateVersion7() }
                ),
            "chat.invalid_attachment"
        );

        await studentHub.ShouldNotReceiveAsync(RealtimeEventNames.MessageReceived);
        await tutorNotifications.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
        (await MessageIdsAsync(conversation)).ShouldBeEmpty();
        (await NotificationCountAsync(_s.Tutor.UserId)).ShouldBe(0);

        // Biên: đúng 4000 ký tự được nhận.
        var atLimit = await SendViaHubAsync(
            studentHub,
            conversation,
            new { type = "Text", content = new string('a', Message.ContentMaxLength) }
        );
        atLimit.GetProperty("content").GetString()!.Length.ShouldBe(Message.ContentMaxLength);
        (await MessageIdsAsync(conversation)).ShouldBe([atLimit.GetProperty("id").GetGuid()]);
    }

    // ---------- Người thứ ba ----------

    [Fact]
    public async Task ThirdUser_SeesNoConversation_CannotDownload_AndGetsNoNotification()
    {
        var (student, conversation) = await StudentConversationAsync();
        var outsider = await _s.StudentAsync("Người ngoài");
        var outsiderToken = _s.StudentToken(outsider);
        await using var outsiderChat = await ChatClientAsync(outsiderToken);
        await using var outsiderNotifications = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Notifications,
            outsiderToken
        );
        await using var tutorNotifications = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Notifications,
            _s.TutorToken()
        );

        var attachmentId = (
            await UploadOkAsync(conversation, _s.StudentToken(student), PngBytes, "rieng.png")
        )
            .GetProperty("id")
            .GetGuid();
        await _s.SendOkAsync(
            HttpMethod.Post,
            $"{Base}/{conversation}/messages",
            _s.StudentToken(student),
            new { type = "Image", attachmentId },
            HttpStatusCode.Created
        );

        // Gia sư không mở chat ⇒ có NewMessage; người ngoài không nhận gì ở cả hai hub.
        (await tutorNotifications.WaitForAsync(RealtimeEventNames.NotificationReceived))
            .GetProperty("type")
            .GetString()
            .ShouldBe("NewMessage");
        await outsiderChat.ShouldNotReceiveAsync(RealtimeEventNames.MessageReceived);
        await outsiderNotifications.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
        await outsiderNotifications.ShouldNotReceiveAsync(RealtimeEventNames.UnreadCountChanged);

        var list = await _s.SendOkAsync(HttpMethod.Get, Base, outsiderToken);
        list.GetProperty("totalCount").GetInt32().ShouldBe(0);
        list.GetProperty("items").GetArrayLength().ShouldBe(0);

        foreach (var target in new[] { attachmentId, Guid.CreateVersion7() })
        {
            using var download = await _s.SendAsync(
                HttpMethod.Get,
                $"{Base}/{conversation}/attachments/{target}",
                outsiderToken
            );
            download.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        (await NotificationCountAsync(outsider)).ShouldBe(0);
    }

    // ---------- Rate limit (R6) ----------

    /// <summary>40 request song song: đúng <c>30</c> thành công (giới hạn không bị vượt do race), 10 bị 429; đúng 30 sự kiện.</summary>
    [Fact]
    public async Task ParallelBurst_ExactlyPermitLimitSucceeds_AndOnlyThoseArePushed()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);
        await using var tutorHub = await ChatClientAsync(_s.TutorToken());
        const int total = ChatSettings.DefaultMessagePermitLimit + 10;

        var responses = await Task.WhenAll(
            Enumerable
                .Range(0, total)
                .Select(i =>
                    _s.SendAsync(
                        HttpMethod.Post,
                        $"{Base}/{conversation}/messages",
                        token,
                        new { type = "Text", content = $"Tin {i}" }
                    )
                )
        );

        var codes = new List<HttpStatusCode>();
        foreach (var response in responses)
        {
            using (response)
            {
                codes.Add(response.StatusCode);
            }
        }

        codes
            .Count(c => c == HttpStatusCode.Created)
            .ShouldBe(ChatSettings.DefaultMessagePermitLimit);
        codes.Count(c => c == HttpStatusCode.TooManyRequests).ShouldBe(10);

        var pushed = new HashSet<Guid>();
        for (var i = 0; i < ChatSettings.DefaultMessagePermitLimit; i++)
        {
            pushed.Add(
                (await tutorHub.WaitForAsync(RealtimeEventNames.MessageReceived))
                    .GetProperty("id")
                    .GetGuid()
            );
        }

        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.MessageReceived);
        (await MessageIdsAsync(conversation)).ShouldBe(pushed, ignoreOrder: true);
    }

    /// <summary>Giới hạn tính theo người gửi trên mọi hội thoại; người kia trong hội thoại không bị ảnh hưởng.</summary>
    [Fact]
    public async Task RateLimit_IsPerSender_AcrossConversations_NotPerConversation()
    {
        var (student, first) = await StudentConversationAsync();
        var otherTutor = await _s.TutorAsync(160_000m);
        var second = (
            await _s.SendOkAsync(
                HttpMethod.Post,
                Base,
                _s.StudentToken(student),
                new { tutorId = otherTutor.Id },
                HttpStatusCode.Created
            )
        )
            .GetProperty("id")
            .GetGuid();
        var token = _s.StudentToken(student);
        for (var i = 0; i < ChatSettings.DefaultMessagePermitLimit; i++)
        {
            await SendTextAsync(first, token, $"Tin {i}");
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{second}/messages",
                token,
                new { type = "Text", content = "hội thoại khác" }
            ),
            HttpStatusCode.TooManyRequests,
            "chat.rate_limited"
        );
        (await MessageIdsAsync(second)).ShouldBeEmpty();

        // Gia sư vẫn trả lời được trong hội thoại đầu.
        await SendTextAsync(first, _s.TutorToken(), "Thầy trả lời");
    }

    // ---------- Phân trang con trỏ / MarkRead với id của hội thoại khác ----------

    [Fact]
    public async Task CursorOrReadMarker_FromAnotherConversationOfSameUser_IsRejected()
    {
        var (student, first) = await StudentConversationAsync();
        var otherTutor = await _s.TutorAsync(160_000m);
        var token = _s.StudentToken(student);
        var second = (
            await _s.SendOkAsync(
                HttpMethod.Post,
                Base,
                token,
                new { tutorId = otherTutor.Id },
                HttpStatusCode.Created
            )
        )
            .GetProperty("id")
            .GetGuid();
        await SendTextAsync(first, token, "Ở hội thoại 1");
        var foreign = await SendTextAsync(second, _s.TutorToken(otherTutor), "Ở hội thoại 2");

        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, $"{Base}/{first}/messages?before={foreign}", token),
            HttpStatusCode.BadRequest,
            "chat.invalid_cursor"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(HttpMethod.Get, $"{Base}/{first}/messages?limit=0", token),
            HttpStatusCode.BadRequest
        );

        await using var hub = await ChatClientAsync(token);
        await ShouldFailAsync(
            () => hub.Connection.InvokeAsync<JsonElement>("MarkRead", first, (Guid?)foreign, Ct),
            "chat.message_not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Post,
                $"{Base}/{first}/read",
                token,
                new { upToMessageId = foreign }
            ),
            HttpStatusCode.BadRequest,
            "chat.message_not_found"
        );
    }

    /// <summary>Phân trang đúng biên: số tin bằng đúng <c>limit</c> ⇒ <c>hasMore=false</c>, hội thoại rỗng ⇒ trang rỗng.</summary>
    [Fact]
    public async Task CursorPaging_ExactLimit_AndEmptyConversation()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);

        var empty = await _s.SendOkAsync(HttpMethod.Get, $"{Base}/{conversation}/messages", token);
        empty.GetProperty("items").GetArrayLength().ShouldBe(0);
        empty.GetProperty("hasMore").GetBoolean().ShouldBeFalse();
        empty.GetProperty("nextBefore").ValueKind.ShouldBe(JsonValueKind.Null);

        var ids = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            Factory.Time.Advance(TimeSpan.FromSeconds(1));
            ids.Add(await SendTextAsync(conversation, token, $"Tin {i}"));
        }

        var exact = await _s.SendOkAsync(
            HttpMethod.Get,
            $"{Base}/{conversation}/messages?limit=3",
            token
        );
        exact.GetProperty("hasMore").GetBoolean().ShouldBeFalse();
        exact.GetProperty("nextBefore").ValueKind.ShouldBe(JsonValueKind.Null);
        exact
            .GetProperty("items")
            .EnumerateArray()
            .Select(m => m.GetProperty("id").GetGuid())
            .ShouldBe(Enumerable.Reverse(ids).ToList());

        // Con trỏ là tin cũ nhất ⇒ trang sau rỗng.
        var afterOldest = await _s.SendOkAsync(
            HttpMethod.Get,
            $"{Base}/{conversation}/messages?before={ids[0]}",
            token
        );
        afterOldest.GetProperty("items").GetArrayLength().ShouldBe(0);
        afterOldest.GetProperty("hasMore").GetBoolean().ShouldBeFalse();
    }

    // ---------- Presence nhiều kết nối (R5/R7) ----------

    /// <summary>
    /// Người nhận có 2 kết nối chat: đóng 1 ⇒ vẫn "online" (kết nối còn lại nhận tin, không có <c>NewMessage</c>); đóng cả
    /// hai ⇒ thông báo <c>NewMessage</c> được tạo và đẩy.
    /// </summary>
    [Fact]
    public async Task Presence_WithTwoChatConnections_NewMessageOnlyAfterLastOneCloses()
    {
        var (student, conversation) = await StudentConversationAsync();
        var studentToken = _s.StudentToken(student);
        var presence = Factory.Services.GetRequiredService<IPresenceTracker>();
        await using var tutorNotifications = await HubClient.ConnectAsync(
            Factory,
            RealtimeHubPaths.Notifications,
            _s.TutorToken()
        );
        var phone = await ChatClientAsync(_s.TutorToken());
        await using var laptop = await ChatClientAsync(_s.TutorToken());
        await HubClient.EventuallyAsync(
            () => presence.ConnectionCount(RealtimeHub.Chat, _s.Tutor.UserId) == 2,
            "Chưa ghi nhận đủ 2 kết nối chat của gia sư."
        );

        await phone.DisposeAsync();
        await HubClient.EventuallyAsync(
            () => presence.ConnectionCount(RealtimeHub.Chat, _s.Tutor.UserId) == 1,
            "Chưa gỡ kết nối thứ nhất."
        );
        var whileOnline = await SendTextAsync(conversation, studentToken, "Thầy ơi");
        (await laptop.WaitForAsync(RealtimeEventNames.MessageReceived))
            .GetProperty("id")
            .GetGuid()
            .ShouldBe(whileOnline);
        await tutorNotifications.ShouldNotReceiveAsync(RealtimeEventNames.NotificationReceived);
        (await NotificationCountAsync(_s.Tutor.UserId)).ShouldBe(0);

        await laptop.Connection.StopAsync(Ct);
        await HubClient.EventuallyAsync(
            () => !presence.IsConnected(RealtimeHub.Chat, _s.Tutor.UserId),
            "Chưa gỡ kết nối cuối."
        );
        var whileOffline = await SendTextAsync(conversation, studentToken, "Thầy có đó không");
        var notice = await tutorNotifications.WaitForAsync(RealtimeEventNames.NotificationReceived);
        notice.GetProperty("type").GetString().ShouldBe("NewMessage");
        notice.GetProperty("data").GetProperty("messageId").GetGuid().ShouldBe(whileOffline);
        (await NotificationCountAsync(_s.Tutor.UserId)).ShouldBe(1);
    }

    // ---------- Mở hội thoại đồng thời từ hai phía ----------

    /// <summary>
    /// Học viên (gửi tutorId) và gia sư (gửi studentId, đã có lịch trả tiền) cùng mở hội thoại song song: đúng một hội
    /// thoại, mọi request thành công với cùng id, đúng một request trả 201.
    /// </summary>
    [Fact]
    public async Task ParallelStart_FromStudentAndTutorSides_YieldsSingleConversation()
    {
        var student = await _s.StudentAsync("Học viên Hoa");
        await _s.BookPaidAsync(student);
        var studentToken = _s.StudentToken(student);
        var tutorToken = _s.TutorToken();

        var requests = Enumerable
            .Range(0, 8)
            .Select(i =>
                i % 2 == 0
                    ? _s.SendAsync(
                        HttpMethod.Post,
                        Base,
                        studentToken,
                        new { tutorId = _s.Tutor.Id }
                    )
                    : _s.SendAsync(HttpMethod.Post, Base, tutorToken, new { studentId = student })
            );
        var responses = await Task.WhenAll(requests);

        var ids = new HashSet<Guid>();
        var createdCount = 0;
        foreach (var response in responses)
        {
            using (response)
            {
                response.IsSuccessStatusCode.ShouldBeTrue(
                    await PaymentScenario.TextAsync(response)
                );
                if (response.StatusCode == HttpStatusCode.Created)
                {
                    createdCount++;
                }

                ids.Add((await ReadAsync(response)).GetProperty("id").GetGuid());
            }
        }

        ids.Count.ShouldBe(1);
        createdCount.ShouldBe(1);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Conversations.CountAsync(Ct)).ShouldBe(1);
        (await db.ConversationParticipants.CountAsync(Ct)).ShouldBe(2);
    }

    // ---------- Đính kèm (R4) ----------

    public static TheoryData<string, string> AcceptedOffice =>
        new()
        {
            { "xlsx", "bang-diem.xlsx" },
            { "pptx", "bai-giang.pptx" },
            { "docx", "DE-CUONG.DOCX" },
        };

    [Theory]
    [MemberData(nameof(AcceptedOffice))]
    public async Task OfficeDocuments_WithMatchingStructure_AreAccepted(string kind, string name)
    {
        var (student, conversation) = await StudentConversationAsync();

        var dto = await UploadOkAsync(conversation, _s.StudentToken(student), Office(kind), name);

        dto.GetProperty("isImage").GetBoolean().ShouldBeFalse();
        dto.GetProperty("contentType")
            .GetString()
            .ShouldBe(
                kind switch
                {
                    "xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "pptx" =>
                        "application/vnd.openxmlformats-officedocument.presentationml.presentation",
                    _ => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                }
            );
    }

    public static TheoryData<string, string> FakeOffice =>
        new()
        {
            // ZIP có [Content_Types].xml nhưng không có thư mục phần chính.
            { "types-only", "bai.docx" },
            // Có word/ nhưng thiếu [Content_Types].xml.
            { "no-types", "bai.docx" },
            // ZIP thường (jar/zip) đặt đuôi Office.
            { "plain-zip", "bang.xlsx" },
            { "plain-zip", "slide.pptx" },
            // PPTX đặt đuôi DOCX.
            { "pptx", "bai.docx" },
            // DOCX hợp lệ đổi đuôi .zip (zip không được hỗ trợ).
            { "docx", "bai.zip" },
            // Chỉ có chữ ký PK, thân hỏng.
            { "truncated", "bai.docx" },
            // ZIP đặt đuôi .txt (không phải UTF-8 thuần).
            { "docx", "ghi-chu.txt" },
        };

    [Theory]
    [MemberData(nameof(FakeOffice))]
    public async Task FakeOfficeOrPlainZip_IsRejected_AndNothingStored(string kind, string name)
    {
        var (student, conversation) = await StudentConversationAsync();
        var bytes = kind switch
        {
            "types-only" => Zip(("[Content_Types].xml", "<Types/>"), ("docProps/app.xml", "<x/>")),
            "no-types" => Zip(("word/document.xml", "<w:document/>")),
            "plain-zip" => Zip(("readme.txt", "x"), ("evil.exe", "MZ")),
            "truncated" => [0x50, 0x4B, 0x03, 0x04, .. new byte[64]],
            _ => Office(kind),
        };

        var filesBefore = StoredFileCount();
        using var response = await UploadAsync(conversation, _s.StudentToken(student), bytes, name);

        response.StatusCode.ShouldBe(
            HttpStatusCode.BadRequest,
            await PaymentScenario.TextAsync(response)
        );
        (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe("chat.file_invalid_type");
        (await AttachmentCountAsync()).ShouldBe(0);
        StoredFileCount().ShouldBe(filesBefore);
    }

    [Fact]
    public async Task EmptyOrOversizedFile_IsRejected_ExactLimitAccepted()
    {
        var (student, conversation) = await StudentConversationAsync();
        var token = _s.StudentToken(student);

        using (var empty = await UploadAsync(conversation, token, [], "rong.txt"))
        {
            empty.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await AuthApi.ReadProblemCodeAsync(empty)).ShouldBe("chat.file_empty");
        }

        var tooBig = new byte[ChatAttachment.MaxFileSizeBytes + 1];
        PngBytes.CopyTo(tooBig, 0);
        using (var big = await UploadAsync(conversation, token, tooBig, "lon.png"))
        {
            big.StatusCode.ShouldBe(
                HttpStatusCode.BadRequest,
                await PaymentScenario.TextAsync(big)
            );
            (await AuthApi.ReadProblemCodeAsync(big)).ShouldBe("chat.file_too_large");
        }

        (await AttachmentCountAsync()).ShouldBe(0);

        var exact = new byte[ChatAttachment.MaxFileSizeBytes];
        PngBytes.CopyTo(exact, 0);
        var accepted = await UploadOkAsync(conversation, token, exact, "vua.png");
        accepted.GetProperty("sizeBytes").GetInt64().ShouldBe(ChatAttachment.MaxFileSizeBytes);
    }

    [Fact]
    public async Task Upload_ToUnknownConversation_Is404_AndAnonymousIs401()
    {
        var student = await _s.StudentAsync();
        using (
            var unknown = await UploadAsync(
                Guid.CreateVersion7(),
                _s.StudentToken(student),
                PngBytes,
                "a.png"
            )
        )
        {
            unknown.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await AuthApi.ReadProblemCodeAsync(unknown)).ShouldBe("chat.conversation_not_found");
        }

        using var client = Factory.CreateClient();
        using var form = new MultipartFormDataContent();
        form.Add(new ByteArrayContent(PngBytes), "file", "a.png");
        using var anonymous = await client.PostAsync(
            $"{Base}/{Guid.CreateVersion7()}/attachments",
            form,
            Ct
        );
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    // ---------- Kích thước message hub (R6) ----------

    /// <summary>Message hub &gt; 64 KB ⇒ server đóng kết nối; không có tin nào được lưu/đẩy.</summary>
    [Fact]
    public async Task HubMessage_Over64KB_ClosesConnection_AndSavesNothing()
    {
        var (student, conversation) = await StudentConversationAsync();
        await using var tutorHub = await ChatClientAsync(_s.TutorToken());
        await using var hub = await ChatClientAsync(_s.StudentToken(student));
        var closed = new TaskCompletionSource<Exception?>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );
        hub.Connection.Closed += ex =>
        {
            closed.TrySetResult(ex);
            return Task.CompletedTask;
        };

        Exception? invokeError = null;
        try
        {
            await hub.Connection.InvokeAsync<JsonElement>(
                "SendMessage",
                conversation,
                new { type = "Text", content = new string('a', 70 * 1024) },
                Ct
            );
        }
#pragma warning disable CA1031 // Kiểu lỗi phụ thuộc thời điểm đóng kết nối — chỉ cần có lỗi.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            invokeError = ex;
        }

        invokeError.ShouldNotBeNull("Message vượt 64 KB phải bị từ chối.");
        await closed.Task.WaitAsync(HubClient.DefaultTimeout, Ct);
        hub.Connection.State.ShouldBe(HubConnectionState.Disconnected);
        await tutorHub.ShouldNotReceiveAsync(RealtimeEventNames.MessageReceived);
        (await MessageIdsAsync(conversation)).ShouldBeEmpty();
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

    private static Task<JsonElement> SendViaHubAsync(
        HubClient hub,
        Guid conversation,
        object body
    ) => hub.Connection.InvokeAsync<JsonElement>("SendMessage", conversation, body, Ct);

    private static async Task ShouldFailAsync(Func<Task> call, string code) =>
        (await Should.ThrowAsync<HubException>(call)).Message.ShouldContain(code);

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
        // Client khai báo Content-Type Office — server phải bỏ qua và kiểm nội dung.
        file.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        );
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
        return await ReadAsync(response);
    }

    private static Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        Tutors.TutorApi.ReadAsync(response);

    private static byte[] Office(string kind) =>
        kind switch
        {
            "xlsx" => Zip(("[Content_Types].xml", "<Types/>"), ("xl/workbook.xml", "<workbook/>")),
            "pptx" => Zip(
                ("[Content_Types].xml", "<Types/>"),
                ("ppt/presentation.xml", "<presentation/>")
            ),
            _ => Zip(("[Content_Types].xml", "<Types/>"), ("word/document.xml", "<w:document/>")),
        };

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

    private async Task<List<Guid>> MessageIdsAsync(Guid conversation)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversation)
            .Select(m => m.Id)
            .ToListAsync(Ct);
    }

    private int StoredFileCount() =>
        Directory.Exists(Factory.UploadRoot)
            ? Directory.EnumerateFiles(Factory.UploadRoot, "*", SearchOption.AllDirectories).Count()
            : 0;

    private async Task<int> AttachmentCountAsync()
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .ChatAttachments.CountAsync(Ct);
    }

    private async Task<int> NotificationCountAsync(Guid userId)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Notifications.CountAsync(
                n => n.UserId == userId && n.Type == NotificationType.NewMessage,
                Ct
            );
    }
}
