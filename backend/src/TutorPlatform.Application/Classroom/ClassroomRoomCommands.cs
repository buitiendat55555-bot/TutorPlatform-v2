using System.Text.Json;
using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Classroom;

namespace TutorPlatform.Application.Classroom;

// Lệnh của ClassroomHub (R8–R10). ConnectionId do hub truyền từ Context.ConnectionId (server cấp) — phòng của kết nối
// đọc từ IWhiteboardStore, KHÔNG tin sessionId client gửi: sessionId chỉ phải khớp phòng kết nối đã join.

/// <summary>Kiểm người gọi đã join phòng <c>sessionId</c> bằng chính kết nối này, còn trong cửa sổ giờ, chưa vượt tần suất.</summary>
public sealed class ClassroomRoomGuard(
    IWhiteboardStore store,
    ClassroomRateLimiter limiter,
    ICurrentUser currentUser,
    TimeProvider time
)
{
    public Result<ClassroomMembership> Require(
        Guid sessionId,
        string connectionId,
        ClassroomEventKind kind
    )
    {
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var membership = string.IsNullOrEmpty(connectionId)
            ? null
            : store.GetMembership(connectionId);
        if (membership is null || membership.SessionId != sessionId || membership.UserId != userId)
        {
            return ClassroomErrors.NotJoined;
        }

        if (time.GetUtcNow() > membership.JoinUntil)
        {
            return ClassroomErrors.OutsideWindow;
        }

        return limiter.TryAcquire(connectionId, kind) ? membership : ClassroomErrors.RateLimited;
    }
}

/// <summary>Vào phòng: kết quả có <see cref="PeerJoined"/> khi đây là kết nối đầu tiên của người này trong phòng.</summary>
public sealed record JoinClassroomResult(PeerJoinedDto? PeerJoined);

/// <summary>
/// <c>JoinSession</c>: học viên/gia sư của booking <c>Confirmed</c>, buổi <c>Scheduled</c>, trong cửa sổ
/// [StartsAt − JoinBefore, EndsAt + JoinAfter]. Phòng chưa có trong bộ nhớ ⇒ nạp ảnh chụp mới nhất. Dọn các phòng đã quá
/// giờ (lưu ảnh chụp nếu còn thay đổi). Mỗi kết nối chỉ ở một phòng.
/// </summary>
public sealed record JoinClassroomCommand(Guid SessionId, string ConnectionId)
    : ICommand<Result<JoinClassroomResult>>;

public sealed class JoinClassroomCommandHandler(
    ClassroomAccess access,
    ClassroomSettings settings,
    IWhiteboardStore store,
    WhiteboardSnapshots snapshots,
    ICurrentUser currentUser,
    TimeProvider time
) : ICommandHandler<JoinClassroomCommand, Result<JoinClassroomResult>>
{
    public async ValueTask<Result<JoinClassroomResult>> Handle(
        JoinClassroomCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var session = await access.FindForMemberAsync(command.SessionId, userId, cancellationToken);
        if (session is null)
        {
            return ClassroomErrors.SessionNotFound;
        }

        if (!session.IsAvailable)
        {
            return ClassroomErrors.SessionUnavailable;
        }

        var now = time.GetUtcNow();
        if (!access.IsWithinWindow(session, now))
        {
            return ClassroomErrors.OutsideWindow;
        }

        foreach (var expired in store.TakeExpired(now))
        {
            if (expired.UnsavedStrokes is { } unsaved)
            {
                await snapshots.TrySaveAsync(
                    expired.SessionId,
                    expired.LastUserId,
                    WhiteboardSnapshotReason.RoomClosed,
                    unsaved,
                    cancellationToken
                );
            }
        }

        IReadOnlyList<StrokeDto>? initial = null;
        if (!store.HasRoom(session.SessionId))
        {
            initial = await snapshots.LoadLatestAsync(session.SessionId, cancellationToken);
        }

        var names = await access.NamesAsync(session, cancellationToken);
        var participant = new ClassroomParticipantDto(
            userId,
            names.GetValueOrDefault(userId, string.Empty)
        );
        var joined = store.Join(
            session.SessionId,
            settings.JoinUntil(session.EndsAt),
            command.ConnectionId,
            participant,
            initial
        );
        return joined.Status switch
        {
            JoinRoomStatus.InAnotherRoom => ClassroomErrors.AlreadyInAnotherSession,
            _ => new JoinClassroomResult(
                joined.FirstConnectionOfUser
                    ? new PeerJoinedDto(session.SessionId, userId, participant.FullName)
                    : null
            ),
        };
    }
}

/// <summary>Trạng thái bảng trắng + người trong phòng (hub gọi ngay sau khi thêm kết nối vào group).</summary>
public sealed record GetClassroomStateQuery(Guid SessionId, string ConnectionId)
    : IQuery<Result<ClassroomJoinedDto>>;

