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
}
