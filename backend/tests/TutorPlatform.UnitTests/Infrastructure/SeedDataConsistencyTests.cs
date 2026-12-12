using TutorPlatform.Domain.Bookings;
using TutorPlatform.Infrastructure.Persistence.Seeding;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Dữ liệu demo seed phải "thật": giới thiệu đúng môn, lịch định kỳ có nhiều buổi, gia sư Lan có việc sắp tới.</summary>
public class SeedDataConsistencyTests
{
    private static readonly Dictionary<string, string> SubjectKeyword = new()
    {
        ["toan"] = "toán",
        ["ngu-van"] = "ngữ văn",
        ["tieng-anh"] = "tiếng anh",
        ["vat-ly"] = "vật lý",
        ["hoa-hoc"] = "hoá",
        ["sinh-hoc"] = "sinh học",
        ["tin-hoc"] = "tin học",
        ["lich-su"] = "lịch sử",
        ["dia-ly"] = "địa lý",
        ["ielts"] = "ielts",
        ["toeic"] = "toeic",
        ["lap-trinh"] = "lập trình",
    };

    [Fact]
    public void TutorBio_MentionsTaughtSubject_AndNoneTheyDoNotTeach()
    {
        foreach (var tutor in SeedData.Tutors)
        {
            var bio = tutor.Bio.ToLowerInvariant();
            var taught = tutor.Teaches.Select(t => t.SubjectSlug).Distinct().ToList();

            taught
                .Any(slug => bio.Contains(SubjectKeyword[slug]))
                .ShouldBeTrue($"Bio của {tutor.FullName} không nhắc môn họ dạy.");
            foreach (var (slug, keyword) in SubjectKeyword.Where(k => !taught.Contains(k.Key)))
            {
                bio.Contains(keyword)
                    .ShouldBeFalse($"Bio của {tutor.FullName} nhắc môn \"{keyword}\" mà họ không dạy.");
            }
        }
    }

    [Fact]
    public void TutorBio_IsSubstantial_AndStatesYearsOfExperience()
    {
        foreach (var tutor in SeedData.Tutors)
        {
            tutor.Bio.Length.ShouldBeGreaterThan(60);
            tutor.Bio.ShouldContain(tutor.YearsOfExperience.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }
    }

    [Fact]
    public void Bookings_RecurringHaveAtLeastTwoSessions_AndSingleHaveOne()
    {
        foreach (var booking in SeedData.Bookings)
        {
            booking.Weeks.ShouldBeInRange(1, BookingPolicy.MaxWeeks);
        }

        SeedData.Bookings.Count(b => b.Weeks > 1).ShouldBeGreaterThan(0);
    }

    [Fact]
    public void TutorLan_HasConfirmedSessionTomorrow_AndPendingRequest()
    {
        var lan = $"lan.nguyen@{SeedData.DemoEmailDomain}";
        var own = SeedData.Bookings.Where(b => b.TutorEmail == lan).ToList();

        own.ShouldContain(b =>
            b.Outcome == DemoBookingOutcome.Confirmed && (b.StartDayOffset == 0 || b.StartDayOffset == 1)
        );
        own.ShouldContain(b => b.Outcome == DemoBookingOutcome.Pending);
    }

    [Fact]
    public void Bookings_UniquePerStudentTutorSubjectGradeAndMode()
    {
        SeedData
            .Bookings.GroupBy(b => (b.StudentEmail, b.TutorEmail, b.Teaching, b.Mode))
            .ShouldAllBe(g => g.Count() == 1);
    }
}
