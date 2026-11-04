using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests.Domain;

/// <summary>Thay tập môn–cấp học và kiểm tra URL video dùng chung cho validator.</summary>
public class TutorProfileSubjectsTests
{
    private static TutorProfile NewTutor() =>
        TutorProfile.Create(Guid.NewGuid(), 200_000m, TeachingMode.Online);

    [Fact]
    public void ReplaceSubjects_KeepsExisting_AddsNew_RemovesMissing()
    {
        var tutor = NewTutor();
        var (a, b, c, g) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        tutor.AddSubject(a, g);
        tutor.AddSubject(b, g);
        var kept = tutor.Subjects.First(s => s.SubjectId == a);

        tutor.ReplaceSubjects([(a, g), (c, g)]);

        tutor.Subjects.Select(s => s.SubjectId).ShouldBe([a, c], ignoreOrder: true);
        tutor.Subjects.ShouldContain(kept);
    }

    [Fact]
    public void ReplaceSubjects_Duplicate_Throws()
    {
        var (s, g) = (Guid.NewGuid(), Guid.NewGuid());

        Should
            .Throw<DomainException>(() => NewTutor().ReplaceSubjects([(s, g), (s, g)]))
            .Code.ShouldBe("tutor.duplicate_subject");
    }

    [Fact]
    public void ReplaceSubjects_MoreThanMax_Throws()
    {
        var g = Guid.NewGuid();
        var many = Enumerable
            .Range(0, TutorProfile.MaxSubjects + 1)
            .Select(_ => (Guid.NewGuid(), g))
            .ToList();
        var tutor = NewTutor();

        Should
            .Throw<DomainException>(() => tutor.ReplaceSubjects(many))
            .Code.ShouldBe("tutor.too_many_subjects");
        tutor.Subjects.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("https://youtu.be/abc", true)]
    [InlineData("https://vimeo.com/1", true)]
    [InlineData("http://youtu.be/abc", false)]
    [InlineData("https://example.com/v.mp4", false)]
    [InlineData(null, false)]
    public void IsAllowedIntroVideoUrl(string? url, bool expected) =>
        TutorProfile.IsAllowedIntroVideoUrl(url).ShouldBe(expected);
}
