namespace TutorPlatform.Domain.Ai;

/// <summary>Loại nội dung học tập do AI sinh ra và lưu lại (<see cref="StudyItem"/>).</summary>
public enum StudyItemKind
{
    Quiz = 0,
    Flashcards = 1,
    Summary = 2,
    StudyPlan = 3,
}
