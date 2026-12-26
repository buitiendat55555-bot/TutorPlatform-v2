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

    /// <summary>Người này đã có đủ <see cref="ClassroomSettings.MaxConnectionsPerUserInRoom"/> kết nối trong phòng.</summary>
    TooManyConnections = 3,
}

/// <summary>
/// Kết quả vào phòng: <see cref="FirstConnectionOfUser"/> ⇒ cần báo <c>PeerJoined</c> cho người kia; <see cref="NeedsSeed"/>
/// ⇒ phòng được tạo mà chưa nạp ảnh chụp (vd. phòng vừa bị gỡ song song lúc kiểm <see cref="IWhiteboardStore.HasRoom"/>) —
/// bên gọi nạp ảnh chụp mới nhất rồi gọi <see cref="IWhiteboardStore.Seed"/>.
/// </summary>
public sealed record JoinRoomResult(
    JoinRoomStatus Status,
    bool FirstConnectionOfUser,
    bool NeedsSeed = false
);

public enum AddStrokeStatus
{
    Added = 0,
    NotJoined = 1,
    Duplicate = 2,
    Full = 3,
}

/// <summary>
/// Kết quả rời phòng: <see cref="UserStillPresent"/> (người này còn kết nối khác trong phòng ⇒ không báo <c>PeerLeft</c>),
/// <see cref="MediaMovedFor"/> khác <c>null</c> ⇒ kết nối rời là kết nối giữ video của người này và họ còn kết nối khác (video
/// chuyển sang kết nối vào gần nhất còn lại — đối phương cần dựng lại phiên WebRTC);
/// <see cref="RoomEmpty"/>; phòng trống mà có thay đổi chưa lưu thì <see cref="UnsavedStrokes"/> khác <c>null</c> (cần lưu
/// ảnh chụp ở phiên bản <see cref="Version"/> rồi gọi <see cref="IWhiteboardStore.MarkSaved"/> + <see cref="IWhiteboardStore.TryRemoveIdle"/>).
/// </summary>
public sealed record LeaveRoomResult(
    ClassroomMembership Membership,
    bool UserStillPresent,
    bool RoomEmpty,
    IReadOnlyList<StrokeDto>? UnsavedStrokes,
    long Version,
    ClassroomParticipantDto? MediaMovedFor = null
);

/// <summary>
/// Tuyến video của một kết nối giữ video: kết nối giữ video của các người khác (<see cref="CounterpartConnections"/>) và
/// kết nối giữ video trước đó của chính người này (<see cref="PreviousConnection"/>, <c>null</c> nếu không có).
/// </summary>
public sealed record MediaRoute(
    string MediaConnection,
    IReadOnlyList<string> CounterpartConnections,
    string? PreviousConnection,
    IReadOnlyList<Guid>? CounterpartUserIds = null
);

/// <summary>
/// Bản sao trạng thái phòng (để lưu ảnh chụp): nét theo thứ tự vẽ + phiên bản; <see cref="SavedVersion"/> = phiên bản đã
/// lưu gần nhất (bằng <see cref="Version"/> ⇒ không có gì mới để lưu).
/// </summary>
public sealed record RoomSnapshot(IReadOnlyList<StrokeDto> Strokes, long Version, long SavedVersion)
{
    public bool HasUnsavedChanges => Version != SavedVersion;
}

/// <summary>Phòng bị dọn vì quá cửa sổ giờ; còn thay đổi chưa lưu thì <see cref="UnsavedStrokes"/> khác <c>null</c>.</summary>
public sealed record ExpiredRoom(
    Guid SessionId,
    Guid LastUserId,
    IReadOnlyList<StrokeDto>? UnsavedStrokes
);

/// <summary>
/// Trạng thái bảng trắng trong bộ nhớ theo buổi học (R10, singleton — đủ cho một instance như presence R7): nét theo thứ
/// tự vẽ (≤ <see cref="WhiteboardSnapshot.MaxStrokes"/> nét, ≤ <see cref="WhiteboardStore.MaxTotalPoints"/> điểm và JSON ≤
/// trần dung lượng ảnh chụp mỗi phòng — ảnh chụp của bảng luôn lưu được), kết nối nào đang trong phòng (≤
/// <see cref="ClassroomSettings.MaxConnectionsPerUserInRoom"/> mỗi người). Mọi thao tác trong phòng xác định phòng theo
/// <b>connectionId</b> của server.
/// </summary>
public interface IWhiteboardStore
{
    bool HasRoom(Guid sessionId);

