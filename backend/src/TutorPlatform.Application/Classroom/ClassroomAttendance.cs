using FluentValidation;
using Mediator;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Classroom;

// Nhắc học viên treo máy (ADR 0030). Máy học viên TỰ nhận diện (khuôn mặt trong khung hình, thao tác trên màn hình) và chỉ gửi
// kết quả; server không nhận ảnh. Ngưỡng do gia sư đặt cho cả phòng, trạng thái chỉ trong bộ nhớ (WhiteboardStore) và chỉ
// gửi tới gia sư — học viên lớp nhóm không thấy của nhau. Hợp đồng: docs/realtime-contract.md mục "Nhắc treo máy".

/// <summary>
/// Ngưỡng (phút) của phòng; <c>null</c> = không theo dõi mục đó. <see cref="AppExit"/> = báo khi học viên rời app.
/// </summary>
public sealed record AttendanceWatchState(int? CameraMinutes, int? IdleMinutes, bool AppExit);

/// <summary>Tham số <c>SetAttendanceWatch</c>. Không chọn mục nào ⇒ tắt.</summary>
public sealed record AttendanceWatchRequest(
    int? CameraMinutes,
    int? IdleMinutes,
    bool AppExit = false
);

/// <summary>Sự kiện <c>AttendanceWatchChanged</c> (mọi kết nối): ngưỡng hiện hành. <see cref="Revision"/> để bỏ gói đến trễ.</summary>
public sealed record AttendanceWatchDto(
    Guid SessionId,
    bool Enabled,
    int? CameraMinutes,
    int? IdleMinutes,
    bool AppExit,
    long Revision
)
{
    public static AttendanceWatchDto From(
        Guid sessionId,
        AttendanceWatchState? state,
        long revision
    ) =>
        new(
            sessionId,
            state is not null,
            state?.CameraMinutes,
            state?.IdleMinutes,
            state?.AppExit ?? false,
            revision
        );
}

/// <summary>Tình trạng camera do máy học viên báo.</summary>
public static class AttendanceCameraStates
{
    /// <summary>Bình thường (hoặc chưa tới ngưỡng / gia sư không theo dõi camera).</summary>
    public const string Ok = "ok";

    /// <summary>Camera bật nhưng không thấy khuôn mặt quá ngưỡng.</summary>
    public const string Away = "away";

    /// <summary>Camera tắt (hoặc không có) quá ngưỡng.</summary>
    public const string Off = "off";

    /// <summary>Máy không nhận diện được khuôn mặt — gia sư biết là KHÔNG theo dõi được, thay vì tưởng là bình thường.</summary>
    public const string Unavailable = "unavailable";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>([Ok, Away, Off, Unavailable], StringComparer.Ordinal);
}

/// <summary>
/// Tham số <c>ReportAttendance</c> (học viên): gửi khi đổi trạng thái và nhắc lại mỗi phút. <c>*Seconds</c> = đã kéo dài bao
/// lâu tính tới lúc gửi; <see cref="LeftApp"/> gửi NGAY khi app ra nền (sau đó hệ điều hành có thể dừng app) (dùng khoảng thời gian thay cho mốc giờ để không phụ thuộc đồng hồ máy).
/// </summary>
public sealed record AttendanceReport(
    string? Camera,
    int CameraSeconds,
    bool Idle,
    int IdleSeconds,
    bool LeftApp = false,
    int LeftSeconds = 0
);

/// <summary>Báo cáo gần nhất của một học viên, giữ trong phòng.</summary>
public sealed record StudentAttendanceState(AttendanceReport Report, DateTimeOffset At);

/// <summary>
/// Sự kiện <c>StudentAttendanceChanged</c> (chỉ gia sư). <see cref="AgeSeconds"/> = báo cáo đã cũ bao lâu lúc server gửi; client
/// coi là mất tín hiệu khi quá lâu không có báo cáo mới.
/// </summary>
public sealed record StudentAttendanceDto(
    Guid SessionId,
    Guid UserId,
    string Camera,
    int CameraSeconds,
    bool Idle,
    int IdleSeconds,
    bool LeftApp,
    int LeftSeconds,
    int AgeSeconds
)
{
    public static StudentAttendanceDto From(
        Guid sessionId,
        Guid userId,
        StudentAttendanceState state,
        DateTimeOffset now
    )
    {
        var age = Math.Max(0, (int)(now - state.At).TotalSeconds);
        var r = state.Report;
        return new(
            sessionId,
            userId,
            r.Camera ?? AttendanceCameraStates.Ok,
            r.CameraSeconds,
            r.Idle,
            r.IdleSeconds,
            r.LeftApp,
            r.LeftSeconds,
            age
        );
    }
}

/// <summary>Kết quả <c>GetAttendance</c>; <see cref="Students"/> rỗng với học viên.</summary>
public sealed record AttendanceStateDto(
    AttendanceWatchDto Watch,
    IReadOnlyList<StudentAttendanceDto> Students
);

/// <summary>Báo cáo cần chuyển: chỉ tới các kết nối của gia sư (rỗng nếu gia sư chưa vào hoặc đã tắt theo dõi).</summary>
public sealed record AttendanceDelivery(
    StudentAttendanceDto? Student,
    IReadOnlyList<string> TutorConnectionIds
);

