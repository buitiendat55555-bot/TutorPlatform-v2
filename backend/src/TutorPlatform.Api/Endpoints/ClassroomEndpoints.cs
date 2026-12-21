using Mediator;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using TutorPlatform.Api.Hubs;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Infrastructure.Email;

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
        MapGuests(app, group);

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
    /// <summary>
    /// Khách vào lớp học thử bằng mã QR (Đợt 16, ADR 0028): gia sư tạo/xem/thu hồi lời mời; khách đổi mã + tên lấy token
    /// cho hub <c>/hubs/classroom-guest</c>. Không cần tài khoản; chỉ xem, thả cảm xúc, trả lời kiểm tra nhanh.
    /// </summary>
    private static void MapGuests(IEndpointRouteBuilder app, RouteGroupBuilder group)
    {
        group
            .MapPost(
                "/sessions/{sessionId:guid}/guest-invite",
                async (
                    Guid sessionId,
                    CreateGuestInviteRequest? body,
                    ISender sender,
                    IOptions<AppOptions> appOptions,
                    IGuestInviteStore store,
                    TimeProvider time,
                    IHubContext<GuestClassroomHub, IGuestClassroomHubClient> guests,
                    CancellationToken ct
                ) =>
                {
                    // Đợt 18: tạo lại lời mời ⇒ khách của mã cũ nhận GuestSessionEnded (nhóm cũ không còn được gửi tới).
                    var oldGroup = store.GuestGroup(sessionId, time.GetUtcNow());
                    var created = await sender.Send(
                        new CreateGuestInviteCommand(sessionId, body?.Minutes, body?.MaxGuests),
                        ct
                    );
                    if (created.IsSuccess && oldGroup is not null)
                    {
                        await guests
                            .Clients.Group(oldGroup)
                            .GuestSessionEnded(new GuestSessionEndedDto(sessionId));
                    }

                    return created.ToHttpResult(dto =>
                        Results.Ok(WithJoinUrl(dto, appOptions.Value))
                    );
                }
            )
            .WithName("CreateGuestInvite")
            .WithSummary(
                "Gia sư mời khách xem lớp: mã 6 số + đường dẫn /khach/{code} (QR). Hạn mặc định 30 phút (tối đa 120, không quá"
                    + " giờ đóng phòng), tối đa 10 khách (≤ 30). Tạo lại ⇒ mã mới, khách cũ bị mời ra. Học viên → 403"
                    + " classroom.guest_tutor_only; không phải người của buổi → 404; ngoài giờ → 400 classroom.outside_window."
            )
            .Produces<GuestInviteDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet(
                "/sessions/{sessionId:guid}/guest-invite",
                async (
                    Guid sessionId,
                    ISender sender,
                    IOptions<AppOptions> appOptions,
                    CancellationToken ct
                ) =>
                    (await sender.Send(new GetGuestInviteQuery(sessionId), ct)).ToHttpResult(dto =>
                        Results.Ok(dto is null ? null : WithJoinUrl(dto, appOptions.Value))
                    )
            )
            .WithName("GetGuestInvite")
            .WithSummary(
                "Lời mời khách còn hạn của buổi (mã, hạn, tên khách đã vào); chưa mời ⇒ null. Chỉ gia sư."
            )
            .Produces<GuestInviteDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapDelete(
                "/sessions/{sessionId:guid}/guest-invite",
                async (
                    Guid sessionId,
                    ISender sender,
                    IGuestInviteStore store,
                    TimeProvider time,
                    IHubContext<GuestClassroomHub, IGuestClassroomHubClient> guests,
                    CancellationToken ct
                ) =>
                {
                    // Nhóm của lời mời phải lấy TRƯỚC khi thu hồi (sau đó không còn lời mời nào).
                    var group = store.GuestGroup(sessionId, time.GetUtcNow());
                    var revoked = await sender.Send(new RevokeGuestInviteCommand(sessionId), ct);
                    if (revoked.IsSuccess && revoked.Value && group is not null)
                    {
                        await guests
                            .Clients.Group(group)
                            .GuestSessionEnded(new GuestSessionEndedDto(sessionId));
                    }

                    return revoked.ToHttpResult();
                }
            )
            .WithName("RevokeGuestInvite")
            .WithSummary(
                "Thu hồi lời mời: mã hết dùng được, token khách hết hiệu lực ngay, khách nhận GuestSessionEnded."
            )
            .Produces<bool>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        app.MapPost(
                GroupPath + "/guest/join",
                async (JoinGuestRequest? body, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new JoinAsGuestCommand(body?.Code, body?.Name), ct)
                    ).ToHttpResult()
            )
            .WithTags("Classroom")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithName("JoinClassroomAsGuest")
            .WithSummary(
                "Khách (không cần tài khoản) đổi mã 6 số + tên hiển thị lấy token cho hub /hubs/classroom-guest?guest=."
                    + " Mã sai/hết hạn/thu hồi → 404 classroom.guest_invite_not_found; đủ khách → 409; tên/mã sai dạng → 400;"
                    + " giới hạn tần suất theo IP → 429."
            )
            .Produces<GuestJoinedDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        app.MapPost(
                GroupPath + "/guest/present",
                async (PresentGuestRequest? body, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new PresentGuestInviteCommand(body?.Code, body?.Key), ct)
                    ).ToHttpResult()
            )
            .WithTags("Classroom")
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.AuthPolicy)
            .WithName("PresentClassroomGuestInvite")
            .WithSummary(
                "Trang trình chiếu (/trinh-chieu/{mã}#k={khoá}) đổi mã 6 số + khoá máy chiếu (chỉ có trong lời mời của gia sư)"
                    + " lấy vé máy chiếu cho hub khách: chỉ xem (QR, bảng xếp hạng, hỏi đáp), không tính vào số khách, không"
                    + " gửi được gì. Thiếu khoá → 400; mã sai/hết hạn hoặc khoá sai → 404; giới hạn theo IP → 429."
            )
            .Produces<GuestPresenterDto>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }

    private static GuestInviteDto WithJoinUrl(GuestInviteDto dto, AppOptions app) =>
        dto with
        {
            JoinUrl = app.WebBaseUrl.TrimEnd('/') + dto.JoinPath,
            PresentUrl = dto.PresentPath is null
                ? null
                : app.WebBaseUrl.TrimEnd('/') + dto.PresentPath,
        };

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

public sealed record CreateGuestInviteRequest(int? Minutes, int? MaxGuests);

public sealed record JoinGuestRequest(string? Code, string? Name);

public sealed record PresentGuestRequest(string? Code, string? Key = null);