    /// <summary>Người dùng còn ít nhất một kết nối trong phòng (chặn huỷ chỗ lớp nhóm khi đang ngồi trong lớp — Đợt 9).</summary>
    bool IsPresent(Guid sessionId, Guid userId);

    /// <summary>
    /// Vào phòng (tạo phòng nếu chưa có, nạp <paramref name="initialStrokes"/> — thường từ ảnh chụp mới nhất — chỉ khi
    /// phòng vừa được tạo; <c>null</c> ⇒ phòng tạo ra ở trạng thái "chờ nạp", xem <see cref="JoinRoomResult.NeedsSeed"/>).
    /// </summary>
    JoinRoomResult Join(
        Guid sessionId,
        DateTimeOffset joinUntil,
        string connectionId,
        ClassroomParticipantDto participant,
        IReadOnlyList<StrokeDto>? initialStrokes
    );

    /// <summary>
    /// Nạp ảnh chụp vào phòng đang chờ nạp (đặt trước các nét đã vẽ, bỏ trùng id); lần đầu thắng. <c>false</c> nếu phòng
    /// không còn hoặc đã nạp/đã xoá bảng.
    /// </summary>
    bool Seed(Guid sessionId, IReadOnlyList<StrokeDto> strokes);

    ClassroomMembership? GetMembership(string connectionId);

    /// <summary>Trạng thái hiện tại (nét + người trong phòng); <c>null</c> nếu phòng không còn.</summary>
    ClassroomJoinedDto? GetState(Guid sessionId);

    AddStrokeStatus AddStroke(string connectionId, Guid sessionId, StrokeDto stroke);

    /// <summary>Xoá nét <paramref name="strokeId"/>; <c>false</c> nếu không có.</summary>
    bool RemoveStroke(string connectionId, Guid sessionId, string strokeId);

    /// <summary>Bản sao nét hiện tại; <c>null</c> nếu kết nối không ở phòng này.</summary>
    RoomSnapshot? Snapshot(string connectionId, Guid sessionId);

    /// <summary>
    /// Lấy-và-xoá sạch bảng trong cùng một khoá: trả đúng các nét đã bị xoá (<see cref="RoomSnapshot.Version"/> là phiên
    /// bản SAU khi xoá); <c>null</c> nếu kết nối không ở phòng này.
    /// </summary>
    RoomSnapshot? Clear(string connectionId, Guid sessionId);

    /// <summary>Đặt lại các nét vừa xoá (lưu ảnh chụp <c>Cleared</c> thất bại) trước các nét vẽ sau đó, bỏ trùng id.</summary>
    void Restore(Guid sessionId, IReadOnlyList<StrokeDto> strokes);

    /// <summary>Kết nối đối phương (người dùng khác <paramref name="exceptUserId"/>) trong phòng.</summary>
    IReadOnlyList<string> PeerConnections(Guid sessionId, Guid exceptUserId);

    /// <summary>
    /// Kết nối "giữ video" của <paramref name="userId"/>: kết nối vào phòng gần nhất (bỏ qua <paramref name="excludingConnectionId"/>);
    /// <c>null</c> nếu người đó không có kết nối nào khác trong phòng.
    /// </summary>
    string? MediaConnection(Guid sessionId, Guid userId, string? excludingConnectionId = null);

    /// <summary>
    /// Người nhận tín hiệu WebRTC gửi từ <paramref name="fromConnectionId"/>: rỗng nếu kết nối gửi không phải kết nối giữ video của
    /// người gửi (thiết bị cũ đã bị thiết bị vào sau thay thế); ngược lại là kết nối giữ video của từng người khác trong phòng.
    /// </summary>
    IReadOnlyList<string> SignalRecipients(Guid sessionId, string fromConnectionId);

