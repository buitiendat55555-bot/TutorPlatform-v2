using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Users.Avatar;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.UnitTests.Application.Tutors;

/// <summary>Tính khung giờ trống gần nhất (<c>nextAvailableAt</c>) và nhận diện ảnh đại diện.</summary>
public class TutorNextAvailabilityTests
{
    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    // Thứ Hai 2030-05-06 08:00 giờ VN.
    private static readonly DateTimeOffset Monday8 = new(
        2030,
        5,
        6,
        8,
        0,
        0,
        TimeSpan.FromHours(7)
    );

    private static TutorNextAvailability.Window Win(DayOfWeek day, int from, int to) =>
        new(day, new TimeOnly(from, 0), new TimeOnly(to, 0));

    private static DateTimeOffset At(int day, int hour, int minute = 0) =>
        new(2030, 5, day, hour, minute, 0, TimeSpan.FromHours(7));

    [Fact]
    public void NoWindows_ReturnsNull() =>
        TutorNextAvailability.Compute([], [], Monday8, Vn).ShouldBeNull();

    [Fact]
    public void AppliesMinLeadTime_FromNow()
    {
        // 08:00 + 2 giờ = 10:00; khung 08–12 ⇒ sớm nhất 10:00 hôm nay.
        var next = TutorNextAvailability.Compute([Win(DayOfWeek.Monday, 8, 12)], [], Monday8, Vn);

        next.ShouldBe(At(6, 10));
    }

    [Fact]
    public void RoundsUpToHalfHour()
    {
        var next = TutorNextAvailability.Compute(
            [Win(DayOfWeek.Monday, 8, 20)],
            [],
            Monday8.AddMinutes(10),
            Vn
        );

        next.ShouldBe(At(6, 10, 30));
    }

    [Fact]
    public void WindowTooShortAfterLeadTime_MovesToNextWeekDay()
    {
        // Còn 10:00–10:30 < 60 phút ⇒ sang khung ngày kế tiếp có lịch rảnh (thứ Ba).
        var next = TutorNextAvailability.Compute(
            [Win(DayOfWeek.Monday, 8, 10), Win(DayOfWeek.Tuesday, 9, 12)],
            [],
            Monday8,
            Vn
        );

        next.ShouldBe(At(7, 9));
    }

    [Fact]
    public void SkipsBusyInterval_ToItsEnd()
    {
        var next = TutorNextAvailability.Compute(
            [Win(DayOfWeek.Monday, 8, 18)],
            [new TutorNextAvailability.Busy(At(6, 10), At(6, 11, 30))],
            Monday8,
            Vn
        );

        next.ShouldBe(At(6, 11, 30));
    }

    [Fact]
    public void FullyBookedToday_FallsToFollowingWeek()
    {
        var next = TutorNextAvailability.Compute(
            [Win(DayOfWeek.Monday, 8, 12)],
            [new TutorNextAvailability.Busy(At(6, 8), At(6, 12))],
            Monday8,
            Vn
        );

        next.ShouldBe(At(13, 8));
    }

    [Fact]
    public void AdjacentWindowsAreMerged()
    {
        // 10–11 + 11–12 liền kề ⇒ đủ 60 phút từ 10:00 dù mỗi khung riêng chỉ 60 phút (không lệ thuộc cách tách).
        var next = TutorNextAvailability.Compute(
            [Win(DayOfWeek.Monday, 10, 11), Win(DayOfWeek.Monday, 11, 12)],
            [new TutorNextAvailability.Busy(At(6, 10), At(6, 10, 30))],
            Monday8,
            Vn
        );

        next.ShouldBe(At(6, 10, 30));
    }

    [Fact]
    public void NothingWithinHorizon_ReturnsNull()
    {
        var busy = Enumerable
            .Range(0, TutorNextAvailability.HorizonDays + 3)
            .Select(d => new TutorNextAvailability.Busy(
                At(6, 0).AddDays(d),
                At(6, 0).AddDays(d + 1)
            ))
            .ToList();

        TutorNextAvailability
            .Compute([Win(DayOfWeek.Monday, 8, 12)], busy, Monday8, Vn)
            .ShouldBeNull();
    }

    [Theory]
    [InlineData(
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0 },
        "image/png"
    )]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0 }, "image/jpeg")]
    [InlineData(
        new byte[] { 0x52, 0x49, 0x46, 0x46, 1, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 },
        "image/webp"
    )]
    public void Avatar_AcceptsPngJpegWebP_ByMagicBytes(byte[] header, string contentType) =>
        AvatarSignature.Detect(header)!.ContentType.ShouldBe(contentType);

    [Theory]
    [InlineData("%PDF-1.7 abcdef")]
    [InlineData("GIF89a......")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"/>")]
    [InlineData("<html><script>")]
    public void Avatar_RejectsPdfGifSvgHtml(string text) =>
        AvatarSignature.Detect(System.Text.Encoding.ASCII.GetBytes(text)).ShouldBeNull();

    [Fact]
    public void Avatar_RiffWithoutWebpFourCc_IsRejected() =>
        AvatarSignature
            .Detect([0x52, 0x49, 0x46, 0x46, 1, 0, 0, 0, 0x57, 0x41, 0x56, 0x45])
            .ShouldBeNull();

    [Fact]
    public void AvatarUrls_NullWhenNoKey_NeverInvented()
    {
        AvatarUrls.ForTutor(Guid.NewGuid(), null).ShouldBeNull();
        AvatarUrls.ForUser(Guid.NewGuid(), "").ShouldBeNull();
        var id = Guid.NewGuid();
        AvatarUrls.ForTutor(id, "avatars/abc.png").ShouldBe($"/api/tutors/{id:D}/avatar?v=abc");
    }
}
