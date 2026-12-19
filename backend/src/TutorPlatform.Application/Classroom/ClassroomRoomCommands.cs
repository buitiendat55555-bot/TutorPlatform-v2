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

/// <summary>
/// Kiểm người gọi đã join phòng <c>sessionId</c> bằng chính kết nối này, còn trong cửa sổ giờ, chưa vượt tần suất (theo
/// người + phòng + loại), và booking/buổi vẫn còn hiệu lực (kiểm lại CSDL tối đa mỗi
/// <see cref="ClassroomSettings.AvailabilityRecheck"/> — huỷ/từ chối/hoàn tiền giữa giờ ⇒ <c>classroom.session_unavailable</c>).
/// </summary>
public sealed class ClassroomRoomGuard(
    IWhiteboardStore store,
    ClassroomRateLimiter limiter,
    IClassroomAvailability availability,
    ICurrentUser currentUser,
    TimeProvider time
)
{
    public async ValueTask<Result<ClassroomMembership>> RequireAsync(
        Guid sessionId,
        string connectionId,
        ClassroomEventKind kind,
        CancellationToken cancellationToken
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

        if (!limiter.TryAcquire(userId, sessionId, kind))
        {
            return ClassroomErrors.RateLimited;
        }

        return await availability.IsAvailableAsync(sessionId, cancellationToken)
            ? membership
            : ClassroomErrors.SessionUnavailable;
    }
}

/// <summary>
/// Dọn các phòng đã quá cửa sổ giờ (lưu ảnh chụp <c>RoomClosed</c> nếu còn thay đổi chưa lưu) — gọi khi có người
/// <c>JoinSession</c> và định kỳ từ job nền (<see cref="SweepExpiredClassroomsCommand"/>).
/// </summary>
public sealed class ClassroomSweeper(
    IWhiteboardStore store,
    WhiteboardSnapshots snapshots,
    TimeProvider time
)
{
    public async Task<int> SweepAsync(CancellationToken cancellationToken)
    {
        var expired = store.TakeExpired(time.GetUtcNow());
        foreach (var room in expired)
        {
            if (room.UnsavedStrokes is { } unsaved)
            {
                await snapshots.TrySaveAsync(
                    room.SessionId,
                    room.LastUserId,
                    WhiteboardSnapshotReason.RoomClosed,
                    unsaved,
                    cancellationToken
                );
            }
        }

        return expired.Count;
    }
}

/// <summary>Job nền: dọn phòng học quá giờ kể cả khi không ai vào phòng mới. Trả số phòng đã dọn.</summary>
public sealed record SweepExpiredClassroomsCommand : ICommand<int>;

public sealed class SweepExpiredClassroomsCommandHandler(ClassroomSweeper sweeper)
    : ICommandHandler<SweepExpiredClassroomsCommand, int>
{
    public async ValueTask<int> Handle(
        SweepExpiredClassroomsCommand command,
        CancellationToken cancellationToken
    ) => await sweeper.SweepAsync(cancellationToken);
}

/// <summary>
/// Vào phòng: kết quả có <see cref="PeerJoined"/> khi đây là kết nối đầu tiên của người này trong phòng; có
/// <see cref="Handoff"/> khi người này đã có kết nối khác (thiết bị thứ hai) — video chuyển sang kết nối mới.
/// </summary>
public sealed record JoinClassroomResult(PeerJoinedDto? PeerJoined, MediaHandoff? Handoff = null);

/// <summary>
/// Video của một người (<see cref="Peer"/>) chuyển sang kết nối khác của chính họ — vào thêm thiết bị, hoặc thiết bị giữ video
/// rời phòng trong khi còn thiết bị khác. Hub gửi <c>hangup</c> "từ" người này tới kết nối giữ video của đối phương
/// (<see cref="CounterpartConnectionIds"/>) để họ bỏ phiên WebRTC cũ; kết nối bị thay (<see cref="DisplacedConnectionId"/>)
/// nhận <c>hangup</c> "từ" từng người trong <see cref="DisplacedPeerIds"/> (lớp nhóm: mỗi người một phiên mesh). <see cref="AnnounceRejoin"/> ⇒ gửi thêm <c>PeerJoined</c> cho đối
/// phương để họ chủ động gọi lại (thiết bị nhận lại video đang không có phiên nên không tự gọi).
/// </summary>
public sealed record MediaHandoff(
    PeerJoinedDto Peer,
    IReadOnlyList<string> CounterpartConnectionIds,
    string? DisplacedConnectionId = null,
    IReadOnlyList<Guid>? DisplacedPeerIds = null,
    bool AnnounceRejoin = false
);

/// <summary>
/// <c>JoinSession</c>: học viên/gia sư của booking <c>Confirmed</c>, buổi <c>Scheduled</c>, trong cửa sổ
/// [StartsAt − JoinBefore, EndsAt + JoinAfter]. Phòng chưa có trong bộ nhớ ⇒ nạp ảnh chụp mới nhất; phòng vừa bị gỡ song
/// song (tạo lại mà chưa nạp) ⇒ nạp rồi <see cref="IWhiteboardStore.Seed"/>. Dọn các phòng đã quá giờ. Mỗi kết nối chỉ ở
/// một phòng; mỗi người tối đa <see cref="ClassroomSettings.MaxConnectionsPerUserInRoom"/> kết nối trong phòng.
/// </summary>
public sealed record JoinClassroomCommand(Guid SessionId, string ConnectionId)
    : ICommand<Result<JoinClassroomResult>>;