    /// <summary>
    /// Như <see cref="SignalRecipients"/> nhưng chỉ tới kết nối giữ video của <paramref name="toUserId"/> (WebRTC mesh của lớp
    /// nhóm: mỗi cặp người một phiên). Người nhận không trong phòng hoặc là chính người gửi ⇒ rỗng.
    /// </summary>
    IReadOnlyList<string> SignalRecipientsTo(
        Guid sessionId,
        string fromConnectionId,
        Guid toUserId
    );

    /// <summary>
    /// Tuyến video của kết nối <paramref name="connectionId"/> tính trong MỘT lần giữ khoá phòng: <c>null</c> nếu kết nối không
    /// (còn) là kết nối giữ video của chủ nó — tránh hai thiết bị vào gần như đồng thời cùng tính handoff trên trạng thái lệch.
    /// </summary>
    MediaRoute? MediaRouteOf(Guid sessionId, string connectionId);

    /// <summary>Như <see cref="MediaRouteOf(Guid, string)"/> nhưng cho kết nối giữ video hiện tại của <paramref name="userId"/>.</summary>
    MediaRoute? MediaRouteOfUser(Guid sessionId, Guid userId);

    /// <summary>Rời phòng; <c>null</c> nếu kết nối không ở phòng nào.</summary>
    LeaveRoomResult? Leave(string connectionId);

    /// <summary>Ghi nhớ gia sư của phòng (gọi khi vào phòng; dùng để kiểm quyền điều khiển lớp mà không truy vấn CSDL).</summary>
    void RememberTutor(Guid sessionId, Guid tutorUserId);

    /// <summary>Gia sư của phòng đã ghi nhớ; <c>null</c> nếu phòng không còn.</summary>
    Guid? TutorOf(Guid sessionId);

    /// <summary>
    /// Đặt (<paramref name="state"/> khác <c>null</c>) hoặc dừng đồng hồ giải lao của phòng.
    /// Trạng thái mất khi phòng bị gỡ (mọi người rời) — như bảng trắng chưa lưu.
    /// </summary>
    /// Trả số hiệu (revision) tăng dần của lần đặt này để client bỏ sự kiện đến trễ; <c>null</c> nếu kết nối không ở phòng.
    long? SetBreakTimer(string connectionId, Guid sessionId, BreakTimerState? state);

    /// <summary>Đồng hồ giải lao đang chạy của phòng; <c>null</c> nếu chưa đặt/đã dừng.</summary>
    BreakTimerState? BreakTimerOf(Guid sessionId);

    /// <summary>Số hiệu lần đặt/dừng đồng hồ gần nhất của phòng (0 nếu chưa đặt).</summary>
    long BreakTimerRevisionOf(Guid sessionId);

    /// <summary>Bật/tắt ghi lời giảng của phòng; <c>false</c> nếu kết nối không ở phòng này.</summary>
    bool SetLectureRecording(string connectionId, Guid sessionId, bool recording);

    /// <summary>Phòng đang bật ghi lời giảng (phòng không còn ⇒ <c>false</c>).</summary>
    bool LectureRecordingOf(Guid sessionId);

    /// <summary>
    /// Đặt/tắt (<c>null</c>) ngưỡng nhắc treo máy và xoá báo cáo cũ; trả số hiệu tăng dần, <c>null</c> nếu kết nối không ở phòng.
    /// </summary>
    long? SetAttendanceWatch(string connectionId, Guid sessionId, AttendanceWatchState? state);

    /// <summary>
    /// Ghi báo cáo treo máy của chủ kết nối; <c>false</c> nếu phòng không theo dõi, kết nối không ở phòng, hoặc không phải
    /// kết nối giữ video của người đó.
    /// </summary>
    bool ReportAttendance(string connectionId, Guid sessionId, StudentAttendanceState state);

    /// <summary>Ngưỡng, số hiệu và báo cáo gần nhất theo học viên.</summary>
    (
        AttendanceWatchState? Watch,
        long Revision,
        IReadOnlyDictionary<Guid, StudentAttendanceState> Reports
    ) AttendanceOf(Guid sessionId);

    /// <summary>Mọi kết nối của một người trong phòng.</summary>
    IReadOnlyList<string> ConnectionsOf(Guid sessionId, Guid userId);

