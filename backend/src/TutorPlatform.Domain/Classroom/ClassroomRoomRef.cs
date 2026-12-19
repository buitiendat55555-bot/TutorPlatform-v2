namespace TutorPlatform.Domain.Classroom;

/// <summary>
/// Phòng học mà một ảnh chụp bảng trắng / đoạn lời giảng thuộc về: một buổi 1-1 (<c>booking_sessions</c>) hoặc một buổi học
/// nhóm (<c>group_classes</c>, Đợt 3). Id phòng = id của buổi tương ứng (UUID v7, không trùng giữa hai bảng).
/// </summary>
public readonly record struct ClassroomRoomRef(Guid Id, bool IsGroup)
{
    public static ClassroomRoomRef Session(Guid bookingSessionId) => new(bookingSessionId, false);

    public static ClassroomRoomRef Group(Guid groupClassId) => new(groupClassId, true);

    public Guid? BookingSessionId => IsGroup ? null : Id;

    public Guid? GroupClassId => IsGroup ? Id : null;
}