/// <summary><c>SetAttendanceWatch</c>: chỉ gia sư. Đổi ngưỡng ⇒ xoá báo cáo cũ, máy học viên đếm lại từ đầu.</summary>
public sealed record SetAttendanceWatchCommand(
    Guid SessionId,
    string ConnectionId,
    AttendanceWatchRequest Request
) : ICommand<Result<AttendanceWatchDto>>;

public sealed class SetAttendanceWatchCommandValidator
    : AbstractValidator<SetAttendanceWatchCommand>
{
    public const int MinMinutes = 1;
    public const int MaxMinutes = 60;

    public SetAttendanceWatchCommandValidator()
    {
        RuleFor(x => x.Request.CameraMinutes)
            .InclusiveBetween(MinMinutes, MaxMinutes)
            .WithMessage(Messages.ClassroomAttendanceMinutesRange);
        RuleFor(x => x.Request.IdleMinutes)
            .InclusiveBetween(MinMinutes, MaxMinutes)
            .WithMessage(Messages.ClassroomAttendanceMinutesRange);
    }
}

public sealed class SetAttendanceWatchCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store
) : ICommandHandler<SetAttendanceWatchCommand, Result<AttendanceWatchDto>>
{
    public async ValueTask<Result<AttendanceWatchDto>> Handle(
        SetAttendanceWatchCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Control,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        if (store.TutorOf(command.SessionId) != member.Value.UserId)
        {
            return ClassroomErrors.AttendanceTutorOnly;
        }

        var r = command.Request;
        var state =
            r.CameraMinutes is null && r.IdleMinutes is null && !r.AppExit
                ? null
                : new AttendanceWatchState(r.CameraMinutes, r.IdleMinutes, r.AppExit);
        return
            store.SetAttendanceWatch(command.ConnectionId, command.SessionId, state) is { } revision
            ? AttendanceWatchDto.From(command.SessionId, state, revision)
            : ClassroomErrors.NotJoined;
    }
}

/// <summary><c>ReportAttendance</c>: chỉ học viên, chỉ báo về chính mình.</summary>
public sealed record ReportAttendanceCommand(
    Guid SessionId,
    string ConnectionId,
    AttendanceReport Report
) : ICommand<Result<AttendanceDelivery>>;

public sealed class ReportAttendanceCommandValidator : AbstractValidator<ReportAttendanceCommand>
{
    /// <summary>Không buổi học nào dài hơn một ngày.</summary>
    public const int MaxSeconds = 24 * 60 * 60;

    public ReportAttendanceCommandValidator()
    {
        RuleFor(x => x.Report.Camera)
            .Must(c => c is not null && AttendanceCameraStates.All.Contains(c))
            .WithMessage(Messages.ClassroomAttendanceReportInvalid);
        RuleFor(x => x.Report.CameraSeconds)
            .InclusiveBetween(0, MaxSeconds)
            .WithMessage(Messages.ClassroomAttendanceReportInvalid);
        RuleFor(x => x.Report.LeftSeconds)
            .InclusiveBetween(0, MaxSeconds)
            .WithMessage(Messages.ClassroomAttendanceReportInvalid);
        RuleFor(x => x.Report.IdleSeconds)
            .InclusiveBetween(0, MaxSeconds)
            .WithMessage(Messages.ClassroomAttendanceReportInvalid);
    }
}

public sealed class ReportAttendanceCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store,
    TimeProvider time
) : ICommandHandler<ReportAttendanceCommand, Result<AttendanceDelivery>>
{
    public async ValueTask<Result<AttendanceDelivery>> Handle(
        ReportAttendanceCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Attendance,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var userId = member.Value.UserId;
        if (store.TutorOf(command.SessionId) is not { } tutorId || tutorId == userId)
        {
            return ClassroomErrors.AttendanceStudentsOnly;
        }

        var now = time.GetUtcNow();
        var state = new StudentAttendanceState(command.Report, now);
        // Bỏ qua êm: gia sư vừa tắt theo dõi, hoặc máy này đã bị thiết bị khác của chính học viên thay (máy cũ để không sẽ
        // báo nhầm là treo máy).
        return store.ReportAttendance(command.ConnectionId, command.SessionId, state)
            ? new AttendanceDelivery(
                StudentAttendanceDto.From(command.SessionId, userId, state, now),
                store.ConnectionsOf(command.SessionId, tutorId)
            )
            : new AttendanceDelivery(null, []);
    }
}

/// <summary><c>GetAttendance</c>: ngưỡng hiện hành (vào muộn/nối lại); gia sư nhận thêm báo cáo gần nhất của từng học viên.</summary>
public sealed record GetAttendanceQuery(Guid SessionId, string ConnectionId)
    : IQuery<Result<AttendanceStateDto>>;

public sealed class GetAttendanceQueryHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store,
    TimeProvider time
) : IQueryHandler<GetAttendanceQuery, Result<AttendanceStateDto>>
{
    public async ValueTask<Result<AttendanceStateDto>> Handle(
        GetAttendanceQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var member = await guard.RequireAsync(
            query.SessionId,
            query.ConnectionId,
            ClassroomEventKind.Attendance,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var now = time.GetUtcNow();
        var (watch, revision, reports) = store.AttendanceOf(query.SessionId);
        var isTutor = store.TutorOf(query.SessionId) == member.Value.UserId;
        return new AttendanceStateDto(
            AttendanceWatchDto.From(query.SessionId, watch, revision),
            isTutor
                ?
                [
                    .. reports.Select(r =>
                        StudentAttendanceDto.From(query.SessionId, r.Key, r.Value, now)
                    ),
                ]
                : []
        );
    }
}
