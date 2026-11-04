namespace TutorPlatform.Domain.Bookings;

/// <summary>Trạng thái một buổi học. Chỉ buổi <see cref="Scheduled"/> chiếm chỗ trong lịch gia sư (D1).</summary>
public enum SessionStatus
{
    Scheduled = 0,
    Completed = 1,
    Cancelled = 2,

    /// <summary>Học viên vắng mặt (gia sư đánh dấu sau giờ kết thúc).</summary>
    NoShow = 3,
}
