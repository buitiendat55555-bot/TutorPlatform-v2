using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Api.Hubs;

/// <summary>
/// Phòng học (<c>/hubs/classroom</c>, R8–R10): bảng trắng cộng tác + signaling WebRTC 1-1. Hub chỉ là cổng vào — kiểm quyền,
/// cửa sổ giờ, kiểm hợp lệ, tần suất nằm ở handler. Phòng của kết nối xác định bằng <see cref="HubCallerContext.ConnectionId"/>
/// (server cấp), <c>sessionId</c> client gửi chỉ phải khớp phòng kết nối đã <see cref="JoinSession"/>. Lỗi ⇒
/// <see cref="HubException"/> chỉ mang mã (<c>classroom.*</c>, <c>validation_failed</c>). Hợp đồng: <c>docs/realtime-contract.md</c>.
/// </summary>
[Authorize]
public sealed class ClassroomHub(
    IPresenceTracker presence,
    ISender sender,
    CurrentUser currentUser,
    GuestBroadcaster guests
) : PresenceHub<IClassroomHubClient>(presence, RealtimeHub.Classroom)
{
    public const string Path = RealtimeHubPaths.Classroom;

    /// <summary>
    /// Vào phòng buổi học; trả trạng thái bảng trắng + người trong phòng. Người kia nhận <c>PeerJoined</c>. Sự kiện nét vẽ
    /// tới ngay sau khi vào có thể trùng nét trong trạng thái trả về — client bỏ trùng theo <c>stroke.id</c>.
    /// </summary>
    public async Task<ClassroomJoinedDto> JoinSession(Guid sessionId)
    {
        BindCaller();
        var joined = Unwrap(
            await sender.Send(
                new JoinClassroomCommand(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
        var group = RealtimeGroups.ClassroomSession(sessionId);
        // Chỉ thêm vào group SAU khi handler đã kiểm quyền.
        await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
        if (joined.PeerJoined is { } peer)
        {
            await Clients.OthersInGroup(group).PeerJoined(peer);
        }
        else if (joined.Handoff is { } handoff)
        {
            await HandOffMediaAsync(handoff);
        }

        return Unwrap(
            await sender.Send(
                new GetClassroomStateQuery(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
    }

    /// <summary>Rời phòng; người kia nhận <c>PeerLeft</c> khi mình không còn kết nối nào trong phòng.</summary>
    public async Task LeaveSession(Guid sessionId)
    {
        BindCaller();
        var left = Unwrap(
            await sender.Send(
                new LeaveClassroomCommand(Context.ConnectionId, sessionId),
                Context.ConnectionAborted
            )
        );
        await AfterLeaveAsync(left, removeFromGroup: true);
    }

    /// <summary>Vẽ một nét; các kết nối khác trong phòng nhận <c>StrokeDrawn</c>.</summary>
    public async Task DrawStroke(Guid sessionId, StrokeDto stroke)
    {
        BindCaller();
        var drawn = Unwrap(
            await sender.Send(
                new DrawStrokeCommand(sessionId, Context.ConnectionId, stroke),
                Context.ConnectionAborted
            )
        );
        await Clients.OthersInGroup(RealtimeGroups.ClassroomSession(sessionId)).StrokeDrawn(drawn);
    }

    /// <summary>Gỡ một nét; các kết nối khác nhận <c>StrokeUndone</c>.</summary>
    public async Task UndoStroke(Guid sessionId, string strokeId)
    {
        BindCaller();
        var undone = Unwrap(
            await sender.Send(
                new UndoStrokeCommand(sessionId, Context.ConnectionId, strokeId),
                Context.ConnectionAborted
            )
        );
        await Clients
            .OthersInGroup(RealtimeGroups.ClassroomSession(sessionId))
            .StrokeUndone(undone);
    }

    /// <summary>Lưu ảnh chụp rồi xoá bảng; các kết nối khác nhận <c>BoardCleared</c>.</summary>
    public async Task ClearBoard(Guid sessionId)
    {
        BindCaller();
        var cleared = Unwrap(
            await sender.Send(
                new ClearBoardCommand(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
        await Clients
            .OthersInGroup(RealtimeGroups.ClassroomSession(sessionId))
            .BoardCleared(cleared);
    }

    /// <summary>Lưu ảnh chụp bảng trắng hiện tại vào CSDL.</summary>
    public async Task<WhiteboardSnapshotDto> SaveSnapshot(Guid sessionId)
    {
        BindCaller();
        return Unwrap(
            await sender.Send(
                new SaveWhiteboardSnapshotCommand(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
    }

    /// <summary>Chuyển tín hiệu WebRTC tới các kết nối của đối phương trong phòng (<c>SignalReceived</c>).</summary>
    public async Task SendSignal(Guid sessionId, SignalRequest signal)
    {
        ArgumentNullException.ThrowIfNull(signal);
        BindCaller();
        var delivery = Unwrap(
            await sender.Send(
                new SendSignalCommand(
                    sessionId,
                    Context.ConnectionId,
                    signal.Type,
                    signal.Payload,
                    signal.ToUserId
                ),
                Context.ConnectionAborted
            )
        );
        if (delivery.RecipientConnectionIds.Count > 0)
        {
            await Clients.Clients(delivery.RecipientConnectionIds).SignalReceived(delivery.Signal);
        }
    }

    /// <summary>Gia sư đặt đồng hồ giải lao (chu kỳ học/nghỉ); mọi kết nối trong phòng (kể cả người gọi) nhận <c>BreakTimerChanged</c>.</summary>
    public async Task<BreakTimerDto> SetBreakTimer(Guid sessionId, BreakTimerRequest request)
    {
        BindCaller();
        // Thiếu tham số không được hiểu nhầm thành "dừng đồng hồ" (lệnh dùng Request = null để dừng).
        if (request is null)
        {
            throw new HubException("validation_failed");
        }

        var timer = Unwrap(
            await sender.Send(
                new SetBreakTimerCommand(sessionId, Context.ConnectionId, request),
                Context.ConnectionAborted
            )
        );
        await Clients.Group(RealtimeGroups.ClassroomSession(sessionId)).BreakTimerChanged(timer);
        return timer;
    }

    /// <summary>Gia sư dừng đồng hồ giải lao; mọi kết nối nhận <c>BreakTimerChanged</c> với <c>running = false</c>.</summary>
    public async Task<BreakTimerDto> StopBreakTimer(Guid sessionId)
    {
        BindCaller();
        var timer = Unwrap(
            await sender.Send(
                new SetBreakTimerCommand(sessionId, Context.ConnectionId, null),
                Context.ConnectionAborted
            )
        );
        await Clients.Group(RealtimeGroups.ClassroomSession(sessionId)).BreakTimerChanged(timer);
        return timer;
    }

    /// <summary>Thả cảm xúc nhanh (<c>understood|slow_down|raise_hand|lower_hand</c>); các kết nối khác nhận <c>ReactionReceived</c>.</summary>
    public async Task SendReaction(Guid sessionId, string kind)
    {
        BindCaller();
        var reaction = Unwrap(
            await sender.Send(
                new SendReactionCommand(sessionId, Context.ConnectionId, kind),
                Context.ConnectionAborted
            )
        );
        await Clients
            .OthersInGroup(RealtimeGroups.ClassroomSession(sessionId))
            .ReactionReceived(reaction);
    }

    /// <summary>
    /// Lớp nhóm: gia sư hạ tay một học viên (<c>ReactionReceived</c> kind <c>lower_hand</c>, <c>targetUserId</c> = học
    /// viên). Học viên gọi ⇒ <c>classroom.reaction_not_allowed</c>.
    /// </summary>
    public async Task LowerHandOf(Guid sessionId, Guid studentId)
    {
        BindCaller();
        var reaction = Unwrap(
            await sender.Send(
                new SendReactionCommand(
                    sessionId,
                    Context.ConnectionId,
                    ClassroomReactionKinds.LowerHand,
                    studentId
                ),
                Context.ConnectionAborted
            )
        );
        await Clients
            .OthersInGroup(RealtimeGroups.ClassroomSession(sessionId))
            .ReactionReceived(reaction);
    }

    /// <summary>Gia sư bật/tắt ghi lời giảng; mọi kết nối trong phòng nhận <c>LectureRecordingChanged</c>.</summary>
    public async Task<LectureRecordingDto> SetLectureRecording(Guid sessionId, bool recording)
    {
        BindCaller();
        var state = Unwrap(
            await sender.Send(
                new SetLectureRecordingCommand(sessionId, Context.ConnectionId, recording),
                Context.ConnectionAborted
            )
        );
        await Clients
            .Group(RealtimeGroups.ClassroomSession(sessionId))
            .LectureRecordingChanged(state);
        return state;
    }

    /// <summary>
    /// Học viên trả lời câu đang mở của kiểm tra nhanh (bắt đầu qua REST <c>POST .../live-quiz</c>); trả kết quả cho người gọi,
    /// mọi kết nối trong phòng nhận <c>LiveQuizScoresChanged</c>.
    /// </summary>
    public async Task<LiveQuizAnswerResultDto> AnswerLiveQuiz(
        Guid sessionId,
        Guid quizId,
        int questionIndex,
        int choice
    )
    {
        BindCaller();
        var outcome = Unwrap(
            await sender.Send(
                new AnswerLiveQuizCommand(
                    sessionId,
                    Context.ConnectionId,
                    quizId,
                    questionIndex,
                    choice
                ),
                Context.ConnectionAborted
            )
        );
        await Clients
            .Group(RealtimeGroups.ClassroomSession(sessionId))
            .LiveQuizScoresChanged(outcome.Scores!);
        // Đợt 16: khách xem lớp cũng thấy bảng xếp hạng trực tiếp.
        await guests.ScoresChanged(outcome.Scores!);
        return outcome.Result!;
    }

    /// <summary>Trạng thái kiểm tra nhanh gần nhất của phòng (đáp án chỉ lộ cho câu đã đóng); không có ⇒ <c>null</c>.</summary>
    public async Task<LiveQuizDto?> GetLiveQuiz(Guid sessionId)
    {
        BindCaller();
        return Unwrap(
            await sender.Send(
                new GetLiveQuizQuery(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
    }

    /// <summary>Đợt 17: học viên gửi câu hỏi ẩn danh; phòng + khách + máy chiếu nhận danh sách mới.</summary>
    public async Task<QnaDto> AskQuestion(Guid sessionId, string? text)
    {
        BindCaller();
        var qna = Unwrap(
            await sender.Send(
                new AskQnaCommand(sessionId, Context.ConnectionId, text),
                Context.ConnectionAborted
            )
        );
        await BroadcastQnaAsync(qna);
        return qna;
    }

    /// <summary>Thích/bỏ thích câu hỏi (trả kèm các câu mình đã thích).</summary>
    public async Task<QnaStateDto> LikeQuestion(Guid sessionId, Guid questionId, bool like)
    {
        BindCaller();
        var state = Unwrap(
            await sender.Send(
                new LikeQnaCommand(sessionId, Context.ConnectionId, questionId, like),
                Context.ConnectionAborted
            )
        );
        await BroadcastQnaAsync(state.Qna);
        return state;
    }

    /// <summary>Gia sư: <c>answered|unanswered|hidden</c>.</summary>
    public async Task<QnaDto> ModerateQuestion(Guid sessionId, Guid questionId, string action)
    {
        BindCaller();
        var qna = Unwrap(
            await sender.Send(
                new ModerateQnaCommand(sessionId, Context.ConnectionId, questionId, action),
                Context.ConnectionAborted
            )
        );
        await BroadcastQnaAsync(qna);
        return qna;
    }

    /// <summary>Danh sách hỏi đáp + câu mình đã thích (vào muộn/nối lại).</summary>
    public async Task<QnaStateDto> GetQna(Guid sessionId)
    {
        BindCaller();
        return Unwrap(
            await sender.Send(
                new GetQnaQuery(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
    }

    /// <summary>Đợt 17: gia sư mở bình chọn nhanh 2–4 lựa chọn (thay bình chọn đang có).</summary>
    public Task<PollStateDto> StartPoll(Guid sessionId, string? question, string?[]? options) =>
        PollAsync(new StartPollCommand(sessionId, Context.ConnectionId, question, options));

    /// <summary>Học viên chọn/đổi lựa chọn.</summary>
    public Task<PollStateDto> VotePoll(Guid sessionId, Guid pollId, int index) =>
        PollAsync(new VotePollCommand(sessionId, Context.ConnectionId, pollId, index));

    /// <summary>Gia sư đóng bình chọn (giữ kết quả trên màn).</summary>
    public Task<PollStateDto> ClosePoll(Guid sessionId, Guid pollId) =>
        PollAsync(new ClosePollCommand(sessionId, Context.ConnectionId, pollId));

    /// <summary>Bình chọn hiện hành + lựa chọn của mình (vào muộn/nối lại).</summary>
    public async Task<PollStateDto> GetPoll(Guid sessionId)
    {
        BindCaller();
        return Unwrap(
            await sender.Send(
                new GetPollQuery(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
    }

    /// <summary>Gia sư bật/đổi/tắt nhắc treo máy; mọi kết nối trong phòng nhận <c>AttendanceWatchChanged</c>.</summary>
    public async Task<AttendanceWatchDto> SetAttendanceWatch(
        Guid sessionId,
        AttendanceWatchRequest request
    )
    {
        BindCaller();
        // Thiếu tham số không được hiểu nhầm thành "tắt" (tắt = cả hai ngưỡng null).
        if (request is null)
        {
            throw new HubException("validation_failed");
        }

        var watch = Unwrap(
            await sender.Send(
                new SetAttendanceWatchCommand(sessionId, Context.ConnectionId, request),
                Context.ConnectionAborted
            )
        );
        await Clients
            .Group(RealtimeGroups.ClassroomSession(sessionId))
            .AttendanceWatchChanged(watch);
        return watch;
    }

    /// <summary>Học viên báo trạng thái của mình; chỉ các kết nối của gia sư nhận <c>StudentAttendanceChanged</c>.</summary>
    public async Task ReportAttendance(Guid sessionId, AttendanceReport report)
    {
        BindCaller();
        if (report is null)
        {
            throw new HubException("validation_failed");
        }

        var delivery = Unwrap(
            await sender.Send(
                new ReportAttendanceCommand(sessionId, Context.ConnectionId, report),
                Context.ConnectionAborted
            )
        );
        if (delivery is { Student: { } student, TutorConnectionIds.Count: > 0 })
        {
            await Clients.Clients(delivery.TutorConnectionIds).StudentAttendanceChanged(student);
        }
    }

    /// <summary>Ngưỡng nhắc treo máy hiện hành; gia sư nhận thêm báo cáo gần nhất của từng học viên.</summary>
    public async Task<AttendanceStateDto> GetAttendance(Guid sessionId)
    {
        BindCaller();
        return Unwrap(
            await sender.Send(
                new GetAttendanceQuery(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
    }

    private async Task<PollStateDto> PollAsync(ICommand<Result<PollStateDto>> command)
    {
        BindCaller();
        var state = Unwrap(await sender.Send(command, Context.ConnectionAborted));
        if (state.Poll is { } poll)
        {
            await Clients.Group(RealtimeGroups.ClassroomSession(poll.SessionId)).PollChanged(poll);
            await guests.PollChanged(poll);
        }

        return state;
    }

    private async Task BroadcastQnaAsync(QnaDto qna)
    {
        await Clients.Group(RealtimeGroups.ClassroomSession(qna.SessionId)).QnaChanged(qna);
        await guests.QnaChanged(qna);
    }

    /// <summary>Gia sư dừng kiểm tra nhanh sớm; mọi kết nối nhận <c>LiveQuizEnded</c>.</summary>
    public async Task<LiveQuizEndedDto> StopLiveQuiz(Guid sessionId)
    {
        BindCaller();
        var ended = Unwrap(
            await sender.Send(
                new StopLiveQuizCommand(sessionId, Context.ConnectionId),
                Context.ConnectionAborted
            )
        );
        await Clients.Group(RealtimeGroups.ClassroomSession(sessionId)).LiveQuizEnded(ended);
        await guests.LiveQuizEnded(sessionId, ended);
        return ended;
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        try
        {
            // Không dùng Context.ConnectionAborted (đã huỷ khi ngắt); vẫn lưu ảnh chụp nếu là người cuối rời.
            var left = await sender.Send(
                new LeaveClassroomCommand(Context.ConnectionId),
                CancellationToken.None
            );
            if (left.IsSuccess)
            {
                await AfterLeaveAsync(left.Value, removeFromGroup: false);
            }
        }
        finally
        {
            // Lỗi khi rời phòng/gửi PeerLeft không được làm presence giữ kết nối "ma".
            await base.OnDisconnectedAsync(exception);
        }
    }

    private async Task AfterLeaveAsync(LeaveClassroomResult left, bool removeFromGroup)
    {
        if (left.SessionId is not { } sessionId)
        {
            return;
        }

        var group = RealtimeGroups.ClassroomSession(sessionId);
        if (removeFromGroup)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group);
        }

        if (left.PeerLeft is { } peer)
        {
            await Clients.OthersInGroup(group).PeerLeft(peer);
        }
        else if (left.MediaMoved is { } moved)
        {
            await HandOffMediaAsync(moved);
        }
    }

    /// <summary>
    /// Video chuyển sang kết nối khác của cùng một người (xem <see cref="MediaHandoff"/>): đối phương bỏ phiên WebRTC cũ (nhận
    /// <c>hangup</c>), thiết bị bị thay đóng phiên của nó; khi cần, đối phương nhận <c>PeerJoined</c> để chủ động gọi lại.
    /// </summary>
    private async Task HandOffMediaAsync(MediaHandoff handoff)
    {
        var peer = handoff.Peer;
        if (handoff.CounterpartConnectionIds.Count > 0)
        {
            await Clients
                .Clients(handoff.CounterpartConnectionIds)
                .SignalReceived(
                    new SignalReceivedDto(
                        peer.SessionId,
                        peer.UserId,
                        "hangup",
                        HandoffReason("moved")
                    )
                );
        }

        if (handoff is { DisplacedConnectionId: { } displaced, DisplacedPeerIds: { } peers })
        {
            // Thiết bị cũ đóng phiên WebRTC với từng người trong phòng (lớp nhóm: mỗi người một phiên mesh) — bảng trắng
            // vẫn dùng được.
            foreach (var counterpart in peers)
            {
                await Clients
                    .Client(displaced)
                    .SignalReceived(
                        new SignalReceivedDto(
                            peer.SessionId,
                            counterpart,
                            "hangup",
                            HandoffReason("displaced")
                        )
                    );
            }
        }

        if (handoff.AnnounceRejoin && handoff.CounterpartConnectionIds.Count > 0)
        {
            await Clients.Clients(handoff.CounterpartConnectionIds).PeerJoined(peer);
        }
    }

    /// <summary>
    /// Lý do của <c>hangup</c> tổng hợp khi đổi thiết bị giữ video: <c>displaced</c> (máy này bị thiết bị khác của chính mình thay
    /// ⇒ hiện "Video đang mở ở thiết bị khác"), <c>moved</c> (đối phương đổi thiết bị ⇒ chờ offer mới, không báo gì).
    /// </summary>
    private static System.Text.Json.JsonElement HandoffReason(string reason) =>
        System.Text.Json.JsonSerializer.SerializeToElement(new { reason });

    private void BindCaller() =>
        currentUser.UsePrincipal(Context.User ?? throw new HubException("unauthorized"));

    private static T Unwrap<T>(Result<T> result) =>
        result.IsSuccess ? result.Value : throw new HubException(result.Error.Code);
}
