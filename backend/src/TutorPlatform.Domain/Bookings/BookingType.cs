using System.Diagnostics.CodeAnalysis;

namespace TutorPlatform.Domain.Bookings;

/// <summary>Đơn lẻ (1 buổi) hoặc định kỳ hằng tuần (2–12 buổi).</summary>
public enum BookingType
{
    [SuppressMessage(
        "Naming",
        "CA1720:Identifier contains type name",
        Justification = "Tên nghiệp vụ (lịch đơn lẻ), lưu dạng chuỗi trong CSDL và hiện trong API."
    )]
    Single = 0,
    Recurring = 1,
}
