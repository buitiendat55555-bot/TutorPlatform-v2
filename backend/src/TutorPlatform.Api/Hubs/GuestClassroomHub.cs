using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Api.Hubs;

/// <summary>Client của <see cref="GuestClassroomHub"/>.</summary>
public interface IGuestClassroomHubClient
{
    /// <summary>Kiểm tra nhanh bắt đầu (câu hỏi không kèm đáp án).</summary>
    Task GuestLiveQuizStarted(LiveQuizDto quiz);

    /// <summary>Bảng xếp hạng sau mỗi câu trả lời (của học viên hoặc khách).</summary>
    Task GuestLiveQuizScoresChanged(LiveQuizScoresDto scores);

    /// <summary>Gia sư dừng kiểm tra nhanh sớm.</summary>
    Task GuestLiveQuizEnded(LiveQuizEndedDto ended);

    /// <summary>Gia sư thu hồi lời mời ⇒ khách bị mời ra.</summary>
    Task GuestSessionEnded(GuestSessionEndedDto ended);

    /// <summary>Hỏi đáp thay đổi (Đợt 17).</summary>
    Task GuestQnaChanged(QnaDto qna);

    /// <summary>Bình chọn nhanh thay đổi (Đợt 17).</summary>
    Task GuestPollChanged(PollDto poll);
}

/// <summary>
/// Hub KHÁCH (<c>/hubs/classroom-guest?guest=&lt;token&gt;</c>, Đợt 16): không dùng JWT — token khách (từ
/// <c>POST /api/classroom/guest/join</c>) được kiểm ở MỌI lời gọi (hết hạn/thu hồi là chặn ngay). Khách chỉ có:
/// <see cref="Join"/>, <see cref="GetLiveQuiz"/>, <see cref="SendReaction"/>, <see cref="AnswerLiveQuiz"/>,
/// <see cref="AskQuestion"/>, <see cref="LikeQuestion"/> (vé máy chiếu chỉ xem); không có bảng trắng, tín hiệu WebRTC hay sự kiện nào khác của phòng học.
/// </summary>
[AllowAnonymous]
public sealed class GuestClassroomHub(
    ISender sender,
    IHubContext<ClassroomHub, IClassroomHubClient> classroom,
    GuestBroadcaster guests,
    IGuestInviteStore store,
    TimeProvider time
) : Hub<IGuestClassroomHubClient>
{
    public const string Path = RealtimeHubPaths.ClassroomGuest;

    /// <summary>Tên tham số query chứa token khách.</summary>
    public const string TokenQuery = "guest";

    public override async Task OnConnectedAsync()
    {
        // Token sai/hết hạn ⇒ cắt kết nối ngay, không cho giữ kết nối rỗng.
        var room = await sender.Send(new GetGuestRoomQuery(Token()), Context.ConnectionAborted);
        if (!room.IsSuccess)
        {
            Context.Abort();
            return;
        }

        // Đợt 18: nhóm theo MÃ MỜI hiện hành — lời mời bị tạo lại/thu hồi/hết hạn thì nhóm này không còn được gửi tới.
        if (store.GuestGroup(room.Value.SessionId, time.GetUtcNow()) is not { } group)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
        await base.OnConnectedAsync();
    }

    /// <summary>Thông tin lớp + kiểm tra nhanh gần nhất (vào muộn/nối lại).</summary>
    public async Task<GuestRoomDto> Join() =>
        Unwrap(await sender.Send(new GetGuestRoomQuery(Token()), Context.ConnectionAborted));

    public async Task<LiveQuizDto?> GetLiveQuiz() =>
        Unwrap(
            await sender.Send(new GetGuestRoomQuery(Token()), Context.ConnectionAborted)
        ).LiveQuiz;

    /// <summary>Thả "Đã hiểu"/"Chậm lại"; gia sư và học viên trong phòng nhận <c>GuestReactionReceived</c>.</summary>
    public async Task SendReaction(string kind)
    {
        var reaction = Unwrap(
            await sender.Send(new GuestReactionCommand(Token(), kind), Context.ConnectionAborted)
        );
        await classroom
            .Clients.Group(RealtimeGroups.ClassroomSession(reaction.SessionId))
            .GuestReactionReceived(reaction);
    }

    /// <summary>Trả lời câu đang mở; cả phòng (học viên + khách) nhận bảng xếp hạng mới.</summary>
    public async Task<LiveQuizAnswerResultDto> AnswerLiveQuiz(
        Guid quizId,
        int questionIndex,
        int choice
    )
    {
        var outcome = Unwrap(
            await sender.Send(
                new GuestAnswerLiveQuizCommand(Token(), quizId, questionIndex, choice),
                Context.ConnectionAborted
            )
        );
        var scores = outcome.Scores!;
        await classroom
            .Clients.Group(RealtimeGroups.ClassroomSession(scores.SessionId))
            .LiveQuizScoresChanged(scores);
        await guests.ScoresChanged(scores);
        return outcome.Result!;
    }

    /// <summary>Đợt 17: gửi câu hỏi ẩn danh; cả phòng học + khách + máy chiếu nhận danh sách mới.</summary>
    public async Task<QnaDto> AskQuestion(string? text)
    {
        var qna = Unwrap(
            await sender.Send(new GuestAskQnaCommand(Token(), text), Context.ConnectionAborted)
        );
        await BroadcastQnaAsync(qna);
        return qna;
    }

    /// <summary>Thích/bỏ thích một câu hỏi.</summary>
    public async Task<QnaStateDto> LikeQuestion(Guid questionId, bool like)
    {
        var state = Unwrap(
            await sender.Send(
                new GuestLikeQnaCommand(Token(), questionId, like),
                Context.ConnectionAborted
            )
        );
        await BroadcastQnaAsync(state.Qna);
        return state;
    }

    /// <summary>Đợt 17: chọn một lựa chọn của bình chọn nhanh (đổi được khi còn mở).</summary>
    public async Task<PollStateDto> VotePoll(Guid pollId, int index)
    {
        var state = Unwrap(
            await sender.Send(
                new GuestVotePollCommand(Token(), pollId, index),
                Context.ConnectionAborted
            )
        );
        if (state.Poll is { } poll)
        {
            await classroom
                .Clients.Group(RealtimeGroups.ClassroomSession(poll.SessionId))
                .PollChanged(poll);
            await guests.PollChanged(poll);
        }

        return state;
    }

    private async Task BroadcastQnaAsync(QnaDto qna)
    {
        await classroom
            .Clients.Group(RealtimeGroups.ClassroomSession(qna.SessionId))
            .QnaChanged(qna);
        await guests.QnaChanged(qna);
    }

    private string? Token() => Context.GetHttpContext()?.Request.Query[TokenQuery].ToString();

    private static T Unwrap<T>(Result<T> result) =>
        result.IsSuccess ? result.Value : throw new HubException(result.Error.Code);
}
