using TutorPlatform.Application.Classroom;

namespace TutorPlatform.UnitTests.Application.Classroom;

/// <summary>Đợt 18 (rà bảo mật): khách quét QR không thấy họ tên đầy đủ và id của học viên trên bảng xếp hạng.</summary>
public class GuestLeaderboardTests
{
    [Theory]
    [InlineData("Nguyễn Minh Anh", "Minh Anh N.")]
    [InlineData("Trần Gia Bảo", "Gia Bảo T.")]
    [InlineData("Lê Linh", "Linh L.")]
    [InlineData("  Bùi   Tuấn   Kiệt ", "Tuấn Kiệt B.")]
    [InlineData("An", "An")]
    [InlineData("", "")]
    public void ShortName_GivenNamePlusFamilyInitial(string full, string expected) =>
        GuestLeaderboard.ShortName(full).ShouldBe(expected);

    [Fact]
    public void ForGuests_MasksStudents_KeepsGuestRows_PseudonymStablePerQuiz()
    {
        var quiz = Guid.NewGuid();
        var student = Guid.NewGuid();
        var guest = Guid.NewGuid();
        var scores = new LiveQuizScoresDto(
            quiz,
            Guid.NewGuid(),
            [
                new(student, "Nguyễn Minh Anh", 900, 3, 1),
                new(guest, "Cô Lan" + GuestRules.GuestSuffix, 500, 2, 2),
            ],
            [2, 2, 1]
        );

        var masked = GuestLeaderboard.ForGuests(scores);

        masked.Leaderboard[0].Name.ShouldBe("Minh Anh N.");
        masked.Leaderboard[0].UserId.ShouldNotBe(student);
        masked.Leaderboard[0].Score.ShouldBe(900);
        masked.Leaderboard[1].ShouldBe(scores.Leaderboard[1]);
        masked.AnsweredCounts.ShouldBe(scores.AnsweredCounts);
        // Cùng lượt kiểm tra ⇒ cùng bí danh (web dùng làm khoá dòng); lượt khác ⇒ bí danh khác.
        GuestLeaderboard
            .ForGuests(scores)
            .Leaderboard[0]
            .UserId.ShouldBe(masked.Leaderboard[0].UserId);
        GuestLeaderboard
            .ForGuests(scores with { QuizId = Guid.NewGuid() })
            .Leaderboard[0]
            .UserId.ShouldNotBe(masked.Leaderboard[0].UserId);
        // Bảng gốc (cho học viên/gia sư) không bị đổi.
        scores.Leaderboard[0].Name.ShouldBe("Nguyễn Minh Anh");
    }
}
