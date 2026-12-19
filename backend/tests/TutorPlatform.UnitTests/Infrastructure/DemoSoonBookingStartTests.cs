using TutorPlatform.Domain.Bookings;
using TutorPlatform.Infrastructure.Persistence.Seeding;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>
/// Đợt 18: buổi 1-1 "sắp diễn ra" của seed demo phải có cả khi <c>--reset</c> vào buổi tối. Gia sư demo (thầy Huy) rảnh
/// 00:00–23:30 mỗi ngày; trước đây reset lúc 22:32 làm tròn lên mốc 23:00 → buổi 60 phút hết 24:00 → bị bỏ, kịch bản
/// demo hỏng ở bước "Vào lớp".
/// </summary>
public class DemoSoonBookingStartTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    /// <summary>Như <c>AllDay()</c> của SeedData: rảnh 00:00–23:30, buổi không vắt qua ngày.</summary>
    private static bool AllDay(DateTimeOffset from, DateTimeOffset to)
    {
        var start = TimeZoneInfo.ConvertTime(from, Zone);
        var end = TimeZoneInfo.ConvertTime(to, Zone);
        return start.Date == end.Date && end.TimeOfDay <= new TimeSpan(23, 30, 0);
    }

    private static DateTimeOffset Utc(int hour, int minute) =>
        new(2026, 12, 19, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void ResetAt2232Local_UsesHalfHourMarkBefore_NotSkipped()
    {
        var now = Utc(15, 32); // 22:32 giờ Việt Nam
        var exact = DemoSeeder.SoonExactStart(now, 5)!.Value;
        exact.ShouldBe(Utc(15, 37));

        var start = DemoSeeder.SoonBookingStart(now, 5, exact, 60, Zone, AllDay);

        start.ShouldBe(Utc(15, 30)); // mốc 22:30–23:30 hợp lệ; buổi được dời sang 22:37 sau khi lưu
    }

    [Fact]
    public void Afternoon_KeepsRoundUpMark()
    {
        var now = Utc(7, 7); // 14:07
        var exact = DemoSeeder.SoonExactStart(now, 5)!.Value;

        DemoSeeder.SoonBookingStart(now, 5, exact, 60, Zone, AllDay).ShouldBe(Utc(7, 30));
    }

    [Fact]
    public void ExactLessonCrossingMidnight_Skipped()
    {
        var now = Utc(16, 5); // 23:05 → buổi 23:10–00:10
        var exact = DemoSeeder.SoonExactStart(now, 5)!.Value;

        DemoSeeder.SoonBookingStart(now, 5, exact, 60, Zone, AllDay).ShouldBeNull();
    }

    [Fact]
    public void WithoutExactStart_RoundsUpAndRequiresAvailability()
    {
        DemoSeeder.SoonBookingStart(Utc(7, 7), 60, null, 60, Zone, AllDay).ShouldBe(Utc(8, 30));
        // 15:32 + 60 phút → mốc 17:00Z = 00:00 hôm sau, hết 01:00: vẫn trong ngày và trong lịch rảnh.
        DemoSeeder.SoonBookingStart(Utc(15, 32), 60, null, 60, Zone, AllDay).ShouldBe(Utc(17, 0));
        DemoSeeder
            .SoonBookingStart(Utc(15, 32), 60, null, 60, Zone, (_, _) => false)
            .ShouldBeNull();
    }
}