public sealed class JoinClassroomCommandHandler(
    ClassroomAccess access,
    ClassroomSettings settings,
    IWhiteboardStore store,
    WhiteboardSnapshots snapshots,
    ClassroomSweeper sweeper,
    IClassroomAvailability availability,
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

        availability.Remember(session.SessionId, session.IsAvailable);
        if (!session.IsAvailable)
        {
            return ClassroomErrors.SessionUnavailable;
        }

        var now = time.GetUtcNow();
        if (!access.IsWithinWindow(session, now))
        {
            return ClassroomErrors.OutsideWindow;
        }

        await sweeper.SweepAsync(cancellationToken);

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
        switch (joined.Status)
        {
            case JoinRoomStatus.InAnotherRoom:
                return ClassroomErrors.AlreadyInAnotherSession;
            case JoinRoomStatus.TooManyConnections:
                return ClassroomErrors.TooManyConnections;
            default:
                break;
        }

        store.RememberTutor(session.SessionId, session.TutorUserId);
        if (joined.NeedsSeed)
        {
            // Phòng được tạo lại mà chưa nạp (vừa bị gỡ giữa HasRoom và Join): nạp ảnh chụp, lần nạp đầu thắng.
            store.Seed(
                session.SessionId,
                await snapshots.LoadLatestAsync(session.SessionId, cancellationToken)
            );
        }

        var peer = new PeerJoinedDto(session.SessionId, userId, participant.FullName);
        if (joined.FirstConnectionOfUser)
        {
            return new JoinClassroomResult(peer);
        }

        // Tính tuyến trong một lần giữ khoá; kết nối đã bị thiết bị vào sau thay ngay (vào gần như đồng thời) ⇒ không handoff,
        // thiết bị vào sau tự làm handoff của nó.
        return
            joined.Status == JoinRoomStatus.Joined
            && store.MediaRouteOf(session.SessionId, command.ConnectionId) is { } route
            ? new JoinClassroomResult(
                null,
                new MediaHandoff(
                    peer,
                    route.CounterpartConnections,
                    route.PreviousConnection,
                    route.CounterpartUserIds
                )
            )
            : new JoinClassroomResult(null);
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
            : store.GetState(query.SessionId) is { } state
                ? state with
                {
                    BreakTimer = BreakTimerDto.From(
                        query.SessionId,
                        store.BreakTimerOf(query.SessionId),
                        time.GetUtcNow(),
                        store.BreakTimerRevisionOf(query.SessionId)
                    ),
                    LectureRecording = store.LectureRecordingOf(query.SessionId),
                }
            : ClassroomErrors.NotJoined;
        return ValueTask.FromResult(result);
    }
}

/// <summary>Kết quả rời phòng: <see cref="SessionId"/> <c>null</c> nếu kết nối không ở phòng nào.</summary>
public sealed record LeaveClassroomResult(
    Guid? SessionId,
    PeerLeftDto? PeerLeft,
    MediaHandoff? MediaMoved = null
);

/// <summary>
/// <c>LeaveSession</c> / ngắt kết nối: rời phòng của kết nối (có <see cref="SessionId"/> thì phải khớp). Người cuối rời ⇒
/// lưu ảnh chụp <c>RoomClosed</c> nếu còn thay đổi chưa lưu rồi gỡ phòng khỏi bộ nhớ (lưu lỗi ⇒ giữ phòng, đã log). Kết
/// nối cuối của một người rời ⇒ gỡ hạn mức tần suất của người đó trong phòng.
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

        var left = store.Leave(command.ConnectionId);
        if (left is null)
        {
            return new LeaveClassroomResult(null, null);
        }

        var sessionId = left.Membership.SessionId;
        if (!left.UserStillPresent)
        {
            limiter.Forget(left.Membership.UserId, sessionId);
        }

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
            left.UserStillPresent ? null : new PeerLeftDto(sessionId, left.Membership.UserId),
            left.MediaMovedFor is { } moved
            && store.MediaRouteOfUser(sessionId, moved.UserId) is { } route
                ? new MediaHandoff(
                    new PeerJoinedDto(sessionId, moved.UserId, moved.FullName),
                    route.CounterpartConnections,
                    AnnounceRejoin: true
                )
                : null
        );
    }
}

