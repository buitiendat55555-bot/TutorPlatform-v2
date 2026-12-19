using System.Text.Json;

namespace TutorPlatform.Application.Classroom;

/// <summary>Người còn lại của buổi học (id tài khoản — trùng <c>userId</c> trong sự kiện hub).</summary>
public sealed record ClassroomCounterpartDto(Guid Id, string FullName);

/// <summary>
/// Thông tin vào phòng học (<c>GET /api/classroom/sessions/{sessionId}</c>): buổi, đối phương, ICE servers cho WebRTC,
/// link dự phòng (ổn định giữa các lần gọi; <c>null</c> nếu không cấu hình) và cửa sổ vào lớp (UTC). Lớp nhóm (Đợt 3):
/// <c>isGroup</c> = true, <c>bookingId</c> rỗng, <c>members</c> = gia sư + học viên đang giữ chỗ (lưới video WebRTC mesh ≤ 5
/// người), <c>counterpart</c> = gia sư (với học viên) hoặc học viên đầu tiên (với gia sư).
/// </summary>
public sealed record ClassroomSessionDto(
    Guid SessionId,
    Guid BookingId,
    string SubjectName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string MyRole,
    ClassroomCounterpartDto Counterpart,
    IReadOnlyList<IceServerDto> IceServers,
    string? FallbackMeetingUrl,
    DateTimeOffset CanJoinFrom,
    DateTimeOffset CanJoinUntil,
    bool CanJoinNow,
    bool IsGroup = false,
    string? GroupTitle = null,
    int Capacity = 1,
    IReadOnlyList<ClassroomParticipantDto>? Members = null
);

/// <summary>
/// Một nét vẽ (R10). Toạ độ chuẩn hoá 0..1 theo khung bảng, mỗi điểm là cặp <c>[x, y]</c>. <see cref="Tool"/>:
/// <c>pen|highlighter|eraser|line|rect|ellipse|text</c>; <see cref="Text"/> chỉ cho <c>text</c>. <see cref="Id"/> do client
/// sinh (≤ 64 ký tự <c>[A-Za-z0-9_.:-]</c>), dùng để undo và chống trùng.
/// </summary>
public sealed record StrokeDto(
    string Id,
    string Tool,
    string Color,
    double Width,
    IReadOnlyList<IReadOnlyList<double>> Points,
    string? Text = null
);

/// <summary>Người đang trong phòng (mỗi người một dòng dù mở nhiều kết nối).</summary>
public sealed record ClassroomParticipantDto(Guid UserId, string FullName);

/// <summary>
/// Kết quả <c>JoinSession</c>: trạng thái bảng trắng hiện tại + những ai đang trong phòng (gồm cả mình) + đồng hồ giải lao
/// (luôn có, <c>running = false</c> nếu chưa đặt).
/// </summary>
public sealed record ClassroomJoinedDto(
    Guid SessionId,
    IReadOnlyList<StrokeDto> Strokes,
    IReadOnlyList<ClassroomParticipantDto> Participants,
    BreakTimerDto? BreakTimer = null,
    bool LectureRecording = false
);

/// <summary>Sự kiện <c>PeerJoined</c>.</summary>
public sealed record PeerJoinedDto(Guid SessionId, Guid UserId, string FullName);

/// <summary>Sự kiện <c>PeerLeft</c>.</summary>
public sealed record PeerLeftDto(Guid SessionId, Guid UserId);

/// <summary>Sự kiện <c>StrokeDrawn</c>.</summary>
public sealed record StrokeDrawnDto(Guid SessionId, Guid UserId, StrokeDto Stroke);

/// <summary>Sự kiện <c>StrokeUndone</c>.</summary>
public sealed record StrokeUndoneDto(Guid SessionId, Guid UserId, string StrokeId);

/// <summary>Sự kiện <c>BoardCleared</c>.</summary>
public sealed record BoardClearedDto(Guid SessionId, Guid UserId);

/// <summary>Ảnh chụp bảng trắng vừa lưu (kết quả <c>SaveSnapshot</c>).</summary>
public sealed record WhiteboardSnapshotDto(Guid Id, int StrokeCount, DateTimeOffset CreatedAt);

/// <summary>
/// Tín hiệu WebRTC client gửi lên: <c>type</c> ∈ <c>offer|answer|ice|hangup|media</c>, <c>payload</c> JSON tuỳ ý ≤ 16 KB;
/// <c>toUserId</c> (lớp nhóm, WebRTC mesh) = gửi riêng cho một người, bỏ trống = mọi người khác (buổi 1-1).
/// </summary>
public sealed record SignalRequest(string? Type, JsonElement Payload, Guid? ToUserId = null);

/// <summary>Sự kiện <c>SignalReceived</c> (chỉ tới kết nối của đối phương trong phòng).</summary>
public sealed record SignalReceivedDto(
    Guid SessionId,
    Guid FromUserId,
    string Type,
    JsonElement? Payload
);
