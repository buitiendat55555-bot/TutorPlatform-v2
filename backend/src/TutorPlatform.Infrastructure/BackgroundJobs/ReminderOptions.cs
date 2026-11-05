using System.ComponentModel.DataAnnotations;

namespace TutorPlatform.Infrastructure.BackgroundJobs;

/// <summary>Cấu hình job bảo trì lịch đặt: nhắc lịch + hết hạn lịch chờ (mục <c>Reminders</c>, D9).</summary>
public sealed class ReminderOptions
{
    public const string SectionName = "Reminders";

    /// <summary>Bật job nền (tắt trong môi trường test để test tự gọi command).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Chu kỳ chạy (mặc định 5 phút; 10 giây – 1 giờ).</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Nhắc các buổi bắt đầu trong khoảng này tính từ bây giờ (mặc định 24 giờ; 1 giờ – 7 ngày).</summary>
    public TimeSpan LeadTime { get; set; } = TimeSpan.FromHours(24);

    /// <summary>Số buổi/booking tối đa xử lý mỗi lần chạy.</summary>
    [Range(1, 1000)]
    public int BatchSize { get; set; } = 100;

    internal bool HasValidDurations =>
        Interval >= TimeSpan.FromSeconds(10)
        && Interval <= TimeSpan.FromHours(1)
        && LeadTime >= TimeSpan.FromHours(1)
        && LeadTime <= TimeSpan.FromDays(7);
}
