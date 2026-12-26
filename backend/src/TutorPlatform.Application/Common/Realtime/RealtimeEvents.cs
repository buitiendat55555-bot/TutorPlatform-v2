namespace TutorPlatform.Application.Common.Realtime;

/// <summary>Hub SignalR đích của một sự kiện (mỗi hub là một endpoint <c>/hubs/...</c> riêng).</summary>
public enum RealtimeHub
{
    Chat = 0,
    Notifications = 1,
    Classroom = 2,
    QuizBattle = 3,

    /// <summary>Hub khách vào lớp bằng mã QR (Đợt 16).</summary>
    ClassroomGuest = 4,
}

/// <summary>Sự kiện server → client: hub đích + tên phương thức phía client.</summary>
public sealed record RealtimeEvent(RealtimeHub Hub, string Name);

/// <summary>
/// Tên phương thức phía client (hợp đồng với web/mobile — đổi tên là phá client). Interface client có kiểu của hub
/// (<c>IChatHubClient</c>...) phải có phương thức trùng tên (có test kiểm).
/// </summary>
public static class RealtimeEventNames
{
    // Chat (/hubs/chat)
    public const string MessageReceived = nameof(MessageReceived);
    public const string TypingChanged = nameof(TypingChanged);
    public const string ConversationRead = nameof(ConversationRead);

    // Thông báo (/hubs/notifications)
    public const string NotificationReceived = nameof(NotificationReceived);
    public const string UnreadCountChanged = nameof(UnreadCountChanged);

    // Phòng học (/hubs/classroom)
    public const string PeerJoined = nameof(PeerJoined);
    public const string PeerLeft = nameof(PeerLeft);
    public const string StrokeDrawn = nameof(StrokeDrawn);
    public const string StrokeUndone = nameof(StrokeUndone);
    public const string BoardCleared = nameof(BoardCleared);
    public const string SignalReceived = nameof(SignalReceived);
    public const string BreakTimerChanged = nameof(BreakTimerChanged);
    public const string ReactionReceived = nameof(ReactionReceived);
    public const string LectureRecordingChanged = nameof(LectureRecordingChanged);
    public const string LectureSegmentAdded = nameof(LectureSegmentAdded);
    public const string LiveQuizStarted = nameof(LiveQuizStarted);
    public const string LiveQuizScoresChanged = nameof(LiveQuizScoresChanged);
    public const string LiveQuizEnded = nameof(LiveQuizEnded);
    public const string GuestReactionReceived = nameof(GuestReactionReceived);
    public const string QnaChanged = nameof(QnaChanged);
    public const string PollChanged = nameof(PollChanged);
    public const string AttendanceWatchChanged = nameof(AttendanceWatchChanged);
    public const string StudentAttendanceChanged = nameof(StudentAttendanceChanged);

    // Hub khách (Đợt 16): tên riêng để mỗi tên sự kiện thuộc đúng một hub.
    public const string GuestLiveQuizStarted = nameof(GuestLiveQuizStarted);
    public const string GuestLiveQuizScoresChanged = nameof(GuestLiveQuizScoresChanged);
    public const string GuestLiveQuizEnded = nameof(GuestLiveQuizEnded);
    public const string GuestSessionEnded = nameof(GuestSessionEnded);
    public const string GuestQnaChanged = nameof(GuestQnaChanged);
    public const string GuestPollChanged = nameof(GuestPollChanged);

    // Quiz Battle (/hubs/quiz-battle)
    public const string OpponentJoined = nameof(OpponentJoined);
    public const string PlayerPresenceChanged = nameof(PlayerPresenceChanged);
    public const string PlayerReady = nameof(PlayerReady);
    public const string MatchStarted = nameof(MatchStarted);
    public const string QuestionStarted = nameof(QuestionStarted);
    public const string OpponentAnswered = nameof(OpponentAnswered);
    public const string QuestionResult = nameof(QuestionResult);
    public const string MatchFinished = nameof(MatchFinished);
}

/// <summary>Các sự kiện dùng với <see cref="IRealtimePublisher"/>.</summary>
public static class RealtimeEvents
{
    public static readonly RealtimeEvent MessageReceived = new(
        RealtimeHub.Chat,
        RealtimeEventNames.MessageReceived
    );

    public static readonly RealtimeEvent TypingChanged = new(
        RealtimeHub.Chat,
        RealtimeEventNames.TypingChanged
    );

    public static readonly RealtimeEvent ConversationRead = new(
        RealtimeHub.Chat,
        RealtimeEventNames.ConversationRead
    );

    public static readonly RealtimeEvent NotificationReceived = new(
        RealtimeHub.Notifications,
        RealtimeEventNames.NotificationReceived
    );

    public static readonly RealtimeEvent UnreadCountChanged = new(
        RealtimeHub.Notifications,
        RealtimeEventNames.UnreadCountChanged
    );