public sealed class GetClassroomStateQueryHandler(
    IWhiteboardStore store,
    ICurrentUser currentUser,
    TimeProvider time
) : IQueryHandler<GetClassroomStateQuery, Result<ClassroomJoinedDto>>
{
    public ValueTask<Result<ClassroomJoinedDto>> Handle(
        GetClassroomStateQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var membership = store.GetMembership(query.ConnectionId);
        Result<ClassroomJoinedDto> result =
            membership is null
            || membership.SessionId != query.SessionId
            || membership.UserId != currentUser.UserId
                ? ClassroomErrors.NotJoined
            : time.GetUtcNow() > membership.JoinUntil ? ClassroomErrors.OutsideWindow
            : store.GetState(query.SessionId) is { } state ? state
            : ClassroomErrors.NotJoined;
        return ValueTask.FromResult(result);
    }
}

/// <summary>Kết quả rời phòng: <see cref="SessionId"/> <c>null</c> nếu kết nối không ở phòng nào.</summary>
public sealed record LeaveClassroomResult(Guid? SessionId, PeerLeftDto? PeerLeft);

/// <summary>
/// <c>LeaveSession</c> / ngắt kết nối: rời phòng của kết nối (có <see cref="SessionId"/> thì phải khớp). Người cuối rời ⇒
/// lưu ảnh chụp <c>RoomClosed</c> nếu còn thay đổi chưa lưu rồi gỡ phòng khỏi bộ nhớ (lưu lỗi ⇒ giữ phòng, đã log).
/// </summary>
public sealed record LeaveClassroomCommand(string ConnectionId, Guid? SessionId = null)
    : ICommand<Result<LeaveClassroomResult>>;

public sealed class LeaveClassroomCommandHandler(
    IWhiteboardStore store,
    ClassroomRateLimiter limiter,
    WhiteboardSnapshots snapshots
) : ICommandHandler<LeaveClassroomCommand, Result<LeaveClassroomResult>>
{
    public async ValueTask<Result<LeaveClassroomResult>> Handle(
        LeaveClassroomCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.SessionId is { } expected)
        {
            var membership = store.GetMembership(command.ConnectionId);
            if (membership is null || membership.SessionId != expected)
            {
                return ClassroomErrors.NotJoined;
            }
        }

        limiter.Forget(command.ConnectionId);
        var left = store.Leave(command.ConnectionId);
        if (left is null)
        {
            return new LeaveClassroomResult(null, null);
        }

        var sessionId = left.Membership.SessionId;
        if (left.RoomEmpty)
        {
            if (
                left.UnsavedStrokes is not { } unsaved
                || await snapshots.TrySaveAsync(
                    sessionId,
                    left.Membership.UserId,
                    WhiteboardSnapshotReason.RoomClosed,
                    unsaved,
                    cancellationToken
                )
            )
            {
                store.MarkSaved(sessionId, left.Version);
                store.TryRemoveIdle(sessionId);
            }
        }

        return new LeaveClassroomResult(
            sessionId,
            left.UserStillPresent ? null : new PeerLeftDto(sessionId, left.Membership.UserId)
        );
    }
}

/// <summary><c>DrawStroke</c>: thêm nét (đã kiểm hợp lệ) vào bảng; trùng id ⇒ 409, bảng đầy ⇒ <c>classroom.board_full</c>.</summary>
public sealed record DrawStrokeCommand(Guid SessionId, string ConnectionId, StrokeDto? Stroke)
    : ICommand<Result<StrokeDrawnDto>>;

public sealed class DrawStrokeCommandValidator : AbstractValidator<DrawStrokeCommand>
{
    public DrawStrokeCommandValidator()
    {
        RuleFor(x => x.Stroke).NotNull().SetValidator(new StrokeDtoValidator()!);
    }
}

public sealed class DrawStrokeCommandHandler(ClassroomRoomGuard guard, IWhiteboardStore store)
    : ICommandHandler<DrawStrokeCommand, Result<StrokeDrawnDto>>
{
    public ValueTask<Result<StrokeDrawnDto>> Handle(
        DrawStrokeCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = guard.Require(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Draw
        );
        if (!member.IsSuccess)
        {
            return ValueTask.FromResult<Result<StrokeDrawnDto>>(member.Error);
        }

        var stroke = command.Stroke!;
        Result<StrokeDrawnDto> result = store.AddStroke(
            command.ConnectionId,
            command.SessionId,
            stroke
        ) switch
        {
            AddStrokeStatus.Added => new StrokeDrawnDto(
                command.SessionId,
                member.Value.UserId,
                stroke
            ),
            AddStrokeStatus.Duplicate => ClassroomErrors.DuplicateStroke,
            AddStrokeStatus.Full => ClassroomErrors.BoardFull,
            _ => ClassroomErrors.NotJoined,
        };
        return ValueTask.FromResult(result);
    }
}

/// <summary><c>UndoStroke</c>: gỡ nét theo id (của bất kỳ ai trong phòng — bảng dùng chung).</summary>
public sealed record UndoStrokeCommand(Guid SessionId, string ConnectionId, string? StrokeId)
    : ICommand<Result<StrokeUndoneDto>>;

public sealed class UndoStrokeCommandValidator : AbstractValidator<UndoStrokeCommand>
{
    public UndoStrokeCommandValidator()
    {
        RuleFor(x => x.StrokeId)
            .Must(WhiteboardLimits.IsValidStrokeId)
            .WithMessage(Resources.Messages.ClassroomStrokeIdInvalid);
    }
}

