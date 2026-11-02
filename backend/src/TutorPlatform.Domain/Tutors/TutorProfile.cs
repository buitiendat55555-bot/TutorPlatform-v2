using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Tutors;

/// <summary>
/// Hồ sơ gia sư (aggregate root), 1-1 với tài khoản người dùng. Tạo mới ở trạng thái
/// <see cref="TutorStatus.Pending"/>; admin <see cref="Approve"/> hoặc <see cref="Reject"/> (chỉ từ Pending).
/// </summary>
public sealed class TutorProfile : AuditableEntity
{
    /// <summary>Trần học phí/giờ (VND) — chặn nhập nhầm số quá lớn.</summary>
    public const decimal MaxHourlyRate = 10_000_000m;
    public const int MaxYearsOfExperience = 80;
    public const int BioMaxLength = 4000;
    public const int AreaMaxLength = 200;
    public const int RejectionReasonMaxLength = 1000;

    private readonly List<TutorSubject> _subjects = [];

    private TutorProfile() { }

    private TutorProfile(Guid userId)
    {
        UserId = userId;
        Status = TutorStatus.Pending;
    }

    public Guid UserId { get; private set; }

    public string? Bio { get; private set; }

    /// <summary>Học phí mỗi giờ, VND nguyên, &gt; 0.</summary>
    public decimal HourlyRate { get; private set; }

    public int YearsOfExperience { get; private set; }

    public TeachingMode TeachingMode { get; private set; }

    /// <summary>Khu vực dạy trực tiếp (bắt buộc khi có dạy offline).</summary>
    public string? Area { get; private set; }

    public TutorStatus Status { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<TutorSubject> Subjects => _subjects.AsReadOnly();

    public static TutorProfile Create(
        Guid userId,
        decimal hourlyRate,
        TeachingMode teachingMode,
        string? bio = null,
        int yearsOfExperience = 0,
        string? area = null
    )
    {
        DomainGuard.NotEmpty(userId, "tutor.invalid_user", "Thiếu người dùng của hồ sơ gia sư.");

        var profile = new TutorProfile(userId);
        profile.ChangeHourlyRate(hourlyRate);
        profile.UpdateDetails(bio, yearsOfExperience, teachingMode, area);
        return profile;
    }

    public void ChangeHourlyRate(decimal hourlyRate)
    {
        if (
            hourlyRate <= 0
            || hourlyRate > MaxHourlyRate
            || decimal.Truncate(hourlyRate) != hourlyRate
        )
        {
            throw new DomainException(
                "tutor.invalid_hourly_rate",
                $"Học phí/giờ phải là số VND nguyên, lớn hơn 0 và không quá {MaxHourlyRate:N0}."
            );
        }

        HourlyRate = hourlyRate;
    }

    public void UpdateDetails(
        string? bio,
        int yearsOfExperience,
        TeachingMode teachingMode,
        string? area
    )
    {
        if (!Enum.IsDefined(teachingMode))
        {
            throw new DomainException("tutor.invalid_teaching_mode", "Hình thức dạy không hợp lệ.");
        }

        if (yearsOfExperience is < 0 or > MaxYearsOfExperience)
        {
            throw new DomainException(
                "tutor.invalid_experience",
                $"Số năm kinh nghiệm phải trong khoảng 0..{MaxYearsOfExperience}."
            );
        }

        var validBio = DomainGuard.OptionalText(
            bio,
            BioMaxLength,
            "tutor.invalid_bio",
            $"Giới thiệu tối đa {BioMaxLength} ký tự."
        );
        var validArea = DomainGuard.OptionalText(
            area,
            AreaMaxLength,
            "tutor.invalid_area",
            $"Khu vực tối đa {AreaMaxLength} ký tự."
        );
        if (teachingMode != TeachingMode.Online && validArea is null)
        {
            throw new DomainException("tutor.area_required", "Dạy trực tiếp cần nhập khu vực.");
        }

        Bio = validBio;
        YearsOfExperience = yearsOfExperience;
        TeachingMode = teachingMode;
        Area = validArea;
    }

    public void Approve()
    {
        EnsurePending();
        Status = TutorStatus.Approved;
        RejectionReason = null;
    }

    public void Reject(string reason)
    {
        EnsurePending();
        RejectionReason = DomainGuard.RequiredText(
            reason,
            RejectionReasonMaxLength,
            "tutor.rejection_reason_required",
            $"Cần lý do từ chối (tối đa {RejectionReasonMaxLength} ký tự)."
        );
        Status = TutorStatus.Rejected;
    }

    public void AddSubject(Guid subjectId, Guid gradeLevelId)
    {
        DomainGuard.NotEmpty(subjectId, "tutor.invalid_subject", "Môn học không hợp lệ.");
        DomainGuard.NotEmpty(gradeLevelId, "tutor.invalid_grade_level", "Cấp học không hợp lệ.");
        if (_subjects.Exists(s => s.SubjectId == subjectId && s.GradeLevelId == gradeLevelId))
        {
            throw new DomainException(
                "tutor.duplicate_subject",
                "Gia sư đã đăng ký môn này cho cấp học này."
            );
        }

        _subjects.Add(new TutorSubject(Id, subjectId, gradeLevelId));
    }

    public void RemoveSubject(Guid subjectId, Guid gradeLevelId) =>
        _subjects.RemoveAll(s => s.SubjectId == subjectId && s.GradeLevelId == gradeLevelId);

    private void EnsurePending()
    {
        if (Status != TutorStatus.Pending)
        {
            throw new DomainException(
                "tutor.invalid_status",
                "Chỉ hồ sơ đang chờ duyệt mới được duyệt hoặc từ chối."
            );
        }
    }
}
