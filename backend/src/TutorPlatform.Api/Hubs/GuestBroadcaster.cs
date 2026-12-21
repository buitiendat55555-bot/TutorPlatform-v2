using Microsoft.AspNetCore.SignalR;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.Api.Hubs;

/// <summary>
/// Đợt 18: gửi sự kiện lớp tới khách của lời mời CÒN HIỆU LỰC (nhóm theo mã mời,
/// <see cref="IGuestInviteStore.GuestGroup"/>). Lời mời đã thu hồi, hết hạn hoặc bị tạo lại ⇒ khách cũ không còn trong
/// nhóm được gửi, nên không nhận câu hỏi kiểm tra nhanh, hỏi đáp, bình chọn hay bảng xếp hạng nữa (trước đây nhóm theo
/// buổi nên khách bị mời ra vẫn nhận nếu không tự ngắt kết nối).
/// </summary>
public sealed class GuestBroadcaster(
    IHubContext<GuestClassroomHub, IGuestClassroomHubClient> hub,
    IGuestInviteStore store,
    TimeProvider time
)
{
    /// <summary>Client của nhóm khách hiện hành; không có lời mời còn hạn ⇒ <c>null</c>.</summary>
    public IGuestClassroomHubClient? For(Guid sessionId) =>
        store.GuestGroup(sessionId, time.GetUtcNow()) is { } group
            ? hub.Clients.Group(group)
            : null;

    public Task QnaChanged(QnaDto qna) =>
        For(qna.SessionId)?.GuestQnaChanged(qna) ?? Task.CompletedTask;

    public Task PollChanged(PollDto poll) =>
        For(poll.SessionId)?.GuestPollChanged(poll) ?? Task.CompletedTask;

    public Task ScoresChanged(LiveQuizScoresDto scores) =>
        For(scores.SessionId)?.GuestLiveQuizScoresChanged(GuestLeaderboard.ForGuests(scores))
        ?? Task.CompletedTask;

    public Task LiveQuizEnded(Guid sessionId, LiveQuizEndedDto ended) =>
        For(sessionId)?.GuestLiveQuizEnded(ended) ?? Task.CompletedTask;
}
