using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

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
        DomainGuard.NotEmpty(userId, "tutor.invalid_user", DomainMessages.TutorInvalidUser);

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
                MessageFormat.Format(
                    DomainMessages.TutorInvalidHourlyRate,
                    MessageFormat.Vnd(MaxHourlyRate)
                )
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
            throw new DomainException(
                "tutor.invalid_teaching_mode",
                DomainMessages.TutorInvalidTeachingMode
            );
        }

        if (yearsOfExperience is < 0 or > MaxYearsOfExperience)
        {
            throw new DomainException(
                "tutor.invalid_experience",
                MessageFormat.Format(DomainMessages.TutorInvalidExperience, MaxYearsOfExperience)
            );
        }

        var validBio = DomainGuard.OptionalText(
            bio,
            BioMaxLength,
            "tutor.invalid_bio",
            MessageFormat.Format(DomainMessages.TutorInvalidBio, BioMaxLength)
        );
        var validArea = DomainGuard.OptionalText(
            area,
            AreaMaxLength,
            "tutor.invalid_area",
            MessageFormat.Format(DomainMessages.TutorInvalidArea, AreaMaxLength)
        );
        if (teachingMode != TeachingMode.Online && validArea is null)
        {
            throw new DomainException("tutor.area_required", DomainMessages.TutorAreaRequired);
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
            MessageFormat.Format(
                DomainMessages.TutorRejectionReasonRequired,
                RejectionReasonMaxLength
            )
        );
        Status = TutorStatus.Rejected;
    }

    public void AddSubject(Guid subjectId, Guid gradeLevelId)
    {
        DomainGuard.NotEmpty(subjectId, "tutor.invalid_subject", DomainMessages.InvalidSubject);
        DomainGuard.NotEmpty(
            gradeLevelId,
            "tutor.invalid_grade_level",
            DomainMessages.InvalidGradeLevel
        );
        if (_subjects.Exists(s => s.SubjectId == subjectId && s.GradeLevelId == gradeLevelId))
        {
            throw new DomainException(
                "tutor.duplicate_subject",
                DomainMessages.TutorDuplicateSubject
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
            throw new DomainException("tutor.invalid_status", DomainMessages.TutorInvalidStatus);
        }
    }
}
