using FluentValidation;
using Mediator;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Classroom;

// Tương tác trong phòng học (Đợt 1): đồng hồ giải lao đồng bộ cả lớp và thả cảm xúc nhanh. Trạng thái chỉ trong bộ nhớ
// (WhiteboardStore), không đổi schema CSDL. Hợp đồng: docs/realtime-contract.md mục "Phòng học — tương tác".

/// <summary>
/// Đồng hồ giải lao đang chạy: chu kỳ <see cref="StudyMinutes"/> học rồi <see cref="BreakMinutes"/> nghỉ, lặp lại, tính từ
/// <see cref="StartedAt"/> (giờ server, UTC). Client tự tính pha hiện tại từ <c>serverNow</c> nên không cần server phát
/// sự kiện mỗi lần đổi pha.
/// </summary>
public sealed record BreakTimerState(
    int StudyMinutes,
    int BreakMinutes,
    DateTimeOffset StartedAt,
    Guid SetByUserId
);

/// <summary>Gia sư đặt đồng hồ (<c>SetBreakTimer</c>): phút học/nghỉ mỗi chu kỳ.</summary>
public sealed record BreakTimerRequest(int StudyMinutes, int BreakMinutes);

/// <summary>
/// Sự kiện <c>BreakTimerChanged</c> và trường <c>breakTimer</c> của <c>JoinSession</c>. <see cref="Running"/> = <c>false</c> ⇒
/// đã dừng (các trường khác là giá trị cuối hoặc mặc định). <see cref="ServerNow"/> để client bù lệch đồng hồ máy.
/// </summary>
public sealed record BreakTimerDto(
    Guid SessionId,
    bool Running,
    int StudyMinutes,
    int BreakMinutes,
    DateTimeOffset? StartedAt,
    Guid? SetByUserId,
    DateTimeOffset ServerNow,
    long Revision = 0
)
{
    public const int DefaultStudyMinutes = 25;
    public const int DefaultBreakMinutes = 5;

    public static BreakTimerDto From(
        Guid sessionId,
        BreakTimerState? state,
        DateTimeOffset now,
        long revision
    ) =>
        state is null
            ? new(
                sessionId,
                false,
                DefaultStudyMinutes,
                DefaultBreakMinutes,
                null,
                null,
                now,
                revision
            )
            : new(
                sessionId,
                true,
                state.StudyMinutes,
                state.BreakMinutes,
                state.StartedAt,
                state.SetByUserId,
                now,
                revision
            );
}

/// <summary>Loại cảm xúc nhanh. Học viên gửi mọi loại trừ hạ tay hộ; gia sư chỉ được <see cref="LowerHand"/>.</summary>
public static class ClassroomReactionKinds
{
    public const string Understood = "understood";
    public const string SlowDown = "slow_down";
    public const string RaiseHand = "raise_hand";
    public const string LowerHand = "lower_hand";

    public static IReadOnlySet<string> All { get; } =
        new HashSet<string>([Understood, SlowDown, RaiseHand, LowerHand], StringComparer.Ordinal);
}

/// <summary>Sự kiện <c>ReactionReceived</c> (tới các kết nối khác trong phòng, kể cả thiết bị khác của người gửi).</summary>
/// <c>TargetUserId</c>: học viên bị hạ tay (gia sư lớp nhóm hạ tay một người; buổi 1-1 và học viên tự hạ ⇒ <c>null</c>).
public sealed record ReactionDto(
    Guid SessionId,
    Guid FromUserId,
    string Kind,
    DateTimeOffset At,
    Guid? TargetUserId = null
);

/// <summary>
/// <c>SetBreakTimer</c> / <c>StopBreakTimer</c> (<paramref name="Request"/> <c>null</c>): chỉ gia sư của booking, đã vào phòng
/// bằng chính kết nối này. Đặt lại ⇒ chu kỳ bắt đầu lại từ "học" ngay bây giờ.
/// </summary>
public sealed record SetBreakTimerCommand(
    Guid SessionId,
    string ConnectionId,
    BreakTimerRequest? Request
) : ICommand<Result<BreakTimerDto>>;

public sealed class SetBreakTimerCommandValidator : AbstractValidator<SetBreakTimerCommand>
{
    public const int MaxStudyMinutes = 120;
    public const int MaxBreakMinutes = 60;

    public SetBreakTimerCommandValidator()
    {
        When(
            x => x.Request is not null,
            () =>
            {
                RuleFor(x => x.Request!.StudyMinutes)
                    .InclusiveBetween(1, MaxStudyMinutes)
                    .WithMessage(Messages.ClassroomBreakTimerStudyRange);
                RuleFor(x => x.Request!.BreakMinutes)
                    .InclusiveBetween(1, MaxBreakMinutes)
                    .WithMessage(Messages.ClassroomBreakTimerBreakRange);
            }
        );
    }
}

public sealed class SetBreakTimerCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store,
    TimeProvider time
) : ICommandHandler<SetBreakTimerCommand, Result<BreakTimerDto>>
{
    public async ValueTask<Result<BreakTimerDto>> Handle(
        SetBreakTimerCommand command,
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

        var userId = member.Value.UserId;
        if (store.TutorOf(command.SessionId) != userId)
        {
            return ClassroomErrors.TutorOnly;
        }

        var now = time.GetUtcNow();
        var state = command.Request is { } r
            ? new BreakTimerState(r.StudyMinutes, r.BreakMinutes, now, userId)
            : null;
        return store.SetBreakTimer(command.ConnectionId, command.SessionId, state) is { } revision
            ? BreakTimerDto.From(command.SessionId, state, now, revision)
            : ClassroomErrors.NotJoined;
    }
}

/// <summary><c>SendReaction</c>: thả cảm xúc nhanh (≤ 3 lần/giây mỗi người mỗi phòng).</summary>
public sealed record SendReactionCommand(
    Guid SessionId,
    string ConnectionId,
    string? Kind,
    Guid? TargetUserId = null
) : ICommand<Result<ReactionDto>>;

public sealed class SendReactionCommandValidator : AbstractValidator<SendReactionCommand>
{
    public SendReactionCommandValidator()
    {
        RuleFor(x => x.Kind)
            .Must(k => k is not null && ClassroomReactionKinds.All.Contains(k))
            .WithMessage(Messages.ClassroomReactionKindInvalid);
    }
}

public sealed class SendReactionCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store,
    TimeProvider time
) : ICommandHandler<SendReactionCommand, Result<ReactionDto>>
{
    public async ValueTask<Result<ReactionDto>> Handle(
        SendReactionCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Reaction,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var userId = member.Value.UserId;
        var isTutor = store.TutorOf(command.SessionId) == userId;
        // Gia sư chỉ hạ tay học viên; học viên được hạ tay chính mình.
        if (isTutor && command.Kind != ClassroomReactionKinds.LowerHand)
        {
            return ClassroomErrors.ReactionNotAllowed;
        }

        // Chỉ định người bị hạ tay: chỉ gia sư, chỉ với lower_hand, và không phải chính mình.
        if (
            command.TargetUserId is { } target
            && (!isTutor || target == userId || command.Kind != ClassroomReactionKinds.LowerHand)
        )
        {
            return ClassroomErrors.ReactionNotAllowed;
        }

        return new ReactionDto(
            command.SessionId,
            userId,
            command.Kind!,
            time.GetUtcNow(),
            command.TargetUserId
        );
    }
}
