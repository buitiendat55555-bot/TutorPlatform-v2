using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Classroom;

/// <summary>
/// Ghi lời giảng (Đợt 2 T2) với Whisper giả: chỉ gia sư bật ghi/tải khúc, khúc được worker nền chép thành đoạn lưu CSDL và
/// phát <c>LectureSegmentAdded</c> cho phòng; âm thanh không lưu; người ngoài không xem được (IDOR).
/// </summary>
public class ClassroomLectureTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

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
        var student = await _s.StudentAsync("Học viên Lan");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        var target = session.StartsAt + TimeSpan.FromMinutes(2);
        var now = Factory.Time.GetUtcNow();
        if (target > now)
        {
            Factory.Time.Advance(target - now);
        }

        return (session, student);
    }

    private Task<HubClient> HubAsync(string token) =>
        HubClient.ConnectAsync(Factory, ClassroomHub.Path, token);

    private async Task<HttpResponseMessage> UploadAsync(Guid session, string token, byte[] wav)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(wav);
        file.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
        form.Add(file, "file", "khuc.wav");
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/classroom/sessions/{session}/lecture/chunks"
        )
        {
            Content = form,
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var client = Factory.CreateClient();
        return await client.SendAsync(request, Ct);
    }

    private async Task<int> SegmentCountAsync(Guid session)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .LectureSegments.CountAsync(s => s.BookingSessionId == session, Ct);
    }

    [Fact]
    public async Task TutorRecords_ChunkTranscribed_SavedAndBroadcast_StudentCanRead()
    {
        var (session, student) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        var studentToken = _s.StudentToken(student);
        await using var tutor = await HubAsync(tutorToken);
        await using var learner = await HubAsync(studentToken);
        (await tutor.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct))
            .GetProperty("lectureRecording")
            .GetBoolean()
            .ShouldBeFalse();
        await learner.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);

        // Chưa bật ghi ⇒ không nhận khúc.
        await PaymentScenario.ShouldBeProblemAsync(
            await UploadAsync(id, tutorToken, TestWav.Wav(seconds: 3)),
            HttpStatusCode.BadRequest,
            "classroom.lecture_not_recording"
        );
        // Học viên không bật ghi được.
        (
            await Should.ThrowAsync<HubException>(() =>
                learner.Connection.InvokeAsync("SetLectureRecording", id, true, Ct)
            )
        ).Message.ShouldContain("classroom.lecture_tutor_only");

        await tutor.Connection.InvokeAsync<JsonElement>("SetLectureRecording", id, true, Ct);
        (await learner.WaitForAsync(RealtimeEventNames.LectureRecordingChanged))
            .GetProperty("recording")
            .GetBoolean()
            .ShouldBeTrue();

        // Học viên không tải lời giảng được.
        await PaymentScenario.ShouldBeProblemAsync(
            await UploadAsync(id, studentToken, TestWav.Wav(seconds: 3)),
            HttpStatusCode.Forbidden,
            "classroom.lecture_tutor_only"
        );

        Factory.FakeAi.SpeechText = "Đạo hàm của x bình phương bằng hai x.";
        using (var ok = await UploadAsync(id, tutorToken, TestWav.Wav(seconds: 5)))
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK, await ok.Content.ReadAsStringAsync(Ct));
            var body = await TutorApi.ReadAsync(ok);
            (
                body.GetProperty("endedAt").GetDateTimeOffset()
                - body.GetProperty("startedAt").GetDateTimeOffset()
            ).ShouldBe(TimeSpan.FromSeconds(5));
        }

        var added = await learner.WaitForAsync(RealtimeEventNames.LectureSegmentAdded);
        // Đợt 8: thuật ngữ toán chép theo âm đọc được chuẩn hoá trước khi lưu (MathTerms).
        added.GetProperty("text").GetString().ShouldBe("Đạo hàm của x² bằng hai x.");
        added.GetProperty("sessionId").GetGuid().ShouldBe(id);
        Factory.FakeAi.LastSpeechBytes.ShouldBe(5 * 16_000 * 2);
        // Đợt 15: Whisper nhận câu mồi thuật ngữ theo môn của buổi học.
        Factory.FakeAi.LastSpeechPrompt.ShouldNotBeNull();
        Factory.FakeAi.LastSpeechPrompt.ShouldStartWith("Bài giảng môn ");
        Factory.FakeAi.LastSpeechPrompt.ShouldContain("Thuật ngữ:");

        var list = await _s.SendOkAsync(
            HttpMethod.Get,
            $"/api/classroom/sessions/{id}/lecture",
            studentToken
        );
        list.GetArrayLength().ShouldBe(1);
        list[0].GetProperty("text").GetString().ShouldStartWith("Đạo hàm");

        // Khúc tiếp theo ngay lập tức ⇒ quá nhanh.
        await PaymentScenario.ShouldBeProblemAsync(
            await UploadAsync(id, tutorToken, TestWav.Wav(seconds: 3)),
            HttpStatusCode.TooManyRequests,
            "classroom.rate_limited"
        );
    }

    [Fact]
    public async Task SilentChunk_NotSaved_OutsiderCannotRead_BadAudioRejected()
    {
        var (session, _) = await LessonAsync();
        var id = session.Id;
        var tutorToken = _s.TutorToken();
        await using var tutor = await HubAsync(tutorToken);
        await tutor.Connection.InvokeAsync<JsonElement>("JoinSession", id, Ct);
        await tutor.Connection.InvokeAsync<JsonElement>("SetLectureRecording", id, true, Ct);

        // Sai định dạng (8 kHz) ⇒ 400, không vào hàng đợi.
        await PaymentScenario.ShouldBeProblemAsync(
            await UploadAsync(id, tutorToken, TestWav.Wav(seconds: 2, rate: 8_000)),
            HttpStatusCode.BadRequest
        );

        // Whisper trả rỗng (im lặng) ⇒ không lưu đoạn nào.
        Factory.FakeAi.SpeechText = "   ";
        Factory.Time.Advance(TimeSpan.FromSeconds(5));
        using (var ok = await UploadAsync(id, tutorToken, TestWav.Wav(seconds: 4)))
        {
            ok.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        await HubClient.EventuallyAsync(
            () => Factory.FakeAi.SpeechCalls > 0,
            "worker phải chép khúc"
        );
        await tutor.ShouldNotReceiveAsync(RealtimeEventNames.LectureSegmentAdded);
        (await SegmentCountAsync(id)).ShouldBe(0);

        // Người ngoài (học viên khác) không xem được lời giảng.
        var stranger = await _s.StudentAsync("Người lạ");
        await PaymentScenario.ShouldBeProblemAsync(
            await _s.SendAsync(
                HttpMethod.Get,
                $"/api/classroom/sessions/{id}/lecture",
                _s.StudentToken(stranger)
            ),
            HttpStatusCode.NotFound,
            "classroom.session_not_found"
        );

        // Tắt ghi ⇒ khúc sau bị từ chối.
        await tutor.Connection.InvokeAsync<JsonElement>("SetLectureRecording", id, false, Ct);
        Factory.Time.Advance(TimeSpan.FromSeconds(5));
        await PaymentScenario.ShouldBeProblemAsync(
            await UploadAsync(id, tutorToken, TestWav.Wav(seconds: 3)),
            HttpStatusCode.BadRequest,
            "classroom.lecture_not_recording"
        );
    }

    [Fact]
    public async Task EmChuaHieu_WithoutLecture_Returns409WithReason_AndDoesNotCallModel()
    {
        var (session, student) = await LessonAsync();
        using var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _s.StudentToken(student)
        );
        using var created = await client.PostAsJsonAsync(
            "/api/ai/conversations",
            new { bookingId = session.BookingId },
            Ct
        );
        created.EnsureSuccessStatusCode();
        var conversation = (await TutorApi.ReadAsync(created)).GetProperty("id").GetGuid();
        var callsBefore = Factory.FakeAi.CallCount;

        using var response = await client.PostAsJsonAsync(
            $"/api/ai/conversations/{conversation}/messages",
            new
            {
                content = "Em chưa hiểu phần thầy vừa giảng.",
                mode = "Explain",
                lectureSessionId = session.Id,
            },
            Ct
        );

        await PaymentScenario.ShouldBeProblemAsync(
            response,
            HttpStatusCode.Conflict,
            "classroom.lecture_empty"
        );
        Factory.FakeAi.CallCount.ShouldBe(callsBefore);
    }

    [Fact]
    public async Task EmChuaHieu_SendsLast3MinutesOfLecture_OnlyForConversationOfSameBooking()
    {
        var (session, student) = await LessonAsync();
        var now = Factory.Time.GetUtcNow();
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.LectureSegments.AddRange(
                TutorPlatform.Domain.Classroom.LectureSegment.Create(
                    session.Id,
                    _s.Tutor.UserId,
                    now.AddMinutes(-10),
                    now.AddMinutes(-10).AddSeconds(15),
                    "Phần cũ về giới hạn dãy số.",
                    now
                ),
                TutorPlatform.Domain.Classroom.LectureSegment.Create(
                    session.Id,
                    _s.Tutor.UserId,
                    now.AddMinutes(-1),
                    now.AddSeconds(-45),
                    "Quy tắc luỹ thừa: đạo hàm của x mũ n bằng n nhân x mũ n trừ một.",
                    now
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        using var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            _s.StudentToken(student)
        );
        async Task<Guid> ConversationAsync(object body)
        {
            using var created = await client.PostAsJsonAsync("/api/ai/conversations", body, Ct);
            created.EnsureSuccessStatusCode();
            return (await TutorApi.ReadAsync(created)).GetProperty("id").GetGuid();
        }

        var conversation = await ConversationAsync(new { bookingId = session.BookingId });
        using (
            var response = await client.SendAsync(
                new HttpRequestMessage(
                    HttpMethod.Post,
                    $"/api/ai/conversations/{conversation}/messages"
                )
                {
                    Content = JsonContent.Create(
                        new
                        {
                            content = "Em chưa hiểu phần thầy vừa giảng.",
                            mode = "Explain",
                            lectureSessionId = session.Id,
                        }
                    ),
                },
                HttpCompletionOption.ResponseHeadersRead,
                Ct
            )
        )
        {
            response.StatusCode.ShouldBe(HttpStatusCode.OK);
            await SseReader.ReadAllAsync(response, Ct);
        }

        var prompt = Factory.FakeAi.LastMessages!;
        prompt[0].Text.ShouldContain("EM CHƯA HIỂU");
        var user = prompt[^1].Text!;
        user.ShouldContain("<loi_giang>");
        // Lời giảng đọc ra đã chuẩn hoá thuật ngữ (Đợt 8): "x mũ n" → "x^n".
        user.ShouldContain("đạo hàm của x^n bằng n nhân x^n trừ một");
        user.ShouldNotContain("giới hạn dãy số");

        // Hội thoại không gắn booking của buổi ⇒ không lấy được lời giảng (chống IDOR).
        var unrelated = await ConversationAsync(new { });
        using var denied = await client.PostAsJsonAsync(
            $"/api/ai/conversations/{unrelated}/messages",
            new { content = "Em chưa hiểu.", lectureSessionId = session.Id },
            Ct
        );
        denied.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await AuthApi.ReadProblemCodeAsync(denied)).ShouldBe("classroom.session_not_found");
    }

    [Fact]
    public async Task AutoSummary_AfterLessonWithLecture_CreatedOnceForStudent_AndOldLecturesPurged()
    {
        var (session, student) = await LessonAsync();
        var now = Factory.Time.GetUtcNow();
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.LectureSegments.Add(
                TutorPlatform.Domain.Classroom.LectureSegment.Create(
                    session.Id,
                    _s.Tutor.UserId,
                    now,
                    now.AddSeconds(15),
                    "Hôm nay ta học quy tắc luỹ thừa của đạo hàm.",
                    now
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        async Task<int> RunAsync()
        {
            await using var scope = Factory.CreateScope();
            return await scope
                .ServiceProvider.GetRequiredService<Mediator.ISender>()
                .Send(new TutorPlatform.Application.Ai.Study.AutoSummarizeLecturesCommand(), Ct);
        }

        // Phòng còn mở (chưa quá endsAt + 30 phút) ⇒ chưa tóm tắt.
        (await RunAsync()).ShouldBe(0);

        Factory.Time.Advance(session.EndsAt.AddMinutes(31) - Factory.Time.GetUtcNow());
        (await RunAsync()).ShouldBe(1);
        Factory.FakeAi.LastMessages![^1].Text.ShouldContain("quy tắc luỹ thừa của đạo hàm");
        Factory.FakeAi.LastMessages![^1].Text.ShouldContain("Lời giảng của gia sư");

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (
                await db.StudyItems.CountAsync(
                    i =>
                        i.OwnerId == student
                        && i.BookingId == session.BookingId
                        && i.Kind == TutorPlatform.Domain.Ai.StudyItemKind.Summary,
                    Ct
                )
            ).ShouldBe(1);
            (
                await db.Notifications.CountAsync(
                    n =>
                        n.UserId == student
                        && n.Type
                            == TutorPlatform
                                .Domain
                                .Notifications
                                .NotificationType
                                .LectureSummaryReady,
                    Ct
                )
            ).ShouldBe(1);
        }

        // Đã có tóm tắt sau giờ học ⇒ không tạo lại.
        (await RunAsync()).ShouldBe(0);

        // Quá 30 ngày ⇒ lời giảng bị xoá (tóm tắt vẫn giữ).
        Factory.Time.Advance(TimeSpan.FromDays(31));
        await using (var scope = Factory.CreateScope())
        {
            (
                await scope
                    .ServiceProvider.GetRequiredService<Mediator.ISender>()
                    .Send(new TutorPlatform.Application.Classroom.PurgeOldLecturesCommand(), Ct)
            ).ShouldBe(1);
        }

        (await SegmentCountAsync(session.Id)).ShouldBe(0);
    }

    [Fact]
    public async Task AutoSummary_FailingEarlierSessions_DoNotBlockLaterOnes_AndBackOff()
    {
        // Đợt 9 (code-review): trước đây lấy 2 buổi cũ nhất rồi mới sinh; 2 buổi đó lỗi mãi ⇒ buổi sau không bao giờ tới lượt.
        var start = _s.Start();
        var sessions = new List<BookingSession>();
        foreach (var hours in new[] { -6, -3, 0 })
        {
            var student = await _s.StudentAsync("Học viên " + hours);
            var booking = await _s.BookPaidAsync(student, start.AddHours(hours));
            await _s.ConfirmAsync(booking);
            sessions.Add((await _s.BookingAsync(booking)).Sessions.Single());
        }

        foreach (var session in sessions)
        {
            var at = session.StartsAt.AddMinutes(5);
            if (at > Factory.Time.GetUtcNow())
            {
                Factory.Time.Advance(at - Factory.Time.GetUtcNow());
            }

            await using var scope = Factory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.LectureSegments.Add(
                TutorPlatform.Domain.Classroom.LectureSegment.Create(
                    session.Id,
                    _s.Tutor.UserId,
                    at,
                    at.AddSeconds(15),
                    "Hôm nay ta học quy tắc luỹ thừa của đạo hàm.",
                    at
                )
            );
            await db.SaveChangesAsync(Ct);
        }

        async Task<int> RunAsync()
        {
            await using var scope = Factory.CreateScope();
            return await scope
                .ServiceProvider.GetRequiredService<Mediator.ISender>()
                .Send(new TutorPlatform.Application.Ai.Study.AutoSummarizeLecturesCommand(), Ct);
        }

        Factory.Time.Advance(sessions[^1].EndsAt.AddMinutes(31) - Factory.Time.GetUtcNow());
        // Hai buổi sớm nhất: model trả sai cả 3 lần thử (MaxRetries = 2) ⇒ lỗi; buổi thứ ba vẫn được tóm tắt trong lượt này.
        var attempts = TutorPlatform.Application.Ai.Structured.StructuredGenerator.MaxRetries + 1;
        Factory.FakeAi.EnqueueReplies([.. Enumerable.Repeat("không phải JSON", attempts * 2)]);
        (await RunAsync()).ShouldBe(1);

        // Lượt kế ngay sau: hai buổi lỗi đang "lùi lại" ⇒ không gọi model.
        var calls = Factory.FakeAi.CallCount;
        (await RunAsync()).ShouldBe(0);
        Factory.FakeAi.CallCount.ShouldBe(calls);

        // Hết thời gian lùi ⇒ thử lại, lần này thành công cả hai.
        Factory.Time.Advance(TutorPlatform.Application.Ai.Study.AutoSummaryBackoff.CoolDown);
        (await RunAsync()).ShouldBe(2);
    }
}
