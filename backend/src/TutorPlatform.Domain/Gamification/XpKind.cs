namespace TutorPlatform.Domain.Gamification;

/// <summary>Loại sự kiện cộng điểm kinh nghiệm (XP); lưu dạng chuỗi.</summary>
public enum XpKind
{
    /// <summary>Buổi học được đánh dấu hoàn thành (học viên và gia sư, ref = id buổi).</summary>
    SessionCompleted = 0,

    /// <summary>Học viên gửi đánh giá (ref = id đánh giá).</summary>
    ReviewGiven = 1,

    /// <summary>Học viên nộp bài tập (ref = id bài tập/bài nộp).</summary>
    AssignmentSubmitted = 2,

    /// <summary>Bài tập được chấm (học viên và gia sư, ref = id bài tập).</summary>
    AssignmentGraded = 3,

    /// <summary>Học viên chơi hết một trận Quiz Battle (ref = id trận; trận bị bỏ dở không tính).</summary>
    QuizBattlePlayed = 4,

    /// <summary>Học viên thắng một trận Quiz Battle (ref = id trận; hoà không tính).</summary>
    QuizBattleWon = 5,

    /// <summary>Học viên hoàn thành một phiên tập trung 25 phút (ref = id phiên; tối đa 4 phiên mỗi ngày).</summary>
    FocusCompleted = 6,
}
