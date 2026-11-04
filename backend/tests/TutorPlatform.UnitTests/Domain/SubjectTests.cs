using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.UnitTests.Domain;

public class SubjectTests
{
    [Fact]
    public void Create_Valid_TrimsName_AndIsActive()
    {
        var subject = Subject.Create("  Toán  ", "toan");

        subject.Id.ShouldNotBe(Guid.Empty);
        subject.Name.ShouldBe("Toán");
        subject.Slug.ShouldBe("toan");
        subject.IsActive.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyName_Throws(string name)
    {
        Should
            .Throw<DomainException>(() => Subject.Create(name, "toan"))
            .Code.ShouldBe("subject.invalid_name");
    }

    [Fact]
    public void Create_TooLongName_Throws()
    {
        Should.Throw<DomainException>(() => Subject.Create(new string('a', 101), "a"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Toan")]
    [InlineData("toán")]
    [InlineData("toan hoc")]
    [InlineData("-toan")]
    [InlineData("toan-")]
    [InlineData("toan--hoc")]
    public void Create_InvalidSlug_Throws(string slug)
    {
        Should
            .Throw<DomainException>(() => Subject.Create("Toán", slug))
            .Code.ShouldBe("subject.invalid_slug");
    }

    [Theory]
    [InlineData("tieng-anh")]
    [InlineData("ielts")]
    [InlineData("lop-12")]
    public void Create_ValidSlug_Succeeds(string slug)
    {
        Subject.Create("Môn", slug).Slug.ShouldBe(slug);
    }

    [Fact]
    public void Rename_And_Deactivate()
    {
        var subject = Subject.Create("Toan", "toan");

        subject.Rename("Toán học");
        subject.Deactivate();

        subject.Name.ShouldBe("Toán học");
        subject.IsActive.ShouldBeFalse();
        Should.Throw<DomainException>(() => subject.Rename(""));

        subject.Activate();
        subject.IsActive.ShouldBeTrue();
    }

    [Fact]
    public void GradeLevel_Create_ValidatesSlugAndOrder()
    {
        var grade = GradeLevel.Create("THPT", "thpt", 3);

        grade.Name.ShouldBe("THPT");
        grade.SortOrder.ShouldBe(3);
        Should
            .Throw<DomainException>(() => GradeLevel.Create("THPT", "THPT", 3))
            .Code.ShouldBe("grade_level.invalid_slug");
        Should.Throw<DomainException>(() => GradeLevel.Create("THPT", "thpt", -1));
    }

    [Fact]
    public void StudentProfile_Create_And_Update()
    {
        var userId = Guid.NewGuid();
        var gradeId = Guid.NewGuid();

        var profile = StudentProfile.Create(userId);
        profile.Update(gradeId, "  Ôn thi đại học khối A  ");

        profile.UserId.ShouldBe(userId);
        profile.GradeLevelId.ShouldBe(gradeId);
        profile.LearningGoals.ShouldBe("Ôn thi đại học khối A");
        Should.Throw<DomainException>(() => StudentProfile.Create(Guid.Empty));
        Should.Throw<DomainException>(() => profile.Update(Guid.Empty, null));
    }

    [Fact]
    public void Roles_ContainsThreeRoles()
    {
        Roles.All.ShouldBe([Roles.Student, Roles.Tutor, Roles.Admin], ignoreOrder: true);
        Roles.SelfRegistrable.ShouldBe([Roles.Student, Roles.Tutor], ignoreOrder: true);
    }
}
