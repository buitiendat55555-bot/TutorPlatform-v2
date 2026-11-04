using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Tutors;

/// <summary>
/// Một khung giờ rảnh hằng tuần của gia sư, theo giờ địa phương (<c>Asia/Ho_Chi_Minh</c>). Thuộc aggregate
/// <see cref="TutorProfile"/>; chỉ tạo qua <see cref="TutorProfile.ReplaceAvailability"/>.
/// </summary>
public sealed class TutorAvailability : Entity
{
    private TutorAvailability() { }

    internal TutorAvailability(
        Guid tutorProfileId,
        DayOfWeek dayOfWeek,
        TimeOnly startTime,
        TimeOnly endTime
    )
    {
        TutorProfileId = tutorProfileId;
        DayOfWeek = dayOfWeek;
        StartTime = startTime;
        EndTime = endTime;
    }

    public Guid TutorProfileId { get; private set; }

    public DayOfWeek DayOfWeek { get; private set; }

    /// <summary>Giờ bắt đầu (địa phương), bội số 30 phút.</summary>
    public TimeOnly StartTime { get; private set; }

    /// <summary>Giờ kết thúc (địa phương), sau <see cref="StartTime"/>, bội số 30 phút.</summary>
    public TimeOnly EndTime { get; private set; }

    /// <summary>Khoảng [<paramref name="start"/>, <paramref name="end"/>) cùng ngày nằm trọn trong khung này.</summary>
    public bool Covers(DayOfWeek day, TimeOnly start, TimeOnly end) =>
        day == DayOfWeek && start >= StartTime && end <= EndTime;
}
