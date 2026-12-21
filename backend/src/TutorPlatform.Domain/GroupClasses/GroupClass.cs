using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.GroupClasses;

public enum GroupClassStatus
{
    /// <summary>Đang nhận học viên / sắp diễn ra / đang học.</summary>
    Open = 0,

    /// <summary>Gia sư huỷ lớp.</summary>
    Cancelled = 1,
}

public enum GroupEnrollmentStatus
{
    Active = 0,
    Cancelled = 1,
}

/// <summary>Kết quả đặt chỗ (lỗi nghiệp vụ không ném exception để handler trả đúng mã HTTP).</summary>
public enum EnrollOutcome
{
    Enrolled = 0,
    AlreadyEnrolled = 1,
    Full = 2,
    Closed = 3,
    Started = 4,
    IsTutor = 5,
}

/// <summary>Kết quả huỷ chỗ.</summary>
public enum LeaveOutcome
{
    Left = 0,
    NotEnrolled = 1,
    Started = 2,
}

/// <summary>
/// Buổi học nhóm (Đợt 3): một gia sư dạy tối đa <see cref="MaxCapacity"/> học viên cùng lúc trong một phòng học (WebRTC mesh
/// ≤ 5 người). Học viên đặt chỗ tới trước giờ bắt đầu; gia sư huỷ được trước giờ kết thúc. Aggregate gốc có concurrency
/// token (xmin) nên hai học viên đặt chỗ cuối cùng cùng lúc không vượt sức chứa (bên sau nhận 409). Học phí chỉ để hiển
/// thị — thanh toán lớp nhóm chưa làm ở đợt này (ADR 0023).
/// </summary>
public sealed class GroupClass : AuditableEntity
{
    public const int TitleMaxLength = 120;
    public const int DescriptionMaxLength = 1000;
    public const int MinCapacity = 2;
    public const int MaxCapacity = 4;
    public const int MinMinutes = 30;
    public const int MaxMinutes = 180;
    public const decimal MaxPricePerStudent = 5_000_000m;

    private readonly List<GroupClassEnrollment> _enrollments = [];

    private GroupClass() { }

    private GroupClass(
        Guid tutorProfileId,
        Guid tutorUserId,
        Guid subjectId,
        string title,
        string? description,
        DateTimeOffset startsAt,
        DateTimeOffset endsAt,
        int capacity,
        decimal pricePerStudent,
        DateTimeOffset now
    )
    {
        TutorProfileId = tutorProfileId;
        TutorUserId = tutorUserId;
        SubjectId = subjectId;
        Title = title;
        Description = description;
        StartsAt = startsAt;
        EndsAt = endsAt;
        Capacity = capacity;
        PricePerStudent = pricePerStudent;
        Status = GroupClassStatus.Open;
        CreatedAt = now;
    }

    public Guid TutorProfileId { get; private set; }

    /// <summary>Tài khoản gia sư (<c>users.id</c>) — dùng cho phòng học và phân quyền.</summary>
    public Guid TutorUserId { get; private set; }

    public Guid SubjectId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public DateTimeOffset StartsAt { get; private set; }

    public DateTimeOffset EndsAt { get; private set; }

    public int Capacity { get; private set; }

    /// <summary>Học phí mỗi học viên (VND, số nguyên) — chỉ hiển thị ở đợt này.</summary>
    public decimal PricePerStudent { get; private set; }

