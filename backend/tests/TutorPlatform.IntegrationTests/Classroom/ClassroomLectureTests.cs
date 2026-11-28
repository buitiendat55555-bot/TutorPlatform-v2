using System.Net;
using System.Net.Http.Headers;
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
        added.GetProperty("text").GetString().ShouldBe("Đạo hàm của x bình phương bằng hai x.");
        added.GetProperty("sessionId").GetGuid().ShouldBe(id);
        Factory.FakeAi.LastSpeechBytes.ShouldBe(5 * 16_000 * 2);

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
}
