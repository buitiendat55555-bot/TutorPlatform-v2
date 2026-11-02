using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Students;

/// <summary>Hồ sơ học viên, 1-1 với tài khoản người dùng (<see cref="UserId"/>).</summary>
public sealed class StudentProfile : AuditableEntity
{
    public const int LearningGoalsMaxLength = 1000;

    private StudentProfile() { }

    private StudentProfile(Guid userId)
    {
        UserId = userId;
    }

    public Guid UserId { get; private set; }

    public Guid? GradeLevelId { get; private set; }

    public string? LearningGoals { get; private set; }

    public static StudentProfile Create(Guid userId)
    {
        DomainGuard.NotEmpty(
            userId,
            "student.invalid_user",
            "Thiếu người dùng của hồ sơ học viên."
        );
        return new StudentProfile(userId);
    }

    public void Update(Guid? gradeLevelId, string? learningGoals)
    {
        if (gradeLevelId == Guid.Empty)
        {
            throw new DomainException("student.invalid_grade_level", "Cấp học không hợp lệ.");
        }

        LearningGoals = DomainGuard.OptionalText(
            learningGoals,
            LearningGoalsMaxLength,
            "student.invalid_learning_goals",
            $"Mục tiêu học tập tối đa {LearningGoalsMaxLength} ký tự."
        );
        GradeLevelId = gradeLevelId;
    }
}
