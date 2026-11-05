using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Dữ liệu dựng sẵn cho test miền giai đoạn 2.</summary>
internal static class DomainTestData
{
    public static readonly TimeZoneInfo VietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    public static readonly TimeSpan VnOffset = TimeSpan.FromHours(7);

    public static readonly Guid SubjectId = Guid.CreateVersion7();
    public static readonly Guid GradeLevelId = Guid.CreateVersion7();

    /// <summary>Thứ Tư 04/11/2026 08:00 giờ Việt Nam.</summary>
    public static readonly DateTimeOffset Now = new(2026, 11, 4, 8, 0, 0, VnOffset);

    /// <summary>Thứ Hai 09/11/2026 18:00 giờ Việt Nam — nằm trong khung rảnh thứ Hai 17:00–22:00.</summary>
    public static readonly DateTimeOffset NextMonday18 = new(2026, 11, 9, 18, 0, 0, VnOffset);

    /// <summary>Gia sư đã duyệt, dạy <see cref="SubjectId"/>/<see cref="GradeLevelId"/>, rảnh thứ Hai 17:00–22:00.</summary>
    public static TutorProfile ApprovedTutor(
        decimal hourlyRate = 200_000m,
        TeachingMode mode = TeachingMode.Online
    )
    {
        var tutor = TutorProfile.Create(
            Guid.CreateVersion7(),
            hourlyRate,
            mode,
            area: mode == TeachingMode.Online ? null : "Cầu Giấy, Hà Nội"
        );
        tutor.AddSubject(SubjectId, GradeLevelId);
        tutor.ReplaceAvailability([(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(22, 0))]);
        tutor.Approve();
        return tutor;
    }

    public static Booking NewBooking(
        TutorProfile? tutor = null,
        Guid? studentId = null,
        DateTimeOffset? start = null,
        int durationMinutes = 90,
        int weeks = 1,
        BookingMode mode = BookingMode.Online,
        DateTimeOffset? now = null
    ) =>
        Booking.Create(
            studentId ?? Guid.CreateVersion7(),
            tutor ?? ApprovedTutor(),
            SubjectId,
            GradeLevelId,
            mode,
            start ?? NextMonday18,
            durationMinutes,
            weeks,
            now ?? Now,
            VietnamTimeZone
        );

    /// <summary>
    /// Như <see cref="NewBooking"/> rồi thanh toán ngay lúc đặt (<see cref="Booking.MarkPaid"/>) ⇒
    /// <see cref="BookingStatus.Pending"/>, mọi buổi <see cref="PayoutStatus.Held"/>.
    /// </summary>
    public static Booking NewPaidBooking(
        TutorProfile? tutor = null,
        Guid? studentId = null,
        DateTimeOffset? start = null,
        int durationMinutes = 90,
        int weeks = 1,
        BookingMode mode = BookingMode.Online,
        DateTimeOffset? now = null
    )
    {
        var booking = NewBooking(tutor, studentId, start, durationMinutes, weeks, mode, now);
        booking.MarkPaid(now ?? Now);
        return booking;
    }
}
