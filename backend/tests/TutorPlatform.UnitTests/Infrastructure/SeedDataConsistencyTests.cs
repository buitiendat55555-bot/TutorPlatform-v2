using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;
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
                    .ShouldBeFalse(
                        $"Bio của {tutor.FullName} nhắc môn \"{keyword}\" mà họ không dạy."
                    );
            }
        }
    }

    [Fact]
    public void TutorBio_IsSubstantial_AndStatesYearsOfExperience()
    {
        foreach (var tutor in SeedData.Tutors)
        {
            tutor.Bio.Length.ShouldBeGreaterThan(60);
            tutor.Bio.ShouldContain(
                tutor.YearsOfExperience.ToString(System.Globalization.CultureInfo.InvariantCulture)
            );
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
            b.Outcome == DemoBookingOutcome.Confirmed
            && (b.StartDayOffset == 0 || b.StartDayOffset == 1)
        );
        own.ShouldContain(b => b.Outcome == DemoBookingOutcome.Pending);
    }

    [Fact]
    public void Dot18_AboutFortyReviews_CoverCoreSubjects_FromManyStudents()
    {
        var reviewed = SeedData
            .Bookings.Where(b => b.Outcome == DemoBookingOutcome.Completed && b.Rating is not null)
            .ToList();

        reviewed.Count.ShouldBeGreaterThanOrEqualTo(40);
        reviewed.ShouldAllBe(b => b.Rating >= 1 && b.Rating <= 5 && b.Comment!.Length > 30);
        var subjects = reviewed.Select(b => b.Teaching.SubjectSlug).ToHashSet();
        foreach (var core in new[] { "toan", "vat-ly", "hoa-hoc", "ngu-van" })
        {
            reviewed
                .Count(b => b.Teaching.SubjectSlug == core)
                .ShouldBeGreaterThanOrEqualTo(4, core);
        }

        reviewed
            .Count(b => b.Teaching.SubjectSlug is "tieng-anh" or "ielts" or "toeic")
            .ShouldBeGreaterThanOrEqualTo(4);
        subjects.Count.ShouldBeGreaterThanOrEqualTo(8);
        reviewed.Select(b => b.StudentEmail).Distinct().Count().ShouldBeGreaterThanOrEqualTo(10);
        // Không phải toàn 5 sao: có cả 3 và 4 sao cho tự nhiên.
        reviewed.ShouldContain(b => b.Rating == 3);
        reviewed.ShouldContain(b => b.Rating == 4);
        reviewed.Select(b => b.Comment).Distinct().Count().ShouldBe(reviewed.Count);
    }

    [Fact]
    public void Dot18_EveryBooking_TaughtByTutor_InModeTutorOffers_AndKnownStudent()
    {
        var students = SeedData.Students.Select(s => s.Email).ToHashSet();
        foreach (var booking in SeedData.Bookings)
        {
            students.ShouldContain(booking.StudentEmail);
            var tutor = SeedData.Tutors.Single(t => t.Email == booking.TutorEmail);
            tutor.Approved.ShouldBeTrue($"{tutor.FullName} chưa được duyệt nên seed bỏ qua lịch");
            tutor.Teaches.ShouldContain(
                booking.Teaching,
                $"{tutor.FullName} không dạy {booking.Teaching}"
            );
            var modeOk = tutor.TeachingMode switch
            {
                TeachingMode.Online => booking.Mode == BookingMode.Online,
                TeachingMode.Offline => booking.Mode == BookingMode.Offline,
                _ => true,
            };
            modeOk.ShouldBeTrue($"{tutor.FullName} không dạy hình thức {booking.Mode}");
        }
    }

    [Fact]
    public void Dot18_PastBookings_NoSameDayForSameTutorOrStudent()
    {
        // Seed lấy khung rảnh ĐẦU TIÊN của ngày ⇒ cùng ngày cùng gia sư (hoặc cùng học viên) là trùng giờ.
        var days = SeedData
            .Bookings.Where(b => b.StartInMinutes is null)
            .SelectMany(b =>
                Enumerable
                    .Range(0, b.Weeks)
                    .Select(w => (b.TutorEmail, b.StudentEmail, Day: b.StartDayOffset + (7 * w)))
            )
            .ToList();
        days.GroupBy(d => (d.TutorEmail, d.Day)).ShouldAllBe(g => g.Count() == 1);
        days.GroupBy(d => (d.StudentEmail, d.Day)).ShouldAllBe(g => g.Count() == 1);
    }

    [Fact]
    public void Dot18_HistoryLessons_MatchACompletedBookingOfFirstStudent()
    {
        var minhAnh = SeedData.Students[0].Email;
        foreach (var (tutor, subject) in SeedData.HistoryLessons)
        {
            SeedData.Bookings.ShouldContain(b =>
                b.StudentEmail == minhAnh
                && b.TutorEmail == tutor
                && b.Teaching.SubjectSlug == subject
                && b.Outcome == DemoBookingOutcome.Completed
            );
        }
    }

    [Fact]
    public void Bookings_UniquePerStudentTutorSubjectGradeAndMode()
    {
        SeedData
            .Bookings.GroupBy(b => (b.StudentEmail, b.TutorEmail, b.Teaching, b.Mode))
            .ShouldAllBe(g => g.Count() == 1);
    }
}