    public static readonly RealtimeEvent PeerJoined = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.PeerJoined
    );

    public static readonly RealtimeEvent PeerLeft = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.PeerLeft
    );

    public static readonly RealtimeEvent StrokeDrawn = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.StrokeDrawn
    );

    public static readonly RealtimeEvent StrokeUndone = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.StrokeUndone
    );

    public static readonly RealtimeEvent BoardCleared = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.BoardCleared
    );

    public static readonly RealtimeEvent SignalReceived = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.SignalReceived
    );

    public static readonly RealtimeEvent BreakTimerChanged = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.BreakTimerChanged
    );

    public static readonly RealtimeEvent ReactionReceived = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.ReactionReceived
    );

    public static readonly RealtimeEvent LectureRecordingChanged = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.LectureRecordingChanged
    );

    public static readonly RealtimeEvent LectureSegmentAdded = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.LectureSegmentAdded
    );

    public static readonly RealtimeEvent LiveQuizStarted = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.LiveQuizStarted
    );

    public static readonly RealtimeEvent LiveQuizScoresChanged = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.LiveQuizScoresChanged
    );

    public static readonly RealtimeEvent LiveQuizEnded = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.LiveQuizEnded
    );

    /// <summary>Khách (mã QR) thả cảm xúc — tới cả phòng học.</summary>
    public static readonly RealtimeEvent GuestReactionReceived = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.GuestReactionReceived
    );

    /// <summary>Kiểm tra nhanh bắt đầu — bản gửi khách (group khách của buổi, câu hỏi không kèm đáp án).</summary>
    public static readonly RealtimeEvent GuestLiveQuizStarted = new(
        RealtimeHub.ClassroomGuest,
        RealtimeEventNames.GuestLiveQuizStarted
    );

    public static readonly RealtimeEvent GuestLiveQuizScoresChanged = new(
        RealtimeHub.ClassroomGuest,
        RealtimeEventNames.GuestLiveQuizScoresChanged
    );

    public static readonly RealtimeEvent GuestLiveQuizEnded = new(
        RealtimeHub.ClassroomGuest,
        RealtimeEventNames.GuestLiveQuizEnded
    );

    /// <summary>Gia sư thu hồi lời mời ⇒ khách bị mời ra.</summary>
    public static readonly RealtimeEvent GuestSessionEnded = new(
        RealtimeHub.ClassroomGuest,
        RealtimeEventNames.GuestSessionEnded
    );

    /// <summary>Hỏi đáp thay đổi (Đợt 17) — tới phòng học.</summary>
    public static readonly RealtimeEvent QnaChanged = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.QnaChanged
    );

    /// <summary>Hỏi đáp thay đổi — tới khách và máy chiếu.</summary>
    public static readonly RealtimeEvent GuestQnaChanged = new(
        RealtimeHub.ClassroomGuest,
        RealtimeEventNames.GuestQnaChanged
    );

    /// <summary>Bình chọn nhanh thay đổi (Đợt 17) — tới phòng học.</summary>
    public static readonly RealtimeEvent PollChanged = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.PollChanged
    );

    /// <summary>Gia sư đổi ngưỡng nhắc treo máy — tới phòng học.</summary>
    public static readonly RealtimeEvent AttendanceWatchChanged = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.AttendanceWatchChanged
    );

    /// <summary>Trạng thái treo máy của một học viên — chỉ tới gia sư.</summary>
    public static readonly RealtimeEvent StudentAttendanceChanged = new(
        RealtimeHub.Classroom,
        RealtimeEventNames.StudentAttendanceChanged
    );

    /// <summary>Bình chọn nhanh thay đổi — tới khách và máy chiếu.</summary>
    public static readonly RealtimeEvent GuestPollChanged = new(
        RealtimeHub.ClassroomGuest,
        RealtimeEventNames.GuestPollChanged
    );

    public static readonly RealtimeEvent OpponentJoined = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.OpponentJoined
    );

    public static readonly RealtimeEvent PlayerPresenceChanged = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.PlayerPresenceChanged
    );

    public static readonly RealtimeEvent PlayerReady = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.PlayerReady
    );

    public static readonly RealtimeEvent MatchStarted = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.MatchStarted
    );

    public static readonly RealtimeEvent QuestionStarted = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.QuestionStarted
    );

    public static readonly RealtimeEvent OpponentAnswered = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.OpponentAnswered
    );

    public static readonly RealtimeEvent QuestionResult = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.QuestionResult
    );

    public static readonly RealtimeEvent MatchFinished = new(
        RealtimeHub.QuizBattle,
        RealtimeEventNames.MatchFinished
    );
}

/// <summary>Tên group SignalR dùng chung (join group chỉ sau khi handler đã kiểm quyền).</summary>
public static class RealtimeGroups
{
    public static string Conversation(Guid conversationId) => $"conversation:{conversationId:N}";

    public static string ClassroomSession(Guid sessionId) => $"classroom:{sessionId:N}";

    public static string QuizBattleMatch(Guid matchId) => $"quizbattle:{matchId:N}";

    /// <summary>
    /// Khách của MỘT lời mời trên hub khách (Đợt 16; Đợt 18 thêm mã mời vào tên nhóm): tạo lại lời mời đổi mã ⇒ nhóm
    /// mới, kết nối của khách cũ nằm lại nhóm cũ không ai gửi tới nữa. Lấy tên nhóm hiện hành qua
    /// <c>IGuestInviteStore.GuestGroup</c> (lời mời hết hạn/thu hồi ⇒ không có nhóm nào).
    /// </summary>
    public static string ClassroomGuests(Guid sessionId, string inviteCode) =>
        $"classroom-guests:{sessionId:N}:{inviteCode}";
}