    /// <summary>Ghi nhận đã lưu ảnh chụp tới phiên bản <paramref name="version"/>.</summary>
    void MarkSaved(Guid sessionId, long version);

    /// <summary>Gỡ phòng nếu đang trống và không còn thay đổi chưa lưu.</summary>
    bool TryRemoveIdle(Guid sessionId);

    /// <summary>Gỡ mọi phòng đã quá cửa sổ giờ (<c>joinUntil &lt; now</c>), kể cả còn người.</summary>
    IReadOnlyList<ExpiredRoom> TakeExpired(DateTimeOffset now);
}

/// <inheritdoc />
public sealed class WhiteboardStore(ClassroomSettings? settings = null) : IWhiteboardStore
{
    /// <summary>Tổng số điểm tối đa mỗi phòng (chặn phình bộ nhớ/ảnh chụp: 5000 nét × 2000 điểm là quá lớn).</summary>
    public const int MaxTotalPoints = 200_000;

    /// <summary>Dự phòng cho vỏ JSON <c>{"version":1,"strokes":[...]}</c> của ảnh chụp.</summary>
    public const int SnapshotEnvelopeBytes = 64;

    private readonly ClassroomSettings _settings = settings ?? ClassroomSettings.Default;
    private readonly ConcurrentDictionary<Guid, Room> _rooms = new();
    private readonly ConcurrentDictionary<string, Guid> _connections = new(StringComparer.Ordinal);

    /// <summary>Tổng byte JSON tối đa của các nét trong một phòng (để ảnh chụp không vượt trần dung lượng).</summary>
    public int MaxBoardBytes => _settings.MaxSnapshotBytes - SnapshotEnvelopeBytes;

    public bool HasRoom(Guid sessionId) => _rooms.ContainsKey(sessionId);

    public bool IsPresent(Guid sessionId, Guid userId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return false;
        }