public sealed class UndoStrokeCommandHandler(ClassroomRoomGuard guard, IWhiteboardStore store)
    : ICommandHandler<UndoStrokeCommand, Result<StrokeUndoneDto>>
{
    public ValueTask<Result<StrokeUndoneDto>> Handle(
        UndoStrokeCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = guard.Require(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Draw
        );
        Result<StrokeUndoneDto> result =
            !member.IsSuccess ? member.Error
            : store.RemoveStroke(command.ConnectionId, command.SessionId, command.StrokeId!)
                ? new StrokeUndoneDto(command.SessionId, member.Value.UserId, command.StrokeId!)
            : ClassroomErrors.StrokeNotFound;
        return ValueTask.FromResult(result);
    }
}

/// <summary><c>ClearBoard</c>: lưu ảnh chụp <c>Cleared</c> (nếu bảng có nét) rồi xoá sạch bảng.</summary>
public sealed record ClearBoardCommand(Guid SessionId, string ConnectionId)
    : ICommand<Result<BoardClearedDto>>;

public sealed class ClearBoardCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store,
    WhiteboardSnapshots snapshots
) : ICommandHandler<ClearBoardCommand, Result<BoardClearedDto>>
{
    public async ValueTask<Result<BoardClearedDto>> Handle(
        ClearBoardCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = guard.Require(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Draw
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var before = store.Snapshot(command.ConnectionId, command.SessionId);
        if (before is null)
        {
            return ClassroomErrors.NotJoined;
        }

        if (before.Strokes.Count > 0)
        {
            await snapshots.SaveAsync(
                command.SessionId,
                member.Value.UserId,
                WhiteboardSnapshotReason.Cleared,
                before.Strokes,
                cancellationToken
            );
        }

        if (!store.Clear(command.ConnectionId, command.SessionId))
        {
            return ClassroomErrors.NotJoined;
        }

        return new BoardClearedDto(command.SessionId, member.Value.UserId);
    }
}

/// <summary><c>SaveSnapshot</c>: lưu ảnh chụp <c>Manual</c> trạng thái hiện tại.</summary>
public sealed record SaveWhiteboardSnapshotCommand(Guid SessionId, string ConnectionId)
    : ICommand<Result<WhiteboardSnapshotDto>>;

public sealed class SaveWhiteboardSnapshotCommandHandler(
    ClassroomRoomGuard guard,
    IWhiteboardStore store,
    WhiteboardSnapshots snapshots
) : ICommandHandler<SaveWhiteboardSnapshotCommand, Result<WhiteboardSnapshotDto>>
{
    public async ValueTask<Result<WhiteboardSnapshotDto>> Handle(
        SaveWhiteboardSnapshotCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = guard.Require(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Draw
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var current = store.Snapshot(command.ConnectionId, command.SessionId);
        if (current is null)
        {
            return ClassroomErrors.NotJoined;
        }

        var saved = await snapshots.SaveAsync(
            command.SessionId,
            member.Value.UserId,
            WhiteboardSnapshotReason.Manual,
            current.Strokes,
            cancellationToken
        );
        store.MarkSaved(command.SessionId, current.Version);
        return new WhiteboardSnapshotDto(saved.Id, saved.StrokeCount, saved.CreatedAt);
    }
}

/// <summary>Tín hiệu cần chuyển: tới các kết nối của đối phương đang trong phòng (có thể rỗng nếu đối phương chưa vào).</summary>
public sealed record SignalDelivery(
    IReadOnlyList<string> RecipientConnectionIds,
    SignalReceivedDto Signal
);

/// <summary><c>SendSignal</c>: chuyển offer/answer/ice/hangup chỉ tới đối phương của booking trong cùng phòng.</summary>
public sealed record SendSignalCommand(
    Guid SessionId,
    string ConnectionId,
    string? Type,
    JsonElement Payload
) : ICommand<Result<SignalDelivery>>;

public sealed class SendSignalCommandValidator : AbstractValidator<SendSignalCommand>
{
    public SendSignalCommandValidator()
    {
        RuleFor(x => x.Type).ValidSignalType();
        RuleFor(x => x.Payload).ValidSignalPayload();
    }
}

public sealed class SendSignalCommandHandler(ClassroomRoomGuard guard, IWhiteboardStore store)
    : ICommandHandler<SendSignalCommand, Result<SignalDelivery>>
{
    public ValueTask<Result<SignalDelivery>> Handle(
        SendSignalCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = guard.Require(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Signal
        );
        Result<SignalDelivery> result = member.IsSuccess
            ? new SignalDelivery(
                store.PeerConnections(command.SessionId, member.Value.UserId),
                new SignalReceivedDto(
                    command.SessionId,
                    member.Value.UserId,
                    command.Type!,
                    command.Payload.ValueKind == JsonValueKind.Undefined
                        ? null
                        : command.Payload.Clone()
                )
            )
            : member.Error;
        return ValueTask.FromResult(result);
    }
}
