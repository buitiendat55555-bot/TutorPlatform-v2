using System.Collections.Concurrent;
using TutorPlatform.Domain.Classroom;

namespace TutorPlatform.Application.Classroom;

/// <summary>Kết nối đang ở phòng nào, của ai, được ở tới khi nào (đọc từ server — không tin sessionId của client).</summary>
public sealed record ClassroomMembership(Guid SessionId, Guid UserId, DateTimeOffset JoinUntil);

public enum JoinRoomStatus
{
    Joined = 0,

    /// <summary>Kết nối đã ở chính phòng này (gọi lại — idempotent).</summary>
    AlreadyJoined = 1,

    /// <summary>Kết nối đang ở phòng khác.</summary>
    InAnotherRoom = 2,
}

/// <summary>Kết quả vào phòng: <see cref="FirstConnectionOfUser"/> ⇒ cần báo <c>PeerJoined</c> cho người kia.</summary>
public sealed record JoinRoomResult(JoinRoomStatus Status, bool FirstConnectionOfUser);

public enum AddStrokeStatus
{
    Added = 0,
    NotJoined = 1,
    Duplicate = 2,
    Full = 3,
}

/// <summary>
/// Kết quả rời phòng: <see cref="UserStillPresent"/> (người này còn kết nối khác trong phòng ⇒ không báo <c>PeerLeft</c>),
/// <see cref="RoomEmpty"/>; phòng trống mà có thay đổi chưa lưu thì <see cref="UnsavedStrokes"/> khác <c>null</c> (cần lưu
/// ảnh chụp ở phiên bản <see cref="Version"/> rồi gọi <see cref="IWhiteboardStore.MarkSaved"/> + <see cref="IWhiteboardStore.TryRemoveIdle"/>).
/// </summary>
public sealed record LeaveRoomResult(
    ClassroomMembership Membership,
    bool UserStillPresent,
    bool RoomEmpty,
    IReadOnlyList<StrokeDto>? UnsavedStrokes,
    long Version
);

/// <summary>Bản sao trạng thái phòng (để lưu ảnh chụp): nét theo thứ tự vẽ + phiên bản.</summary>
public sealed record RoomSnapshot(IReadOnlyList<StrokeDto> Strokes, long Version);

/// <summary>Phòng bị dọn vì quá cửa sổ giờ; còn thay đổi chưa lưu thì <see cref="UnsavedStrokes"/> khác <c>null</c>.</summary>
public sealed record ExpiredRoom(
    Guid SessionId,
    Guid LastUserId,
    IReadOnlyList<StrokeDto>? UnsavedStrokes
);

/// <summary>
/// Trạng thái bảng trắng trong bộ nhớ theo buổi học (R10, singleton — đủ cho một instance như presence R7): nét theo thứ
/// tự vẽ (≤ <see cref="WhiteboardSnapshot.MaxStrokes"/> nét và ≤ <see cref="WhiteboardStore.MaxTotalPoints"/> điểm mỗi
/// phòng), kết nối nào đang trong phòng. Mọi thao tác trong phòng xác định phòng theo <b>connectionId</b> của server.
/// </summary>
public interface IWhiteboardStore
{
    bool HasRoom(Guid sessionId);

    /// <summary>
    /// Vào phòng (tạo phòng nếu chưa có, nạp <paramref name="initialStrokes"/> — thường từ ảnh chụp mới nhất — chỉ khi
    /// phòng vừa được tạo).
    /// </summary>
    JoinRoomResult Join(
        Guid sessionId,
        DateTimeOffset joinUntil,
        string connectionId,
        ClassroomParticipantDto participant,
        IReadOnlyList<StrokeDto>? initialStrokes
    );

    ClassroomMembership? GetMembership(string connectionId);

    /// <summary>Trạng thái hiện tại (nét + người trong phòng); <c>null</c> nếu phòng không còn.</summary>
    ClassroomJoinedDto? GetState(Guid sessionId);

    AddStrokeStatus AddStroke(string connectionId, Guid sessionId, StrokeDto stroke);

    /// <summary>Xoá nét <paramref name="strokeId"/>; <c>false</c> nếu không có.</summary>
    bool RemoveStroke(string connectionId, Guid sessionId, string strokeId);

    /// <summary>Bản sao nét hiện tại; <c>null</c> nếu kết nối không ở phòng này.</summary>
    RoomSnapshot? Snapshot(string connectionId, Guid sessionId);

    /// <summary>Xoá sạch bảng; <c>false</c> nếu kết nối không ở phòng này.</summary>
    bool Clear(string connectionId, Guid sessionId);

    /// <summary>Kết nối đối phương (người dùng khác <paramref name="exceptUserId"/>) trong phòng.</summary>
    IReadOnlyList<string> PeerConnections(Guid sessionId, Guid exceptUserId);

