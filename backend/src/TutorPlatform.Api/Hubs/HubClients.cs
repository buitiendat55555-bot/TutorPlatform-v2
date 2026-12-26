using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Notifications;
using TutorPlatform.Application.QuizBattle;

namespace TutorPlatform.Api.Hubs;

// Phương thức phía client của từng hub. Tên phải trùng RealtimeEventNames (có test kiểm); payload là DTO tuần tự hoá
// JSON — chat đã thắt kiểu DTO; thông báo, phòng học cũng vậy.

/// <summary>Client của <see cref="ChatHub"/>.</summary>
public interface IChatHubClient
{
    /// <summary><see cref="RealtimeEventNames.MessageReceived"/>.</summary>
    Task MessageReceived(MessageDto message);

    /// <summary><see cref="RealtimeEventNames.TypingChanged"/>.</summary>
    Task TypingChanged(TypingChangedDto typing);

    /// <summary><see cref="RealtimeEventNames.ConversationRead"/>.</summary>
    Task ConversationRead(ConversationReadDto read);
}

/// <summary>Client của <see cref="NotificationHub"/>.</summary>
public interface INotificationHubClient
{
    /// <summary><see cref="RealtimeEventNames.NotificationReceived"/>.</summary>
    Task NotificationReceived(NotificationDto notification);

    /// <summary><see cref="RealtimeEventNames.UnreadCountChanged"/>: số thông báo chưa đọc sau khi có thông báo mới/đánh dấu đã đọc.</summary>
    Task UnreadCountChanged(int count);
}

/// <summary>Client của <see cref="ClassroomHub"/>.</summary>
public interface IClassroomHubClient
{
    /// <summary><see cref="RealtimeEventNames.PeerJoined"/>: người kia vào phòng (kết nối đầu tiên của họ).</summary>
    Task PeerJoined(PeerJoinedDto peer);

    /// <summary><see cref="RealtimeEventNames.PeerLeft"/>: người kia rời phòng (không còn kết nối nào trong phòng).</summary>
    Task PeerLeft(PeerLeftDto peer);

    /// <summary><see cref="RealtimeEventNames.StrokeDrawn"/>: nét mới (không gửi lại kết nối đã vẽ).</summary>
    Task StrokeDrawn(StrokeDrawnDto stroke);

    /// <summary><see cref="RealtimeEventNames.StrokeUndone"/>.</summary>
    Task StrokeUndone(StrokeUndoneDto undo);

    /// <summary><see cref="RealtimeEventNames.BoardCleared"/>.</summary>
    Task BoardCleared(BoardClearedDto cleared);

    /// <summary><see cref="RealtimeEventNames.SignalReceived"/>: tín hiệu WebRTC từ đối phương.</summary>
    Task SignalReceived(SignalReceivedDto signal);

    /// <summary><see cref="RealtimeEventNames.BreakTimerChanged"/>: gia sư đặt/dừng đồng hồ giải lao (tới mọi kết nối trong phòng).</summary>
    Task BreakTimerChanged(BreakTimerDto timer);

    /// <summary><see cref="RealtimeEventNames.ReactionReceived"/>: cảm xúc nhanh (không gửi lại kết nối đã gửi).</summary>
    Task ReactionReceived(ReactionDto reaction);

    /// <summary><see cref="RealtimeEventNames.LectureRecordingChanged"/>: gia sư bật/tắt ghi lời giảng.</summary>
    Task LectureRecordingChanged(LectureRecordingDto recording);

    /// <summary><see cref="RealtimeEventNames.LectureSegmentAdded"/>: đoạn lời giảng vừa chép xong (phụ đề).</summary>
    Task LectureSegmentAdded(LectureSegmentDto segment);

    /// <summary><see cref="RealtimeEventNames.LiveQuizStarted"/>: gia sư bắt đầu kiểm tra nhanh (câu hỏi không kèm đáp án).</summary>
    Task LiveQuizStarted(LiveQuizDto quiz);

    /// <summary><see cref="RealtimeEventNames.LiveQuizScoresChanged"/>: bảng xếp hạng sau mỗi câu trả lời.</summary>
    Task LiveQuizScoresChanged(LiveQuizScoresDto scores);

    /// <summary><see cref="RealtimeEventNames.LiveQuizEnded"/>: gia sư dừng kiểm tra nhanh sớm.</summary>
    Task LiveQuizEnded(LiveQuizEndedDto ended);

    /// <summary><see cref="RealtimeEventNames.GuestReactionReceived"/>: khách (mã QR) thả cảm xúc (Đợt 16).</summary>
    Task GuestReactionReceived(GuestReactionDto reaction);

    /// <summary><see cref="RealtimeEventNames.QnaChanged"/>: danh sách hỏi đáp mới (Đợt 17).</summary>
    Task QnaChanged(QnaDto qna);

    /// <summary><see cref="RealtimeEventNames.PollChanged"/>: bình chọn nhanh mới/đổi số phiếu/đóng (Đợt 17).</summary>
    Task PollChanged(PollDto poll);

    /// <summary><see cref="RealtimeEventNames.AttendanceWatchChanged"/>: gia sư bật/đổi/tắt nhắc treo máy (tới mọi kết nối).</summary>
    Task AttendanceWatchChanged(AttendanceWatchDto watch);

    /// <summary><see cref="RealtimeEventNames.StudentAttendanceChanged"/>: báo cáo treo máy của một học viên (chỉ tới gia sư).</summary>
    Task StudentAttendanceChanged(StudentAttendanceDto student);
}

/// <summary>Client của <see cref="QuizBattleHub"/>.</summary>
public interface IQuizBattleHubClient
{
    /// <summary><see cref="RealtimeEventNames.OpponentJoined"/>: có người vào phòng bằng mã/ghép nhanh (gửi cho chủ phòng).</summary>
    Task OpponentJoined(OpponentJoinedDto opponent);

    /// <summary><see cref="RealtimeEventNames.PlayerPresenceChanged"/>: người chơi vào/mất kết nối phòng.</summary>
    Task PlayerPresenceChanged(PlayerPresenceDto presence);

    /// <summary><see cref="RealtimeEventNames.PlayerReady"/>.</summary>
    Task PlayerReady(PlayerReadyDto ready);

    /// <summary><see cref="RealtimeEventNames.MatchStarted"/>: cả hai sẵn sàng, câu đầu sau đếm ngược.</summary>
    Task MatchStarted(MatchStartedDto started);

    /// <summary><see cref="RealtimeEventNames.QuestionStarted"/>: câu hỏi (không kèm đáp án) và hạn trả lời.</summary>
    Task QuestionStarted(QuestionStartedDto question);

    /// <summary><see cref="RealtimeEventNames.OpponentAnswered"/>: đối thủ đã trả lời câu này (không lộ lựa chọn).</summary>
    Task OpponentAnswered(OpponentAnsweredDto answered);

    /// <summary><see cref="RealtimeEventNames.QuestionResult"/>: đáp án đúng, giải thích, điểm hai bên.</summary>
    Task QuestionResult(QuestionResultDto result);

    /// <summary><see cref="RealtimeEventNames.MatchFinished"/>: kết quả cuối (sau khi đã lưu CSDL).</summary>
    Task MatchFinished(MatchFinishedDto finished);
}
