namespace TutorPlatform.Domain.Tutors;

/// <summary>
/// Môn + cấp học mà gia sư dạy. Thuộc aggregate <see cref="TutorProfile"/> (chỉ tạo qua
/// <see cref="TutorProfile.AddSubject"/>); khoá chính ghép (TutorProfileId, SubjectId, GradeLevelId).
/// </summary>
public sealed class TutorSubject
{
    private TutorSubject() { }

    internal TutorSubject(Guid tutorProfileId, Guid subjectId, Guid gradeLevelId)
    {
        TutorProfileId = tutorProfileId;
        SubjectId = subjectId;
        GradeLevelId = gradeLevelId;
    }

    public Guid TutorProfileId { get; private set; }

    public Guid SubjectId { get; private set; }

    public Guid GradeLevelId { get; private set; }
}