    /// <summary>Rời phòng; <c>null</c> nếu kết nối không ở phòng nào.</summary>
    LeaveRoomResult? Leave(string connectionId);

    /// <summary>Ghi nhận đã lưu ảnh chụp tới phiên bản <paramref name="version"/>.</summary>
    void MarkSaved(Guid sessionId, long version);

    /// <summary>Gỡ phòng nếu đang trống và không còn thay đổi chưa lưu.</summary>
    bool TryRemoveIdle(Guid sessionId);

    /// <summary>Gỡ mọi phòng đã quá cửa sổ giờ (<c>joinUntil &lt; now</c>), kể cả còn người.</summary>
    IReadOnlyList<ExpiredRoom> TakeExpired(DateTimeOffset now);
}

/// <inheritdoc />
public sealed class WhiteboardStore : IWhiteboardStore
{
    /// <summary>Tổng số điểm tối đa mỗi phòng (chặn phình bộ nhớ/ảnh chụp: 5000 nét × 2000 điểm là quá lớn).</summary>
    public const int MaxTotalPoints = 200_000;

    private readonly ConcurrentDictionary<Guid, Room> _rooms = new();
    private readonly ConcurrentDictionary<string, Guid> _connections = new(StringComparer.Ordinal);

    public bool HasRoom(Guid sessionId) => _rooms.ContainsKey(sessionId);

    public JoinRoomResult Join(
        Guid sessionId,
        DateTimeOffset joinUntil,
        string connectionId,
        ClassroomParticipantDto participant,
        IReadOnlyList<StrokeDto>? initialStrokes
    )
    {
        ArgumentException.ThrowIfNullOrEmpty(connectionId);
        ArgumentNullException.ThrowIfNull(participant);
        while (true)
        {
            if (_connections.TryGetValue(connectionId, out var current))
            {
                return current == sessionId
                    ? new JoinRoomResult(JoinRoomStatus.AlreadyJoined, false)
                    : new JoinRoomResult(JoinRoomStatus.InAnotherRoom, false);
            }

            var room = _rooms.GetOrAdd(
                sessionId,
                id => new Room(id, joinUntil, initialStrokes ?? [])
            );
            lock (room.Gate)
            {
                if (room.Closed)
                {
                    // Phòng vừa bị gỡ song song: thử lại với phòng mới.
                    _rooms.TryRemove(new KeyValuePair<Guid, Room>(sessionId, room));
                    continue;
                }

                if (!_connections.TryAdd(connectionId, sessionId))
                {
                    continue;
                }

                var first = !room.Participants.Values.Any(p => p.UserId == participant.UserId);
                room.Participants[connectionId] = participant;
                room.LastUserId = participant.UserId;
                return new JoinRoomResult(JoinRoomStatus.Joined, first);
            }
        }
    }

    public ClassroomMembership? GetMembership(string connectionId)
    {
        if (
            !_connections.TryGetValue(connectionId, out var sessionId)
            || !_rooms.TryGetValue(sessionId, out var room)
        )
        {
            return null;
        }

        lock (room.Gate)
        {
            return !room.Closed && room.Participants.TryGetValue(connectionId, out var p)
                ? new ClassroomMembership(sessionId, p.UserId, room.JoinUntil)
                : null;
        }
    }

    public ClassroomJoinedDto? GetState(Guid sessionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return null;
        }