    public GroupClassStatus Status { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    public IReadOnlyList<GroupClassEnrollment> Enrollments => _enrollments;

    public int ActiveCount => _enrollments.Count(e => e.Status == GroupEnrollmentStatus.Active);

    public IEnumerable<Guid> ActiveStudentIds =>
        _enrollments.Where(e => e.Status == GroupEnrollmentStatus.Active).Select(e => e.StudentId);

    public static GroupClass Create(
        Guid tutorProfileId,
        Guid tutorUserId,
        Guid subjectId,
        string? title,
        string? description,
        DateTimeOffset startsAt,
        int durationMinutes,
        int capacity,
        decimal pricePerStudent,
        DateTimeOffset now
    )
    {
        const string code = "group_class.invalid";
        var message = DomainMessages.GroupClassInvalid;
        DomainGuard.NotEmpty(tutorProfileId, code, message);
        DomainGuard.NotEmpty(tutorUserId, code, message);
        DomainGuard.NotEmpty(subjectId, code, message);
        var name = DomainGuard.RequiredText(title, TitleMaxLength, code, message);
        var details = DomainGuard.OptionalText(description, DescriptionMaxLength, code, message);
        if (
            startsAt <= now
            || durationMinutes is < MinMinutes or > MaxMinutes
            || capacity is < MinCapacity or > MaxCapacity
            || pricePerStudent < 0
            || pricePerStudent > MaxPricePerStudent
            || decimal.Truncate(pricePerStudent) != pricePerStudent
        )
        {
            throw new DomainException(code, message);
        }

        var start = startsAt.ToUniversalTime();
        return new GroupClass(
            tutorProfileId,
            tutorUserId,
            subjectId,
            name,
            details,
            start,
            start.AddMinutes(durationMinutes),
            capacity,
            pricePerStudent,
            now.ToUniversalTime()
        );
    }

    public bool IsActiveStudent(Guid userId) =>
        _enrollments.Any(e => e.StudentId == userId && e.Status == GroupEnrollmentStatus.Active);

    /// <summary>Gia sư hoặc học viên đang giữ chỗ.</summary>
    public bool IsMember(Guid userId) => userId == TutorUserId || IsActiveStudent(userId);

    /// <summary>Đặt chỗ: lớp mở, chưa bắt đầu, còn chỗ, không phải gia sư của lớp. Đã huỷ trước đó thì kích hoạt lại.</summary>
    public EnrollOutcome Enroll(Guid studentId, DateTimeOffset now)
    {
        DomainGuard.NotEmpty(studentId, "group_class.invalid", DomainMessages.GroupClassInvalid);
        if (studentId == TutorUserId)
        {
            return EnrollOutcome.IsTutor;
        }

        if (Status != GroupClassStatus.Open)
        {
            return EnrollOutcome.Closed;
        }

        if (now >= StartsAt)
        {
            return EnrollOutcome.Started;
        }

        if (IsActiveStudent(studentId))
        {
            return EnrollOutcome.AlreadyEnrolled;
        }

        if (ActiveCount >= Capacity)
        {
            return EnrollOutcome.Full;
        }

        var previous = _enrollments.FirstOrDefault(e => e.StudentId == studentId);
        if (previous is not null)
        {
            previous.Reactivate(now);
        }
        else
        {
            _enrollments.Add(new GroupClassEnrollment(Id, studentId, now));
        }

        return EnrollOutcome.Enrolled;
    }

    /// <summary>Học viên huỷ chỗ trước giờ bắt đầu.</summary>
    public LeaveOutcome Leave(Guid studentId, DateTimeOffset now)
    {
        var enrollment = _enrollments.FirstOrDefault(e =>
            e.StudentId == studentId && e.Status == GroupEnrollmentStatus.Active
        );
        if (enrollment is null)
        {
            return LeaveOutcome.NotEnrolled;
        }

        if (now >= StartsAt)
        {
            return LeaveOutcome.Started;
        }

        enrollment.Cancel(now);
        return LeaveOutcome.Left;
    }

    /// <summary>Gia sư huỷ lớp trước giờ kết thúc. <c>false</c> nếu lớp đã huỷ hoặc đã kết thúc.</summary>
    public bool Cancel(DateTimeOffset now)
    {
        if (Status != GroupClassStatus.Open || now >= EndsAt)
        {
            return false;
        }

        Status = GroupClassStatus.Cancelled;
        CancelledAt = now.ToUniversalTime();
        return true;
    }
}

/// <summary>Chỗ của một học viên trong lớp nhóm (mỗi học viên tối đa một bản ghi mỗi lớp; huỷ rồi đặt lại thì kích hoạt lại).</summary>
public sealed class GroupClassEnrollment : Entity
{
    private GroupClassEnrollment() { }

    internal GroupClassEnrollment(Guid groupClassId, Guid studentId, DateTimeOffset now)
    {
        GroupClassId = groupClassId;
        StudentId = studentId;
        Status = GroupEnrollmentStatus.Active;
        CreatedAt = now.ToUniversalTime();
    }

    public Guid GroupClassId { get; private set; }

    public Guid StudentId { get; private set; }

    public GroupEnrollmentStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? CancelledAt { get; private set; }

    internal void Cancel(DateTimeOffset now)
    {
        Status = GroupEnrollmentStatus.Cancelled;
        CancelledAt = now.ToUniversalTime();
    }

    internal void Reactivate(DateTimeOffset now)
    {
        Status = GroupEnrollmentStatus.Active;
        CancelledAt = null;
        CreatedAt = now.ToUniversalTime();
    }
}
