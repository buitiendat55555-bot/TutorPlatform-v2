namespace TutorPlatform.Domain.Tutors;

/// <summary>Trạng thái duyệt hồ sơ gia sư. Chỉ hồ sơ <see cref="Approved"/> hiện trong tìm kiếm.</summary>
public enum TutorStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
}