        lock (room.Gate)
        {
            return room.Closed
                ? null
                : new ClassroomJoinedDto(sessionId, [.. room.Strokes.Values], Participants(room));
        }
    }

    public AddStrokeStatus AddStroke(string connectionId, Guid sessionId, StrokeDto stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        return WithMember(
            connectionId,
            sessionId,
            room =>
            {
                if (room.Strokes.ContainsKey(stroke.Id))
                {
                    return AddStrokeStatus.Duplicate;
                }

                if (
                    room.Strokes.Count >= WhiteboardSnapshot.MaxStrokes
                    || room.TotalPoints + stroke.Points.Count > MaxTotalPoints
                )
                {
                    return AddStrokeStatus.Full;
                }

                room.Strokes.Add(stroke.Id, stroke);
                room.TotalPoints += stroke.Points.Count;
                room.Version++;
                return AddStrokeStatus.Added;
            },
            AddStrokeStatus.NotJoined
        );
    }

    public bool RemoveStroke(string connectionId, Guid sessionId, string strokeId) =>
        WithMember(
            connectionId,
            sessionId,
            room =>
            {
                if (!room.Strokes.Remove(strokeId, out var removed))
                {
                    return false;
                }

                room.TotalPoints -= removed.Points.Count;
                room.Version++;
                return true;
            },
            false
        );

    public RoomSnapshot? Snapshot(string connectionId, Guid sessionId) =>
        WithMember(
            connectionId,
            sessionId,
            room => new RoomSnapshot([.. room.Strokes.Values], room.Version),
            (RoomSnapshot?)null
        );

    public bool Clear(string connectionId, Guid sessionId) =>
        WithMember(
            connectionId,
            sessionId,
            room =>
            {
                room.Strokes.Clear();
                room.TotalPoints = 0;
                room.Version++;
                return true;
            },
            false
        );

    public IReadOnlyList<string> PeerConnections(Guid sessionId, Guid exceptUserId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return [];
        }

        lock (room.Gate)
        {
            return room.Closed
                ? []
                :
                [
                    .. room
                        .Participants.Where(p => p.Value.UserId != exceptUserId)
                        .Select(p => p.Key),
                ];
        }
    }

    public LeaveRoomResult? Leave(string connectionId)
    {
        if (
            !_connections.TryRemove(connectionId, out var sessionId)
            || !_rooms.TryGetValue(sessionId, out var room)
        )
        {
            return null;
        }

        lock (room.Gate)
        {
            if (!room.Participants.Remove(connectionId, out var participant))
            {
                return null;
            }

            var membership = new ClassroomMembership(sessionId, participant.UserId, room.JoinUntil);
            var stillPresent = room.Participants.Values.Any(p => p.UserId == participant.UserId);
            var empty = room.Participants.Count == 0;
            var unsaved =
                empty && room.Version != room.SavedVersion
                    ? (IReadOnlyList<StrokeDto>)[.. room.Strokes.Values]
                    : null;
            return new LeaveRoomResult(membership, stillPresent, empty, unsaved, room.Version);
        }
    }

    public void MarkSaved(Guid sessionId, long version)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return;
        }

        lock (room.Gate)
        {
            room.SavedVersion = Math.Max(room.SavedVersion, version);
        }
    }

    public bool TryRemoveIdle(Guid sessionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return false;
        }

        lock (room.Gate)
        {
            if (room.Participants.Count > 0 || room.Version != room.SavedVersion)
            {
                return false;
            }

            room.Closed = true;
            _rooms.TryRemove(new KeyValuePair<Guid, Room>(sessionId, room));
            return true;
        }
    }

    public IReadOnlyList<ExpiredRoom> TakeExpired(DateTimeOffset now)
    {
        var expired = new List<ExpiredRoom>();
        foreach (var (sessionId, room) in _rooms)
        {
            lock (room.Gate)
            {
                if (room.Closed || room.JoinUntil >= now)
                {
                    continue;
                }

                room.Closed = true;
                foreach (var connectionId in room.Participants.Keys)
                {
                    _connections.TryRemove(new KeyValuePair<string, Guid>(connectionId, sessionId));
                }

                expired.Add(
                    new ExpiredRoom(
                        sessionId,
                        room.LastUserId,
                        room.Version != room.SavedVersion ? [.. room.Strokes.Values] : null
                    )
                );
                _rooms.TryRemove(new KeyValuePair<Guid, Room>(sessionId, room));
            }
        }

        return expired;
    }

    private T WithMember<T>(string connectionId, Guid sessionId, Func<Room, T> action, T notJoined)
    {
        if (
            !_connections.TryGetValue(connectionId, out var joined)
            || joined != sessionId
            || !_rooms.TryGetValue(sessionId, out var room)
        )
        {
            return notJoined;
        }

        lock (room.Gate)
        {
            return room.Closed || !room.Participants.ContainsKey(connectionId)
                ? notJoined
                : action(room);
        }
    }

    private static List<ClassroomParticipantDto> Participants(Room room) =>
        [.. room.Participants.Values.DistinctBy(p => p.UserId)];

    private sealed class Room
    {
        public Room(Guid sessionId, DateTimeOffset joinUntil, IReadOnlyList<StrokeDto> initial)
        {
            SessionId = sessionId;
            JoinUntil = joinUntil;
            foreach (
                var stroke in initial
                    .DistinctBy(s => s.Id, StringComparer.Ordinal)
                    .Take(WhiteboardSnapshot.MaxStrokes)
            )
            {
                if (TotalPoints + stroke.Points.Count > MaxTotalPoints)
                {
                    break;
                }

                Strokes.Add(stroke.Id, stroke);
                TotalPoints += stroke.Points.Count;
            }
        }

        public Lock Gate { get; } = new();

        public Guid SessionId { get; }

        public DateTimeOffset JoinUntil { get; }

        public OrderedDictionary<string, StrokeDto> Strokes { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, ClassroomParticipantDto> Participants { get; } =
            new(StringComparer.Ordinal);

        public int TotalPoints { get; set; }

        /// <summary>Tăng sau mỗi thay đổi; bằng <see cref="SavedVersion"/> ⇒ không có gì chưa lưu.</summary>
        public long Version { get; set; }

        public long SavedVersion { get; set; }

        public Guid LastUserId { get; set; }

        public bool Closed { get; set; }
    }
}
