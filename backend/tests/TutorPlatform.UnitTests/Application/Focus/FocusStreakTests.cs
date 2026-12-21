using TutorPlatform.Application.Focus;

namespace TutorPlatform.UnitTests.Application.Focus;

/// <summary>Chuỗi ngày học tập trung (Đợt 12): đếm theo ngày giờ Việt Nam, hôm nay chưa học thì chuỗi chưa đứt.</summary>
public class FocusStreakTests
{
    private static readonly TimeSpan Vn = TimeSpan.FromHours(7);

    /// <summary>12/12/2026 20:00 giờ VN.</summary>
    private static readonly DateTimeOffset Now = new(2026, 12, 12, 20, 0, 0, Vn);

    private static DateTimeOffset VnAt(int day, int hour) => new(2026, 12, day, hour, 0, 0, Vn);

    [Fact]
    public void NoSessions_Zero() => FocusStreak.Count([], Now).ShouldBe(0);

    [Fact]
    public void TodayAndTwoPreviousDays_Three() =>
        FocusStreak.Count([VnAt(12, 8), VnAt(11, 21), VnAt(10, 7), VnAt(10, 9)], Now).ShouldBe(3);

    [Fact]
    public void NothingToday_CountsFromYesterday() =>
        FocusStreak.Count([VnAt(11, 21), VnAt(10, 7)], Now).ShouldBe(2);

    [Fact]
    public void LastSessionTwoDaysAgo_Broken() =>
        FocusStreak.Count([VnAt(10, 7), VnAt(9, 7)], Now).ShouldBe(0);

    [Fact]
    public void GapStopsTheStreak() =>
        FocusStreak.Count([VnAt(12, 8), VnAt(11, 8), VnAt(9, 8)], Now).ShouldBe(2);

    [Fact]
    public void VietnamMidnight_NotUtcMidnight()
    {
        // 12/12 06:30 giờ VN = 11/12 23:30 UTC: vẫn là "hôm nay" theo giờ VN.
        var earlyToday = new DateTimeOffset(2026, 12, 11, 23, 30, 0, TimeSpan.Zero);
        // 11/12 23:30 giờ VN = 11/12 16:30 UTC: là "hôm qua".
        var lateYesterday = new DateTimeOffset(2026, 12, 11, 16, 30, 0, TimeSpan.Zero);
        FocusStreak.Count([earlyToday, lateYesterday], Now).ShouldBe(2);
        // Chỉ có phiên 23:30 UTC ngày 11 ⇒ theo giờ VN là hôm nay ⇒ chuỗi 1 (không phải 0 hay "hôm qua").
        FocusStreak.Count([earlyToday], new DateTimeOffset(2026, 12, 12, 1, 0, 0, Vn)).ShouldBe(1);
    }

    [Fact]
    public void CappedAtMaxDays()
    {
        var all = Enumerable.Range(0, FocusStreak.MaxDays + 30).Select(i => Now.AddDays(-i));
        FocusStreak.Count(all, Now).ShouldBe(FocusStreak.MaxDays);
    }
}
