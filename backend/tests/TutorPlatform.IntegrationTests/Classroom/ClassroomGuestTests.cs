using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Classroom;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Khách vào lớp học thử bằng mã QR (Đợt 16): chỉ gia sư mời được; mã sai/hết hạn/thu hồi bị chặn; giới hạn số khách;
/// token khách không dùng được cho API hay hub có đăng nhập; khách chỉ xem, thả "Đã hiểu"/"Chậm lại" và trả lời kiểm tra
/// nhanh (điểm theo tốc độ, bảng xếp hạng trực tiếp, không lộ đáp án câu đang mở).
/// </summary>
public class ClassroomGuestTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Lựa chọn có nội dung: lựa chọn trơn "A".."D" bị QuizQuality (Đợt 20) chặn như đầu ra lỗi của model.
    private static readonly string[] Options = ["x = 1", "x = 2", "x = 3", "x = 4"];
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
        Factory.FakeAi.Reset();
    }

    public override ValueTask DisposeAsync()
    {
        Factory.FakeAi.Reset();
        GC.SuppressFinalize(this);
        return base.DisposeAsync();
    }

    private async Task<(BookingSession Session, Guid Student)> LessonAsync()
    {
        var student = await _s.StudentAsync("Học viên Khách");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        var target = session.StartsAt + TimeSpan.FromMinutes(5);
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }

        return (session, student);
    }

    private async Task<HttpResponseMessage> SendAsync(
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

    private Task<HttpResponseMessage> InviteAsync(
        Guid session,
        string? token,
        object? body = null
    ) =>
        SendAsync(
            HttpMethod.Post,
            $"/api/classroom/sessions/{session}/guest-invite",
            token,
            body ?? new { }
        );

    private Task<HttpResponseMessage> JoinAsync(string? code, string? name) =>
        SendAsync(HttpMethod.Post, "/api/classroom/guest/join", null, new { code, name });

    private static async Task<JsonElement> OkJsonAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.StatusCode.ShouldBe(
                HttpStatusCode.OK,
                await response.Content.ReadAsStringAsync(Ct)
            );
            return await TutorApi.ReadAsync(response);
        }
    }

    /// <summary>Đợt 19: khoá máy chiếu sau "#k=" trong <c>presentUrl</c> của lời mời (chỉ gia sư nhận được).</summary>
    private static string PresenterKey(JsonElement invite)
    {
        var url = invite.GetProperty("presentUrl").GetString()!;
        var code = invite.GetProperty("code").GetString()!;
        url.ShouldContain($"/trinh-chieu/{code}#k=");
        return url[(url.IndexOf("#k=", StringComparison.Ordinal) + 3)..];
    }

    [Fact]
    public async Task Dot19_Present_NeedsTutorsPresenterKey_CodeAloneRejected()
    {
        var (session, student) = await LessonAsync();
        var tutorToken = _s.TutorToken();
        var invite = await OkJsonAsync(await InviteAsync(session.Id, tutorToken));
        var code = invite.GetProperty("code").GetString()!;
        var key = PresenterKey(invite);

        // Chỉ có mã QR (công khai): thiếu khoá ⇒ 400, khoá đoán ⇒ 404 như mã sai.
        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(HttpMethod.Post, "/api/classroom/guest/present", null, new { code }),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(
                HttpMethod.Post,
                "/api/classroom/guest/present",
                null,
                new { code, key = key == "AAAAAAAA" ? "BBBBBBBB" : "AAAAAAAA" }
            ),
            HttpStatusCode.NotFound,
            "classroom.guest_invite_not_found"
        );

        // Khoá đúng ⇒ vé máy chiếu; GET lời mời của gia sư trả cùng khoá.
        (
            await OkJsonAsync(
                await SendAsync(
                    HttpMethod.Post,
                    "/api/classroom/guest/present",
                    null,
                    new { code, key }
                )
            )
        )
            .GetProperty("token")
            .GetString()
            .ShouldNotBeNullOrEmpty();
        PresenterKey(
                await OkJsonAsync(
                    await SendAsync(
                        HttpMethod.Get,
                        $"/api/classroom/sessions/{session.Id}/guest-invite",
                        tutorToken
                    )
                )
            )
            .ShouldBe(key);

        // Khách và học viên không thấy khoá: phản hồi vào lớp của khách không có, học viên không xem được lời mời.
        var joinedRaw = await (await JoinAsync(code, "Thầy Hùng")).Content.ReadAsStringAsync(Ct);
        joinedRaw.ShouldNotContain(key);
        using var asStudent = await SendAsync(
            HttpMethod.Get,
            $"/api/classroom/sessions/{session.Id}/guest-invite",
            _s.StudentToken(student)
        );
        (await asStudent.Content.ReadAsStringAsync(Ct)).ShouldNotContain(key);
    }

    private Task<HubClient> GuestHubAsync(string token) =>
        HubClient.ConnectAsync(
            Factory,
            $"{GuestClassroomHub.Path}?{GuestClassroomHub.TokenQuery}={Uri.EscapeDataString(token)}",
            null
        );

    private static string QuizJson(int correct) =>
        JsonSerializer.Serialize(
            new
            {
                questions = Enumerable
                    .Range(1, 3)
                    .Select(i => new
                    {
                        question = $"Câu {i}: tổng hai nghiệm?",
                        options = Options,
                        correctIndex = correct,
                        explanation = "Hệ thức Vi-ét.",
                    }),
            },
            Web
        );

    [Fact]
    public async Task OnlyTheSessionTutor_CanInvite_StudentGets403_OutsiderGets404_Anonymous401()
    {
        var (session, student) = await LessonAsync();
        var outsider = await _s.StudentAsync("Người ngoài");

        using (var anon = await InviteAsync(session.Id, null))
        {
            anon.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await InviteAsync(session.Id, _s.StudentToken(student)),
            HttpStatusCode.Forbidden,
            "classroom.guest_tutor_only"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await InviteAsync(session.Id, _s.StudentToken(outsider)),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(
                HttpMethod.Get,
                $"/api/classroom/sessions/{session.Id}/guest-invite",
                _s.StudentToken(student)
            ),
            HttpStatusCode.Forbidden,
            "classroom.guest_tutor_only"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(
                HttpMethod.Delete,
                $"/api/classroom/sessions/{session.Id}/guest-invite",
                _s.StudentToken(student)
            ),
            HttpStatusCode.Forbidden,
            "classroom.guest_tutor_only"
        );

        var invite = await OkJsonAsync(await InviteAsync(session.Id, _s.TutorToken()));
        var code = invite.GetProperty("code").GetString()!;
        code.Length.ShouldBe(6);
        code.ShouldAllBe(c => char.IsAsciiDigit(c));
        invite.GetProperty("joinPath").GetString().ShouldBe($"/khach/{code}");
        invite.GetProperty("joinUrl").GetString()!.ShouldEndWith($"/khach/{code}");
        invite.GetProperty("joinUrl").GetString()!.ShouldStartWith("http");
        invite.GetProperty("maxGuests").GetInt32().ShouldBe(GuestRules.DefaultMaxGuests);
        // Hạn mặc định 30 phút.
        invite
            .GetProperty("expiresAt")
            .GetDateTimeOffset()
            .ShouldBe(Factory.Time.GetUtcNow().AddMinutes(30), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task OutsideClassWindow_CannotInvite()
    {
        var student = await _s.StudentAsync("Học viên Sớm");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        // Buổi học chưa tới giờ (cửa sổ vào lớp chưa mở) ⇒ 400.
        session.StartsAt.ShouldBeGreaterThan(Factory.Time.GetUtcNow().AddHours(1));
        await PaymentScenario.ShouldBeProblemAsync(
            await InviteAsync(session.Id, _s.TutorToken()),
            HttpStatusCode.BadRequest,
            "classroom.outside_window"
        );
    }

    [Fact]
    public async Task Join_ValidatesCodeAndName_WrongCode404_Full409_InviteCappedAtRoomClose()
    {
        var (session, _) = await LessonAsync();
        // Xin 120 phút nhưng phòng đóng sớm hơn ⇒ hạn = giờ đóng phòng.
        var invite = await OkJsonAsync(
            await InviteAsync(session.Id, _s.TutorToken(), new { minutes = 120, maxGuests = 2 })
        );
        var code = invite.GetProperty("code").GetString()!;
        var settings = Factory.Services.GetRequiredService<ClassroomSettings>();
        invite
            .GetProperty("expiresAt")
            .GetDateTimeOffset()
            .ShouldBeLessThanOrEqualTo(settings.JoinUntil(session.EndsAt));

        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync("12ab56", "An"),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync(code, "   "),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync(code, new string('a', 41)),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync(code, "An‮evil"),
            HttpStatusCode.BadRequest,
            "validation_failed"
        );
        var wrong = code == "000000" ? "000001" : "000000";
        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync(wrong, "An"),
            HttpStatusCode.NotFound,
            "classroom.guest_invite_not_found"
        );

        var first = await OkJsonAsync(await JoinAsync(code, "  Cô   Lan  "));
        first.GetProperty("name").GetString().ShouldBe("Cô Lan");
        first.GetProperty("sessionId").GetGuid().ShouldBe(session.Id);
        first.GetProperty("token").GetString()!.Length.ShouldBeGreaterThanOrEqualTo(40);
        await OkJsonAsync(await JoinAsync(code, "Thầy Minh"));
        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync(code, "Người thứ ba"),
            HttpStatusCode.Conflict,
            "classroom.guest_invite_full"
        );

        // Gia sư thấy danh sách khách.
        var status = await OkJsonAsync(
            await SendAsync(
                HttpMethod.Get,
                $"/api/classroom/sessions/{session.Id}/guest-invite",
                _s.TutorToken()
            )
        );
        status
            .GetProperty("guests")
            .EnumerateArray()
            .Select(g => g.GetString())
            .ShouldBe(["Cô Lan", "Thầy Minh"]);
    }

    [Fact]
    public async Task GuestToken_IsNotAnApiOrClassroomHubCredential_BadTokenRejectedByGuestHub()
    {
        var (session, _) = await LessonAsync();
        var code = (await OkJsonAsync(await InviteAsync(session.Id, _s.TutorToken())))
            .GetProperty("code")
            .GetString()!;
        var token = (await OkJsonAsync(await JoinAsync(code, "Khách")))
            .GetProperty("token")
            .GetString()!;

        using (
            var api = await SendAsync(
                HttpMethod.Get,
                $"/api/classroom/sessions/{session.Id}",
                token
            )
        )
        {
            api.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        }

        await Should.ThrowAsync<Exception>(async () =>
        {
            await using var hub = await HubClient.ConnectAsync(Factory, ClassroomHub.Path, token);
            await hub.Connection.InvokeAsync<JsonElement>("JoinSession", session.Id, Ct);
        });

        // Token bịa ⇒ hub khách cắt kết nối, không gọi được gì.
        await Should.ThrowAsync<Exception>(async () =>
        {
            await using var hub = await GuestHubAsync("khong-phai-token-that");
            await hub.Connection.InvokeAsync<JsonElement>("Join", Ct);
        });

        // Token thật ⇒ thông tin lớp, không có kiểm tra nhanh.
        await using var guest = await GuestHubAsync(token);
        var room = await guest.Connection.InvokeAsync<JsonElement>("Join", Ct);
        room.GetProperty("sessionId").GetGuid().ShouldBe(session.Id);
        room.GetProperty("liveQuiz").ValueKind.ShouldBe(JsonValueKind.Null);
        room.GetProperty("tutorName").GetString().ShouldNotBeNullOrEmpty();
    }

    /// <summary>
    /// Đợt 17: lời mời + khách lưu ở bảng guest_invites ⇒ "khởi động lại API" (kho trong bộ nhớ mới, nạp từ DB) thì mã
    /// và token khách vẫn dùng được; DB chỉ giữ băm token; thu hồi rồi thì không nạp lại.
    /// </summary>
    [Fact]
    public async Task Invite_SurvivesApiRestart_TokenStillWorks_RevokeIsPersisted()
    {
        var (session, _) = await LessonAsync();
        var tutorToken = _s.TutorToken();
        var code = (await OkJsonAsync(await InviteAsync(session.Id, tutorToken)))
            .GetProperty("code")
            .GetString()!;
        var token = (await OkJsonAsync(await JoinAsync(code, "Thầy Hùng")))
            .GetProperty("token")
            .GetString()!;

        var now = Factory.Time.GetUtcNow();
        var restarted = new GuestInviteStore();
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.GuestInviteGuests.SingleAsync(Ct);
            row.Name.ShouldBe("Thầy Hùng");
            row.TokenHash.ShouldBe(GuestInviteStore.HashToken(token));
            row.TokenHash.ShouldNotContain(token);

            var repository = scope.ServiceProvider.GetRequiredService<IGuestInviteRepository>();
            foreach (var invite in await repository.LoadActiveAsync(now, Ct))
            {
                restarted.Restore(invite, now);
            }
        }

        restarted.Authenticate(token, now)!.Name.ShouldBe("Thầy Hùng");
        restarted.Get(session.Id, now)!.Code.ShouldBe(code);
        restarted.Join(code, "Cô Mai", now).Status.ShouldBe(GuestJoinStatus.Joined);

        (
            await OkJsonAsync(
                await SendAsync(
                    HttpMethod.Delete,
                    $"/api/classroom/sessions/{session.Id}/guest-invite",
                    tutorToken
                )
            )
        )
            .GetBoolean()
            .ShouldBeTrue();
        await using (var scope = Factory.CreateScope())
        {
            var repository = scope.ServiceProvider.GetRequiredService<IGuestInviteRepository>();
            (await repository.LoadActiveAsync(now, Ct)).ShouldBeEmpty();
        }
    }

    [Fact]
    public async Task Expiry_And_Revoke_CutOffGuests()
    {
        var (session, _) = await LessonAsync();
        var tutorToken = _s.TutorToken();
        var code = (
            await OkJsonAsync(await InviteAsync(session.Id, tutorToken, new { minutes = 10 }))
        )
            .GetProperty("code")
            .GetString()!;
        var token = (await OkJsonAsync(await JoinAsync(code, "Khách")))
            .GetProperty("token")
            .GetString()!;
        await using (var guest = await GuestHubAsync(token))
        {
            await guest.Connection.InvokeAsync<JsonElement>("Join", Ct);
            Factory.Time.Advance(TimeSpan.FromMinutes(11));
            (
                await Should.ThrowAsync<HubException>(() =>
                    guest.Connection.InvokeAsync<JsonElement>("Join", Ct)
                )
            ).Message.ShouldContain("classroom.guest_unauthorized");
        }

        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync(code, "Muộn"),
            HttpStatusCode.NotFound,
            "classroom.guest_invite_not_found"
        );

        // Mời lại ⇒ mã mới; thu hồi ⇒ khách nhận GuestSessionEnded và token hết hiệu lực.
        var code2 = (await OkJsonAsync(await InviteAsync(session.Id, tutorToken)))
            .GetProperty("code")
            .GetString()!;
        var token2 = (await OkJsonAsync(await JoinAsync(code2, "Khách 2")))
            .GetProperty("token")
            .GetString()!;
        await using var guest2 = await GuestHubAsync(token2);
        await guest2.Connection.InvokeAsync<JsonElement>("Join", Ct);
        var revoked = await OkJsonAsync(
            await SendAsync(
                HttpMethod.Delete,
                $"/api/classroom/sessions/{session.Id}/guest-invite",
                tutorToken
            )
        );
        revoked.GetBoolean().ShouldBeTrue();
        (await guest2.WaitForAsync(RealtimeEventNames.GuestSessionEnded))
            .GetProperty("sessionId")
            .GetGuid()
            .ShouldBe(session.Id);
        (
            await Should.ThrowAsync<HubException>(() =>
                guest2.Connection.InvokeAsync<JsonElement>("Join", Ct)
            )
        ).Message.ShouldContain("classroom.guest_unauthorized");
        await PaymentScenario.ShouldBeProblemAsync(
            await JoinAsync(code2, "Muộn"),
            HttpStatusCode.NotFound,
            "classroom.guest_invite_not_found"
        );
    }

    /// <summary>
    /// Đợt 18 (lỗi từ /code-review): khách của lời mời đã bị TẠO LẠI hoặc đã HẾT HẠN vẫn nằm trong nhóm SignalR của buổi
    /// và tiếp tục nhận hỏi đáp/kiểm tra nhanh/bình chọn. Nay nhóm theo mã mời: tạo lại ⇒ khách cũ nhận
    /// GuestSessionEnded và không nhận gì nữa; hết hạn ⇒ không ai nhận.
    /// </summary>
    [Fact]
    public async Task Dot18_RecreatedOrExpiredInvite_OldGuestsStopReceivingClassEvents()
    {
        var (session, student) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        var oldCode = (await OkJsonAsync(await InviteAsync(id, tutorToken)))
            .GetProperty("code")
            .GetString()!;
        var oldToken = (await OkJsonAsync(await JoinAsync(oldCode, "Khách cũ")))
            .GetProperty("token")
            .GetString()!;
        await using var learner = await HubClient.ConnectAsync(
            Factory,
            ClassroomHub.Path,
            _s.StudentToken(student)
        );
        await learner.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await using var oldGuest = await GuestHubAsync(oldToken);
        await oldGuest.Connection.InvokeAsync<JsonElement>("Join", Ct);

        // Gia sư tạo lại lời mời (mã mới, lời mời 10 phút).
        var newCode = (await OkJsonAsync(await InviteAsync(id, tutorToken, new { minutes = 10 })))
            .GetProperty("code")
            .GetString()!;
        newCode.ShouldNotBe(oldCode);
        (await oldGuest.WaitForAsync(RealtimeEventNames.GuestSessionEnded))
            .GetProperty("sessionId")
            .GetGuid()
            .ShouldBe(id);
        var newToken = (await OkJsonAsync(await JoinAsync(newCode, "Khách mới")))
            .GetProperty("token")
            .GetString()!;
        await using var newGuest = await GuestHubAsync(newToken);
        await newGuest.Connection.InvokeAsync<JsonElement>("Join", Ct);

        await learner.Connection.InvokeAsync<JsonElement>(
            "AskQuestion",
            id,
            "Vì sao Δ < 0 thì vô nghiệm?",
            Ct
        );
        await newGuest.WaitForAsync(RealtimeEventNames.GuestQnaChanged);
        await oldGuest.ShouldNotReceiveAsync(RealtimeEventNames.GuestQnaChanged);

        // Lời mời mới hết hạn ⇒ khách mới cũng thôi nhận.
        Factory.Time.Advance(TimeSpan.FromMinutes(11));
        await learner.Connection.InvokeAsync<JsonElement>(
            "AskQuestion",
            id,
            "Nghiệm kép là gì ạ?",
            Ct
        );
        await newGuest.ShouldNotReceiveAsync(RealtimeEventNames.GuestQnaChanged);
        await oldGuest.ShouldNotReceiveAsync(RealtimeEventNames.GuestQnaChanged);
    }

    /// <summary>
    /// Đợt 17 — hỏi đáp kiểu Slido + máy chiếu: học viên và khách gửi câu hỏi ẩn danh, thích để đẩy lên, gia sư đánh dấu
    /// đã trả lời/ẩn; máy chiếu (vé theo mã) nhận mọi thay đổi nhưng không gửi/thích được và không tính vào số khách.
    /// </summary>
    private static readonly string[] YesNo = ["Rồi", "Chưa"];
    private static readonly string[] DuplicateOptions = ["Rồi", " rồi "];
    private static readonly string[] RootCounts = ["0", "1", "2"];

    [Fact]
    public async Task Poll_TutorStarts_StudentAndGuestVote_ResultsLive_CloseStopsVotes()
    {
        var (session, student) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        var invite = await OkJsonAsync(await InviteAsync(id, tutorToken));
        var code = invite.GetProperty("code").GetString()!;
        var key = PresenterKey(invite);
        var guestToken = (await OkJsonAsync(await JoinAsync(code, "Cô Dung")))
            .GetProperty("token")
            .GetString()!;
        var presenterToken = (
            await OkJsonAsync(
                await SendAsync(
                    HttpMethod.Post,
                    "/api/classroom/guest/present",
                    null,
                    new { code, key }
                )
            )
        )
            .GetProperty("token")
            .GetString()!;

        await using var tutor = await HubClient.ConnectAsync(
            Factory,
            ClassroomHub.Path,
            tutorToken
        );
        await using var learner = await HubClient.ConnectAsync(
            Factory,
            ClassroomHub.Path,
            _s.StudentToken(student)
        );
        await tutor.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await learner.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await using var guest = await GuestHubAsync(guestToken);
        await using var projector = await GuestHubAsync(presenterToken);
        (await projector.Connection.InvokeAsync<JsonElement>("Join", Ct))
            .GetProperty("poll")
            .GetProperty("poll")
            .ValueKind.ShouldBe(JsonValueKind.Null);

        // Học viên không mở được; lựa chọn trùng ⇒ không hợp lệ.
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>(
                    "StartPoll",
                    id,
                    "Bạn hiểu bài chưa?",
                    YesNo,
                    Ct
                )
            )
        ).Message.ShouldContain("classroom.poll_tutor_only");
        (
            await Should.ThrowAsync<HubException>(() =>
                tutor.Connection.InvokeAsync<JsonElement>(
                    "StartPoll",
                    id,
                    "Bạn hiểu bài chưa?",
                    DuplicateOptions,
                    Ct
                )
            )
        ).Message.ShouldContain("classroom.poll_invalid");

        var started = await tutor.Connection.InvokeAsync<JsonElement>(
            "StartPoll",
            id,
            "Phương trình x² + 1 = 0 có mấy nghiệm?",
            RootCounts,
            Ct
        );
        var pollId = started.GetProperty("poll").GetProperty("pollId").GetGuid();
        (await projector.WaitForAsync(RealtimeEventNames.GuestPollChanged))
            .GetProperty("options")
            .GetArrayLength()
            .ShouldBe(3);
        await learner.WaitForAsync(RealtimeEventNames.PollChanged);

        // Học viên chọn rồi đổi ý; khách chọn; gia sư không bình chọn; máy chiếu chỉ xem.
        await learner.Connection.InvokeAsync<JsonElement>("VotePoll", id, pollId, 1, Ct);
        var mine = await learner.Connection.InvokeAsync<JsonElement>("VotePoll", id, pollId, 0, Ct);
        mine.GetProperty("myVote").GetInt32().ShouldBe(0);
        var afterGuest = await guest.Connection.InvokeAsync<JsonElement>("VotePoll", pollId, 0, Ct);
        var poll = afterGuest.GetProperty("poll");
        poll.GetProperty("totalVotes").GetInt32().ShouldBe(2);
        poll.GetProperty("options")[0].GetProperty("votes").GetInt32().ShouldBe(2);
        poll.GetProperty("options")[1].GetProperty("votes").GetInt32().ShouldBe(0);
        (
            await Should.ThrowAsync<HubException>(() =>
                tutor.Connection.InvokeAsync<JsonElement>("VotePoll", id, pollId, 0, Ct)
            )
        ).Message.ShouldContain("classroom.poll_students_only");
        (
            await Should.ThrowAsync<HubException>(() =>
                projector.Connection.InvokeAsync<JsonElement>("VotePoll", pollId, 2, Ct)
            )
        ).Message.ShouldContain("classroom.guest_unauthorized");
        (
            await Should.ThrowAsync<HubException>(() =>
                guest.Connection.InvokeAsync<JsonElement>("VotePoll", pollId, 7, Ct)
            )
        ).Message.ShouldContain("classroom.poll_not_found");

        // Vào lại: thấy lựa chọn của mình. Gia sư đóng ⇒ không chọn được nữa, kết quả giữ nguyên.
        (await learner.Connection.InvokeAsync<JsonElement>("GetPoll", id, Ct))
            .GetProperty("myVote")
            .GetInt32()
            .ShouldBe(0);
        var closed = await tutor.Connection.InvokeAsync<JsonElement>("ClosePoll", id, pollId, Ct);
        closed.GetProperty("poll").GetProperty("closed").GetBoolean().ShouldBeTrue();
        closed.GetProperty("poll").GetProperty("totalVotes").GetInt32().ShouldBe(2);
        (
            await Should.ThrowAsync<HubException>(() =>
                guest.Connection.InvokeAsync<JsonElement>("VotePoll", pollId, 1, Ct)
            )
        ).Message.ShouldContain("classroom.poll_closed");
    }

    [Fact]
    public async Task Qna_StudentsAndGuestsAskAndLike_TutorModerates_PresenterReadOnly()
    {
        var (session, student) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        var invite = await OkJsonAsync(await InviteAsync(id, tutorToken, new { maxGuests = 1 }));
        var code = invite.GetProperty("code").GetString()!;
        var key = PresenterKey(invite);
        var guestToken = (await OkJsonAsync(await JoinAsync(code, "Thầy Hùng")))
            .GetProperty("token")
            .GetString()!;

        // Máy chiếu: mã sai ⇒ 404; mã đúng ⇒ vé, không chiếm chỗ khách (lời mời 1 khách đã đủ).
        await PaymentScenario.ShouldBeProblemAsync(
            await SendAsync(
                HttpMethod.Post,
                "/api/classroom/guest/present",
                null,
                new { code = "000000" == code ? "111111" : "000000", key }
            ),
            HttpStatusCode.NotFound,
            "classroom.guest_invite_not_found"
        );
        var presenterToken = (
            await OkJsonAsync(
                await SendAsync(
                    HttpMethod.Post,
                    "/api/classroom/guest/present",
                    null,
                    new { code, key }
                )
            )
        )
            .GetProperty("token")
            .GetString()!;

        await using var tutor = await HubClient.ConnectAsync(
            Factory,
            ClassroomHub.Path,
            tutorToken
        );
        await using var learner = await HubClient.ConnectAsync(
            Factory,
            ClassroomHub.Path,
            _s.StudentToken(student)
        );
        await tutor.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await learner.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await using var guest = await GuestHubAsync(guestToken);
        await using var projector = await GuestHubAsync(presenterToken);
        var room = await projector.Connection.InvokeAsync<JsonElement>("Join", Ct);
        room.GetProperty("presenter").GetBoolean().ShouldBeTrue();
        room.GetProperty("qna")
            .GetProperty("qna")
            .GetProperty("questions")
            .GetArrayLength()
            .ShouldBe(0);

        // Học viên hỏi ⇒ máy chiếu + gia sư nhận; không có tên người hỏi.
        var asked = await learner.Connection.InvokeAsync<JsonElement>(
            "AskQuestion",
            id,
            "  Vì sao   Δ < 0 thì vô nghiệm? ",
            Ct
        );
        var first = asked.GetProperty("questions")[0];
        first.GetProperty("text").GetString().ShouldBe("Vì sao Δ < 0 thì vô nghiệm?");
        first.GetProperty("fromGuest").GetBoolean().ShouldBeFalse();
        first.TryGetProperty("name", out _).ShouldBeFalse();
        (await projector.WaitForAsync(RealtimeEventNames.GuestQnaChanged))
            .GetProperty("questions")
            .GetArrayLength()
            .ShouldBe(1);
        await tutor.WaitForAsync(RealtimeEventNames.QnaChanged);

        // Hỏi tiếp ngay ⇒ quá nhanh; khách hỏi câu 2; khách thích câu 2 ⇒ câu 2 lên đầu.
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>("AskQuestion", id, "Câu nữa ạ?", Ct)
            )
        ).Message.ShouldContain("classroom.qna_too_fast");
        var afterGuest = await guest.Connection.InvokeAsync<JsonElement>(
            "AskQuestion",
            "Công thức nghiệm kép là gì?",
            Ct
        );
        var second = afterGuest
            .GetProperty("questions")
            .EnumerateArray()
            .Single(q => q.GetProperty("fromGuest").GetBoolean())
            .GetProperty("id")
            .GetGuid();
        var liked = await learner.Connection.InvokeAsync<JsonElement>(
            "LikeQuestion",
            id,
            second,
            true,
            Ct
        );
        liked.GetProperty("liked").EnumerateArray().Select(e => e.GetGuid()).ShouldBe([second]);
        var top = liked.GetProperty("qna").GetProperty("questions")[0];
        top.GetProperty("id").GetGuid().ShouldBe(second);
        top.GetProperty("likes").GetInt32().ShouldBe(1);

        // Từ ngữ không phù hợp/quá ngắn ⇒ chặn; gia sư không hỏi; học viên không đánh dấu.
        Factory.Time.Advance(TimeSpan.FromSeconds(11));
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>("AskQuestion", id, "a", Ct)
            )
        ).Message.ShouldContain("classroom.qna_question_invalid");
        (
            await Should.ThrowAsync<HubException>(() =>
                tutor.Connection.InvokeAsync<JsonElement>("AskQuestion", id, "Gia sư hỏi?", Ct)
            )
        ).Message.ShouldContain("classroom.qna_students_only");
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync<JsonElement>(
                    "ModerateQuestion",
                    id,
                    second,
                    "answered",
                    Ct
                )
            )
        ).Message.ShouldContain("classroom.qna_tutor_only");

        // Gia sư đánh dấu đã trả lời ⇒ xuống cuối; ẩn câu 1 ⇒ biến mất với mọi người.
        var moderated = await tutor.Connection.InvokeAsync<JsonElement>(
            "ModerateQuestion",
            id,
            second,
            "answered",
            Ct
        );
        var list = moderated.GetProperty("questions");
        list[list.GetArrayLength() - 1].GetProperty("answered").GetBoolean().ShouldBeTrue();
        var firstId = first.GetProperty("id").GetGuid();
        var hidden = await tutor.Connection.InvokeAsync<JsonElement>(
            "ModerateQuestion",
            id,
            firstId,
            "hidden",
            Ct
        );
        hidden
            .GetProperty("questions")
            .EnumerateArray()
            .ShouldNotContain(q => q.GetProperty("id").GetGuid() == firstId);

        // Máy chiếu chỉ xem: không hỏi, không thích, không thả cảm xúc.
        foreach (
            var call in new Func<Task>[]
            {
                () =>
                    projector.Connection.InvokeAsync<JsonElement>(
                        "AskQuestion",
                        "Máy chiếu hỏi?",
                        Ct
                    ),
                () =>
                    projector.Connection.InvokeAsync<JsonElement>("LikeQuestion", second, true, Ct),
                () => projector.Connection.InvokeAsync("SendReaction", "understood", Ct),
            }
        )
        {
            (await Should.ThrowAsync<HubException>(call)).Message.ShouldContain(
                "classroom.guest_unauthorized"
            );
        }

        // Thu hồi lời mời ⇒ vé máy chiếu cũng hết.
        (
            await OkJsonAsync(
                await SendAsync(
                    HttpMethod.Delete,
                    $"/api/classroom/sessions/{id}/guest-invite",
                    tutorToken
                )
            )
        )
            .GetBoolean()
            .ShouldBeTrue();
        (
            await Should.ThrowAsync<HubException>(() =>
                projector.Connection.InvokeAsync<JsonElement>("Join", Ct)
            )
        ).Message.ShouldContain("classroom.guest_unauthorized");
    }

    [Fact]
    public async Task Guest_ReactsAndPlaysLiveQuiz_SpeedPoints_LeaderboardForEveryone_NoAnswerLeak()
    {
        var (session, student) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var now = Factory.Time.GetUtcNow();
            db.Add(
                LectureSegment.Create(
                    ClassroomRoomRef.Session(id),
                    _s.Tutor.UserId,
                    now - TimeSpan.FromMinutes(2),
                    now - TimeSpan.FromMinutes(1),
                    "Hệ thức Vi-ét: tổng hai nghiệm bằng trừ b chia a.",
                    now
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        await using var tutor = await HubClient.ConnectAsync(
            Factory,
            ClassroomHub.Path,
            tutorToken
        );
        await using var learner = await HubClient.ConnectAsync(
            Factory,
            ClassroomHub.Path,
            _s.StudentToken(student)
        );
        await tutor.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await learner.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);

        var code = (await OkJsonAsync(await InviteAsync(id, tutorToken)))
            .GetProperty("code")
            .GetString()!;
        var token = (await OkJsonAsync(await JoinAsync(code, "Hội đồng")))
            .GetProperty("token")
            .GetString()!;
        await using var guest = await GuestHubAsync(token);
        await guest.Connection.InvokeAsync<JsonElement>("Join", Ct);

        // Cảm xúc: chỉ "Đã hiểu"/"Chậm lại"; gia sư nhận GuestReactionReceived.
        await guest.Connection.InvokeAsync("SendReaction", ClassroomReactionKinds.Understood, Ct);
        var reaction = await tutor.WaitForAsync(RealtimeEventNames.GuestReactionReceived);
        reaction.GetProperty("name").GetString().ShouldBe("Hội đồng");
        reaction.GetProperty("kind").GetString().ShouldBe(ClassroomReactionKinds.Understood);
        (
            await Should.ThrowAsync<HubException>(() =>
                guest.Connection.InvokeAsync("SendReaction", ClassroomReactionKinds.RaiseHand, Ct)
            )
        ).Message.ShouldContain("classroom.guest_reaction_not_allowed");

        // Khách không gọi được phương thức của hub học viên (không tồn tại trên hub khách).
        await Should.ThrowAsync<HubException>(() =>
            guest.Connection.InvokeAsync("JoinSession", id, Ct)
        );

        Factory.FakeAi.Reply = QuizJson(correct: 1);
        using (
            var started = await SendAsync(
                HttpMethod.Post,
                $"/api/classroom/sessions/{id}/live-quiz",
                tutorToken
            )
        )
        {
            started.StatusCode.ShouldBe(
                HttpStatusCode.OK,
                await started.Content.ReadAsStringAsync(Ct)
            );
        }

        var pushed = await guest.WaitForAsync(RealtimeEventNames.GuestLiveQuizStarted);
        var quizId = pushed.GetProperty("quizId").GetGuid();
        pushed
            .GetProperty("questions")[0]
            .GetProperty("correctIndex")
            .ValueKind.ShouldBe(JsonValueKind.Null);
        pushed
            .GetProperty("leaderboard")
            .EnumerateArray()
            .Select(e => e.GetProperty("name").GetString())
            .ShouldContain("Hội đồng (khách)");

        Factory.Time.Advance(LiveQuizRules.Countdown + TimeSpan.FromSeconds(5));
        var result = await guest.Connection.InvokeAsync<JsonElement>(
            "AnswerLiveQuiz",
            quizId,
            0,
            1,
            Ct
        );
        result.GetProperty("correct").GetBoolean().ShouldBeTrue();
        result.GetProperty("points").GetInt32().ShouldBe(137);
        (
            await Should.ThrowAsync<HubException>(() =>
                guest.Connection.InvokeAsync<JsonElement>("AnswerLiveQuiz", quizId, 0, 2, Ct)
            )
        ).Message.ShouldContain("classroom.live_quiz_already_answered");

        // Cả gia sư (hub lớp) và khách (hub khách) thấy bảng xếp hạng mới.
        var tutorScores = await tutor.WaitForAsync(RealtimeEventNames.LiveQuizScoresChanged);
        var leader = tutorScores.GetProperty("leaderboard")[0];
        leader.GetProperty("name").GetString().ShouldBe("Hội đồng (khách)");
        leader.GetProperty("score").GetInt32().ShouldBe(137);
        var guestScores = await guest.WaitForAsync(RealtimeEventNames.GuestLiveQuizScoresChanged);

        // Đợt 18: khách không thấy id/họ tên đầy đủ của học viên (bảng của gia sư vẫn đầy đủ).
        var fullRows = tutorScores
            .GetProperty("leaderboard")
            .EnumerateArray()
            .Where(e =>
                !e.GetProperty("name").GetString()!.EndsWith(" (khách)", StringComparison.Ordinal)
            )
            .ToList();
        fullRows.ShouldNotBeEmpty("phòng phải có học viên để kiểm việc che danh tính");
        var guestRows = guestScores.GetProperty("leaderboard").EnumerateArray().ToList();
        guestRows.Count.ShouldBe(tutorScores.GetProperty("leaderboard").GetArrayLength());
        foreach (var row in fullRows)
        {
            var realId = row.GetProperty("userId").GetGuid();
            var realName = row.GetProperty("name").GetString()!;
            guestRows.ShouldNotContain(g => g.GetProperty("userId").GetGuid() == realId);
            guestRows.ShouldContain(g =>
                g.GetProperty("name").GetString() == GuestLeaderboard.ShortName(realName)
            );
        }

        // Câu còn mở: khách chưa thấy đáp án; đóng rồi mới thấy.
        var during = await guest.Connection.InvokeAsync<JsonElement>("GetLiveQuiz", Ct);
        during
            .GetProperty("questions")[0]
            .GetProperty("correctIndex")
            .ValueKind.ShouldBe(JsonValueKind.Null);
        Factory.Time.Advance(LiveQuizRules.QuestionTime);
        var after = await guest.Connection.InvokeAsync<JsonElement>("GetLiveQuiz", Ct);
        after.GetProperty("questions")[0].GetProperty("correctIndex").GetInt32().ShouldBe(1);
        after
            .GetProperty("questions")[1]
            .GetProperty("correctIndex")
            .ValueKind.ShouldBe(JsonValueKind.Null);

        // Gia sư dừng ⇒ khách nhận LiveQuizEnded.
        await tutor.Connection.InvokeAsync<JsonElement>("StopLiveQuiz", id, Ct);
        (await guest.WaitForAsync(RealtimeEventNames.GuestLiveQuizEnded))
            .GetProperty("quizId")
            .GetGuid()
            .ShouldBe(quizId);
    }
}