        lock (room.Gate)
        {
            return room.Participants.Values.Any(p => p.UserId == userId);
        }
    }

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
                if (current != sessionId)
                {
                    return new JoinRoomResult(JoinRoomStatus.InAnotherRoom, false);
                }

                var joinedRoom = _rooms.GetValueOrDefault(sessionId);
                var needsSeed = false;
                if (joinedRoom is not null)
                {
                    lock (joinedRoom.Gate)
                    {
                        needsSeed = !joinedRoom.Closed && joinedRoom.NeedsSeed;
                    }
                }

                return new JoinRoomResult(JoinRoomStatus.AlreadyJoined, false, needsSeed);
            }

            var room = _rooms.GetOrAdd(
                sessionId,
                id => new Room(id, joinUntil, initialStrokes, MaxBoardBytes)
            );
            lock (room.Gate)
            {
                if (room.Closed)
                {
                    // Phòng vừa bị gỡ song song: thử lại với phòng mới.
                    _rooms.TryRemove(new KeyValuePair<Guid, Room>(sessionId, room));
                    continue;
                }

                var ofUser = room.Participants.Values.Count(p => p.UserId == participant.UserId);
                if (ofUser >= _settings.MaxConnectionsPerUserInRoom)
                {
                    return new JoinRoomResult(JoinRoomStatus.TooManyConnections, false);
                }

                if (!_connections.TryAdd(connectionId, sessionId))
                {
                    continue;
                }

                room.Participants[connectionId] = participant;
                room.JoinOrder[connectionId] = ++room.JoinCounter;
                room.LastUserId = participant.UserId;
                if (ofUser == 0)
                {
                    // Đã quay lại: báo cáo "rời app" giữ từ lần trước không còn đúng.
                    room.Attendance.Remove(participant.UserId);
                }

                return new JoinRoomResult(JoinRoomStatus.Joined, ofUser == 0, room.NeedsSeed);
            }
        }
    }

    public bool Seed(Guid sessionId, IReadOnlyList<StrokeDto> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return false;
        }

        lock (room.Gate)
        {
            if (room.Closed || !room.NeedsSeed)
            {
                return false;
            }

            room.NeedsSeed = false;
            room.Prepend(strokes, MaxBoardBytes);
            return true;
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
        var bytes = WhiteboardLimits.StrokeBytes(stroke);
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
                    || room.TotalBytes + bytes > MaxBoardBytes
                )
                {
                    return AddStrokeStatus.Full;
                }

                room.Append(stroke, bytes);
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
                room.TotalBytes -= WhiteboardLimits.StrokeBytes(removed);
                room.Version++;
                return true;
            },
            false
        );

    public RoomSnapshot? Snapshot(string connectionId, Guid sessionId) =>
        WithMember(
            connectionId,
            sessionId,
            room => new RoomSnapshot([.. room.Strokes.Values], room.Version, room.SavedVersion),
            (RoomSnapshot?)null
        );

    public RoomSnapshot? Clear(string connectionId, Guid sessionId) =>
        WithMember(
            connectionId,
            sessionId,
            room =>
            {
                IReadOnlyList<StrokeDto> taken = [.. room.Strokes.Values];
                room.Strokes.Clear();
                room.TotalPoints = 0;
                room.TotalBytes = 0;
                room.NeedsSeed = false;
                room.Version++;
                return new RoomSnapshot(taken, room.Version, room.SavedVersion);
            },
            (RoomSnapshot?)null
        );

    public void Restore(Guid sessionId, IReadOnlyList<StrokeDto> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return;
        }

        lock (room.Gate)
        {
            if (room.Closed)
            {
                return;
            }

            // Không áp trần: các nét này vốn đã nằm trên bảng (chỉ có thể vượt trần một lần, tạm thời).
            room.Prepend(strokes, int.MaxValue);
            room.Version++;
        }
    }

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

    public string? MediaConnection(
        Guid sessionId,
        Guid userId,
        string? excludingConnectionId = null
    )
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return null;
        }

        lock (room.Gate)
        {
            return room.Closed ? null : MediaOf(room, userId, excludingConnectionId);
        }
    }

    public IReadOnlyList<string> SignalRecipients(Guid sessionId, string fromConnectionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return [];
        }

        lock (room.Gate)
        {
            if (
                room.Closed
                || !room.Participants.TryGetValue(fromConnectionId, out var sender)
                || MediaOf(room, sender.UserId) != fromConnectionId
            )
            {
                return [];
            }

            return
            [
                .. room
                    .Participants.Values.Select(p => p.UserId)
                    .Where(u => u != sender.UserId)
                    .Distinct()
                    .Select(u => MediaOf(room, u)!),
            ];
        }
    }

    public MediaRoute? MediaRouteOf(Guid sessionId, string connectionId) =>
        WithRoom(
            sessionId,
            room =>
                room.Participants.TryGetValue(connectionId, out var p)
                    ? RouteOf(room, p.UserId, connectionId)
                    : null
        );

    public MediaRoute? MediaRouteOfUser(Guid sessionId, Guid userId) =>
        WithRoom(
            sessionId,
            room => MediaOf(room, userId) is { } media ? RouteOf(room, userId, media) : null
        );

    private T? WithRoom<T>(Guid sessionId, Func<Room, T?> action)
        where T : class
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return null;
        }

        lock (room.Gate)
        {
            return room.Closed ? null : action(room);
        }
    }

    private static MediaRoute? RouteOf(Room room, Guid userId, string connectionId) =>
        MediaOf(room, userId) != connectionId ? null : RouteFor(room, userId, connectionId);

    private static MediaRoute RouteFor(Room room, Guid userId, string connectionId)
    {
        var others = room
            .Participants.Values.Select(p => p.UserId)
            .Where(u => u != userId)
            .Distinct()
            .ToList();
        return new MediaRoute(
            connectionId,
            [.. others.Select(u => MediaOf(room, u)!)],
            MediaOf(room, userId, connectionId),
            others
        );
    }

    public IReadOnlyList<string> SignalRecipientsTo(
        Guid sessionId,
        string fromConnectionId,
        Guid toUserId
    )
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return [];
        }

        lock (room.Gate)
        {
            if (
                room.Closed
                || !room.Participants.TryGetValue(fromConnectionId, out var sender)
                || sender.UserId == toUserId
                || MediaOf(room, sender.UserId) != fromConnectionId
            )
            {
                return [];
            }

            return MediaOf(room, toUserId) is { } target ? [target] : [];
        }
    }

    /// <summary>Kết nối vào gần nhất của <paramref name="userId"/> (gọi trong khoá phòng).</summary>
    private static string? MediaOf(Room room, Guid? userId, string? excluding = null) =>
        userId is not { } id
            ? null
            : room
                .Participants.Where(p => p.Value.UserId == id && p.Key != excluding)
                .OrderByDescending(p => room.JoinOrder.GetValueOrDefault(p.Key))
                .Select(p => p.Key)
                .FirstOrDefault();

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
            var wasMedia =
                MediaOf(room, room.Participants.GetValueOrDefault(connectionId)?.UserId)
                == connectionId;
            if (!room.Participants.Remove(connectionId, out var participant))
            {
                return null;
            }

            room.JoinOrder.Remove(connectionId);

            var membership = new ClassroomMembership(sessionId, participant.UserId, room.JoinUntil);
            var stillPresent = room.Participants.Values.Any(p => p.UserId == participant.UserId);
            // App ở nền quá 30 giây thì tự ngắt kết nối: vẫn giữ báo cáo "rời app" để gia sư còn thấy cảnh báo.
            if (
                !stillPresent
                && !(
                    room.Attendance.TryGetValue(participant.UserId, out var last)
                    && last.Report.LeftApp
                )
            )
            {
                room.Attendance.Remove(participant.UserId);
            }

            var empty = room.Participants.Count == 0;
            var unsaved =
                empty && room.Version != room.SavedVersion
                    ? (IReadOnlyList<StrokeDto>)[.. room.Strokes.Values]
                    : null;
            return new LeaveRoomResult(
                membership,
                stillPresent,
                empty,
                unsaved,
                room.Version,
                wasMedia && stillPresent ? participant : null
            );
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

    public void RememberTutor(Guid sessionId, Guid tutorUserId)
    {
        if (_rooms.TryGetValue(sessionId, out var room))
        {
            lock (room.Gate)
            {
                room.TutorUserId = tutorUserId;
            }
        }
    }

    public Guid? TutorOf(Guid sessionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return null;
        }

        lock (room.Gate)
        {
            return room.Closed ? null : room.TutorUserId;
        }
    }

    public long? SetBreakTimer(string connectionId, Guid sessionId, BreakTimerState? state) =>
        WithMember<long?>(
            connectionId,
            sessionId,
            room =>
            {
                room.BreakTimer = state;
                return ++room.BreakTimerRevision;
            },
            null
        );

    public bool SetLectureRecording(string connectionId, Guid sessionId, bool recording) =>
        WithMember(
            connectionId,
            sessionId,
            room =>
            {
                room.LectureRecording = recording;
                return true;
            },
            false
        );

    public bool LectureRecordingOf(Guid sessionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return false;
        }

        lock (room.Gate)
        {
            return !room.Closed && room.LectureRecording;
        }
    }

    public long BreakTimerRevisionOf(Guid sessionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return 0;
        }

        lock (room.Gate)
        {
            return room.BreakTimerRevision;
        }
    }

    public BreakTimerState? BreakTimerOf(Guid sessionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return null;
        }

        lock (room.Gate)
        {
            return room.Closed ? null : room.BreakTimer;
        }
    }

    public long? SetAttendanceWatch(
        string connectionId,
        Guid sessionId,
        AttendanceWatchState? state
    ) =>
        WithMember<long?>(
            connectionId,
            sessionId,
            room =>
            {
                room.AttendanceWatch = state;
                room.Attendance.Clear();
                return ++room.AttendanceRevision;
            },
            null
        );

    public bool ReportAttendance(
        string connectionId,
        Guid sessionId,
        StudentAttendanceState state
    ) =>
        WithMember(
            connectionId,
            sessionId,
            room =>
            {
                var userId = room.Participants[connectionId].UserId;
                if (room.AttendanceWatch is null || MediaOf(room, userId) != connectionId)
                {
                    return false;
                }

                room.Attendance[userId] = state;
                return true;
            },
            false
        );

    public (
        AttendanceWatchState? Watch,
        long Revision,
        IReadOnlyDictionary<Guid, StudentAttendanceState> Reports
    ) AttendanceOf(Guid sessionId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return (null, 0, new Dictionary<Guid, StudentAttendanceState>());
        }

        lock (room.Gate)
        {
            return (
                room.Closed ? null : room.AttendanceWatch,
                room.AttendanceRevision,
                new Dictionary<Guid, StudentAttendanceState>(room.Attendance)
            );
        }
    }

    public IReadOnlyList<string> ConnectionsOf(Guid sessionId, Guid userId)
    {
        if (!_rooms.TryGetValue(sessionId, out var room))
        {
            return [];
        }

        lock (room.Gate)
        {
            return [.. room.Participants.Where(p => p.Value.UserId == userId).Select(p => p.Key)];
        }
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
        public Room(
            Guid sessionId,
            DateTimeOffset joinUntil,
            IReadOnlyList<StrokeDto>? initial,
            int maxBytes
        )
        {
            SessionId = sessionId;
            JoinUntil = joinUntil;
            NeedsSeed = initial is null;
            if (initial is not null)
            {
                Prepend(initial, maxBytes);
            }
        }

        public Lock Gate { get; } = new();

        public Guid SessionId { get; }

        public DateTimeOffset JoinUntil { get; }

        public OrderedDictionary<string, StrokeDto> Strokes { get; } = new(StringComparer.Ordinal);

        public Dictionary<string, ClassroomParticipantDto> Participants { get; } =
            new(StringComparer.Ordinal);

        /// <summary>Thứ tự vào phòng của từng kết nối (tăng dần) — kết nối lớn nhất của một người giữ video.</summary>
        public Dictionary<string, long> JoinOrder { get; } = new(StringComparer.Ordinal);

        public long JoinCounter { get; set; }

        public Guid? TutorUserId { get; set; }

        public BreakTimerState? BreakTimer { get; set; }

        public long BreakTimerRevision { get; set; }

        public bool LectureRecording { get; set; }

        public AttendanceWatchState? AttendanceWatch { get; set; }

        public long AttendanceRevision { get; set; }

        /// <summary>Báo cáo treo máy gần nhất theo học viên; gỡ khi người đó rời hẳn phòng (trừ khi đang rời app).</summary>
        public Dictionary<Guid, StudentAttendanceState> Attendance { get; } = [];

        public int TotalPoints { get; set; }

        public long TotalBytes { get; set; }

        /// <summary>Tăng sau mỗi thay đổi; bằng <see cref="SavedVersion"/> ⇒ không có gì chưa lưu.</summary>
        public long Version { get; set; }

        public long SavedVersion { get; set; }

        public Guid LastUserId { get; set; }

        public bool Closed { get; set; }

        /// <summary>Phòng tạo ra mà chưa nạp ảnh chụp mới nhất.</summary>
        public bool NeedsSeed { get; set; }

        public void Append(StrokeDto stroke, int bytes)
        {
            Strokes.Add(stroke.Id, stroke);
            TotalPoints += stroke.Points.Count;
            TotalBytes += bytes;
        }

        /// <summary>Chèn <paramref name="strokes"/> lên trước các nét hiện có (bỏ trùng id), dừng khi chạm trần.</summary>
        public void Prepend(IReadOnlyList<StrokeDto> strokes, int maxBytes)
        {
            var existing = Strokes.ToList();
            var existingIds = new HashSet<string>(Strokes.Keys, StringComparer.Ordinal);
            Strokes.Clear();
            TotalPoints = 0;
            TotalBytes = 0;
            var limited = maxBytes != int.MaxValue;
            foreach (
                var stroke in strokes
                    .Where(s => !existingIds.Contains(s.Id))
                    .DistinctBy(s => s.Id, StringComparer.Ordinal)
            )
            {
                var bytes = WhiteboardLimits.StrokeBytes(stroke);
                if (
                    limited
                    && (
                        Strokes.Count >= WhiteboardSnapshot.MaxStrokes
                        || TotalPoints + stroke.Points.Count > MaxTotalPoints
                        || TotalBytes + bytes > maxBytes
                    )
                )
                {
                    break;
                }

                Append(stroke, bytes);
            }

            foreach (var (_, stroke) in existing)
            {
                Append(stroke, WhiteboardLimits.StrokeBytes(stroke));
            }
        }
    }
}