/// <summary>
/// <c>DrawStroke</c>: thêm nét (đã kiểm hợp lệ, toạ độ làm tròn <see cref="WhiteboardLimits.CoordinateDecimals"/> chữ số)
/// vào bảng; trùng id ⇒ 409, bảng đầy (số nét/điểm/dung lượng) ⇒ <c>classroom.board_full</c>.
/// </summary>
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
    public async ValueTask<Result<StrokeDrawnDto>> Handle(
        DrawStrokeCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Draw,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var stroke = WhiteboardLimits.RoundCoordinates(command.Stroke!);
        return store.AddStroke(command.ConnectionId, command.SessionId, stroke) switch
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
    public async ValueTask<Result<StrokeUndoneDto>> Handle(
        UndoStrokeCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Draw,
            cancellationToken
        );
        return !member.IsSuccess ? member.Error
            : store.RemoveStroke(command.ConnectionId, command.SessionId, command.StrokeId!)
                ? new StrokeUndoneDto(command.SessionId, member.Value.UserId, command.StrokeId!)
            : ClassroomErrors.StrokeNotFound;
    }
}

/// <summary>
/// <c>ClearBoard</c>: lấy-và-xoá bảng trong một khoá rồi lưu chính các nét đó thành ảnh chụp <c>Cleared</c> (nếu có nét) —
/// nét vẽ chen giữa không bị mất. Lưu lỗi ⇒ đặt lại các nét rồi ném lỗi (bảng không đổi với người khác). Giới hạn 1 lần lưu/
/// xoá mỗi <see cref="ClassroomSettings.PersistInterval"/> mỗi người mỗi phòng.
/// </summary>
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
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Persist,
            cancellationToken
        );
        if (!member.IsSuccess)
        {
            return member.Error;
        }

        var cleared = store.Clear(command.ConnectionId, command.SessionId);
        if (cleared is null)
        {
            return ClassroomErrors.NotJoined;
        }

        if (cleared.Strokes.Count > 0)
        {
            Result<WhiteboardSnapshot> saved;
            try
            {
                saved = await snapshots.SaveAsync(
                    command.SessionId,
                    member.Value.UserId,
                    WhiteboardSnapshotReason.Cleared,
                    cleared.Strokes,
                    cancellationToken
                );
            }
            catch
            {
                store.Restore(command.SessionId, cleared.Strokes);
                throw;
            }

            if (!saved.IsSuccess)
            {
                store.Restore(command.SessionId, cleared.Strokes);
                return saved.Error;
            }
        }

        // Bảng trống tương đương ảnh chụp mới nhất (Cleared ⇒ nạp lại là bảng trống): không cần lưu RoomClosed nữa.
        store.MarkSaved(command.SessionId, cleared.Version);
        return new BoardClearedDto(command.SessionId, member.Value.UserId);
    }
}

/// <summary>
/// <c>SaveSnapshot</c>: lưu ảnh chụp <c>Manual</c> trạng thái hiện tại. Bảng không đổi từ lần lưu gần nhất ⇒ trả ảnh chụp
/// gần nhất, không ghi CSDL. Giới hạn 1 lần lưu/xoá mỗi <see cref="ClassroomSettings.PersistInterval"/> mỗi người mỗi
/// phòng; ảnh chụp vượt trần dung lượng ⇒ <c>classroom.snapshot_too_large</c>.
/// </summary>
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
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Persist,
            cancellationToken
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

        if (
            !current.HasUnsavedChanges
            && await snapshots.LatestInfoAsync(command.SessionId, cancellationToken)
                is { Reason: not WhiteboardSnapshotReason.Cleared } latest
        )
        {
            return new WhiteboardSnapshotDto(latest.Id, latest.StrokeCount, latest.CreatedAt);
        }

        var saved = await snapshots.SaveAsync(
            command.SessionId,
            member.Value.UserId,
            WhiteboardSnapshotReason.Manual,
            current.Strokes,
            cancellationToken
        );
        if (!saved.IsSuccess)
        {
            return saved.Error;
        }

        store.MarkSaved(command.SessionId, current.Version);
        return new WhiteboardSnapshotDto(
            saved.Value.Id,
            saved.Value.StrokeCount,
            saved.Value.CreatedAt
        );
    }
}

/// <summary>Tín hiệu cần chuyển: tới các kết nối của đối phương đang trong phòng (có thể rỗng nếu đối phương chưa vào).</summary>
public sealed record SignalDelivery(
    IReadOnlyList<string> RecipientConnectionIds,
    SignalReceivedDto Signal
);

/// <summary>
/// <c>SendSignal</c>: chuyển offer/answer/ice/hangup chỉ tới kết nối giữ video của đối phương trong cùng phòng. Mỗi người
/// chỉ một kết nối giữ video (kết nối vào gần nhất): tín hiệu từ thiết bị cũ bị bỏ (không lỗi) để hai thiết bị của cùng
/// một người không giành nhau một phiên WebRTC.
/// </summary>
public sealed record SendSignalCommand(
    Guid SessionId,
    string ConnectionId,
    string? Type,
    JsonElement Payload,
    Guid? ToUserId = null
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
    public async ValueTask<Result<SignalDelivery>> Handle(
        SendSignalCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var member = await guard.RequireAsync(
            command.SessionId,
            command.ConnectionId,
            ClassroomEventKind.Signal,
            cancellationToken
        );
        return member.IsSuccess
            ? new SignalDelivery(
                command.ToUserId is { } to
                    ? store.SignalRecipientsTo(command.SessionId, command.ConnectionId, to)
                    : store.SignalRecipients(command.SessionId, command.ConnectionId),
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
    }
}
