using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Phòng học (GD4 — R8, R9): thông tin vào phòng cho học viên/gia sư của booking (khác ⇒ 404, kiểm ở handler). Realtime:
/// <c>/hubs/classroom</c> (bảng trắng + signaling WebRTC), xem <c>docs/realtime-contract.md</c>.
/// </summary>
public sealed class ClassroomEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/classroom";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("Classroom").RequireAuthorization();

        group
            .MapGet(
                "/sessions/{sessionId:guid}",
                async (Guid sessionId, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetClassroomSessionQuery(sessionId), ct)).ToHttpResult()
            )
            .WithName("GetClassroomSession")
            .WithSummary(
                "Thông tin vào phòng học của một buổi: môn, giờ, đối phương, iceServers cho WebRTC, fallbackMeetingUrl"
                    + " (link phòng dự phòng ổn định, null nếu không cấu hình), cửa sổ vào lớp canJoinFrom/Until (UTC) và"
                    + " canJoinNow. Không phải học viên/gia sư của booking → 404 classroom.session_not_found; booking"
                    + " chưa xác nhận hoặc buổi không còn diễn ra → 400 classroom.session_unavailable."
            )
            .Produces<ClassroomSessionDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);

        MapLecture(group);

        group
            .MapPost(
                "/sessions/{sessionId:guid}/live-quiz",
                async (Guid sessionId, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new StartLiveQuizCommand(sessionId), ct)).ToHttpResult()
            )
            .WithName("StartLiveQuiz")
            .WithSummary(
                "Gia sư bắt đầu kiểm tra nhanh 3 câu trong lớp: AI cục bộ soạn từ ~10 phút lời giảng gần nhất (chưa có thì tài"
                    + " liệu + bảng trắng của buổi), lưu thành học liệu của gia sư, phát LiveQuizStarted cho cả phòng. Trả quiz"
                    + " kèm đáp án (chỉ gia sư). Học viên → 403 classroom.live_quiz_tutor_only; đang có kiểm tra khác → 409"
                    + " classroom.live_quiz_active; không có nguồn → 400 classroom.live_quiz_no_source; AI bận/tắt → 503."
            )
            .Produces<LiveQuizDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    /// <summary>Lời giảng (Đợt 2): gia sư tải khúc WAV, cả hai người xem các đoạn đã chép.</summary>
    private static void MapLecture(RouteGroupBuilder group)
    {
        group
            .MapPost(
                "/sessions/{sessionId:guid}/lecture/chunks",
                async (Guid sessionId, IFormFile? file, ISender sender, CancellationToken ct) =>
                {
                    var audio = ReadOnlyMemory<byte>.Empty;
                    if (file is { Length: > 0 })
                    {
                        // Âm thanh chỉ nằm trong bộ nhớ (thân yêu cầu đã giới hạn), không ghi tệp tạm.
                        var buffer = new byte[file.Length];
                        await using var content = file.OpenReadStream();
                        await content.ReadExactlyAsync(buffer, ct);
                        audio = buffer;
                    }

                    return (
                        await sender.Send(new UploadLectureChunkCommand(sessionId, audio), ct)
                    ).ToHttpResult();
                }
            )
            // Xác thực bằng Bearer header, không cookie ⇒ không có CSRF.
            .DisableAntiforgery()
            .WithMaxRequestBodySize(LectureLimits.MaxChunkBytes + 16 * 1024)
            .WithName("UploadLectureChunk")
            .WithSummary(
                "Gia sư tải một khúc lời giảng (multipart: file WAV PCM 16-bit, 16 kHz, mono, ≤ 30 giây) khi đã bật ghi"
                    + " trong phòng. Khúc vào hàng đợi chép bằng Whisper cục bộ, âm thanh không được lưu. Trả { startedAt,"
                    + " endedAt } theo giờ server. Học viên → 403 classroom.lecture_tutor_only; chưa bật ghi → 400"
                    + " classroom.lecture_not_recording; quá nhanh → 429 classroom.rate_limited; hàng đợi đầy → 503 ai.busy."
            )
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<LectureChunkAcceptedDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group
            .MapGet(
                "/sessions/{sessionId:guid}/lecture",
                async (
                    Guid sessionId,
                    DateTimeOffset? since,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new GetLectureSegmentsQuery(sessionId, since), ct)
                    ).ToHttpResult()
            )
            .WithName("GetLectureSegments")
            .WithSummary(
                "Các đoạn lời giảng đã chép của buổi (theo thứ tự nói, tối đa 800); since để lấy phần mới. Chỉ học viên/gia sư"
                    + " của booking, khác → 404 classroom.session_not_found."
            )
            .Produces<IReadOnlyList<LectureSegmentDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
