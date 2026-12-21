using TutorPlatform.Application.Classroom;

namespace TutorPlatform.UnitTests.Application.Classroom;

/// <summary>Bình chọn nhanh (Đợt 17): chuẩn hoá, đổi lựa chọn, đếm phiếu, đóng, mở mới thay cũ, dọn bộ nhớ.</summary>
public class ClassroomPollTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 13, 0, 0, TimeSpan.Zero);
    private static readonly Guid Session = Guid.NewGuid();
    private static readonly Guid An = Guid.NewGuid();
    private static readonly Guid Binh = Guid.NewGuid();

    [Fact]
    public void Normalize_CollapsesSpaces()
    {
        var poll = PollRules.Normalize("  Hiểu   bài chưa? ", ["  Rồi ", "Chưa  hẳn"])!.Value;
        poll.Question.ShouldBe("Hiểu bài chưa?");
        poll.Options.ShouldBe(["Rồi", "Chưa hẳn"]);
    }

    [Theory]
    [InlineData("ab", new[] { "A", "B" })] // câu hỏi quá ngắn
    [InlineData("Hiểu chưa?", new[] { "Rồi" })] // 1 lựa chọn
    [InlineData("Hiểu chưa?", new[] { "A", "B", "C", "D", "E" })] // 5 lựa chọn
    [InlineData("Hiểu chưa?", new[] { "Rồi", "RỒI" })] // trùng (không phân biệt hoa thường)
    [InlineData("Hiểu chưa?", new[] { "Rồi", " " })] // lựa chọn rỗng
    [InlineData("Hiểu\u0007 chưa?", new[] { "A", "B" })] // ký tự điều khiển
    public void Normalize_RejectsInvalid(string question, string[] options) =>
        PollRules.Normalize(question, options).ShouldBeNull();

    [Fact]
    public void Normalize_RejectsTooLongOption() =>
        PollRules
            .Normalize("Hiểu chưa?", ["A", new string('b', PollRules.OptionMaxLength + 1)])
            .ShouldBeNull();

    [Fact]
    public void Vote_ChangeMind_CountsOncePerVoter_MyVoteTracked()
    {
        var store = new ClassroomPollStore();
        var poll = store.Start(Session, "Mấy nghiệm?", ["0", "1", "2"], T0);
        store.Vote(Session, poll.PollId, An, 1, T0).ShouldBe(PollVoteStatus.Voted);
        store.Vote(Session, poll.PollId, An, 0, T0).ShouldBe(PollVoteStatus.Voted);
        store.Vote(Session, poll.PollId, Binh, 0, T0).ShouldBe(PollVoteStatus.Voted);

        var state = store.State(Session, An, T0);
        state.MyVote.ShouldBe(0);
        state.Poll!.TotalVotes.ShouldBe(2);
        state.Poll.Options.Select(o => o.Votes).ShouldBe([2, 0, 0]);
        store.State(Session, Guid.NewGuid(), T0).MyVote.ShouldBeNull();
    }

    [Fact]
    public void Vote_WrongPollOrIndex_NotFound_Closed_Rejected()
    {
        var store = new ClassroomPollStore();
        var poll = store.Start(Session, "Mấy nghiệm?", ["0", "1"], T0);
        store.Vote(Session, Guid.NewGuid(), An, 0, T0).ShouldBe(PollVoteStatus.NotFound);
        store.Vote(Session, poll.PollId, An, 2, T0).ShouldBe(PollVoteStatus.NotFound);
        store.Vote(Session, poll.PollId, An, -1, T0).ShouldBe(PollVoteStatus.NotFound);
        store.Vote(Guid.NewGuid(), poll.PollId, An, 0, T0).ShouldBe(PollVoteStatus.NotFound);

        store.Close(Session, poll.PollId, T0).ShouldBeTrue();
        store.Vote(Session, poll.PollId, An, 0, T0).ShouldBe(PollVoteStatus.Closed);
        store.State(Session, An, T0).Poll!.Closed.ShouldBeTrue();
        store.Close(Session, Guid.NewGuid(), T0).ShouldBeFalse();
    }

    [Fact]
    public void Start_ReplacesPrevious_AndIdlePollIsPurged()
    {
        var store = new ClassroomPollStore();
        var old = store.Start(Session, "Câu cũ?", ["A", "B"], T0);
        store.Vote(Session, old.PollId, An, 0, T0);
        var fresh = store.Start(Session, "Câu mới?", ["C", "D"], T0.AddMinutes(1));

        var state = store.State(Session, An, T0.AddMinutes(1));
        state.Poll!.PollId.ShouldBe(fresh.PollId);
        state.Poll.TotalVotes.ShouldBe(0);
        state.MyVote.ShouldBeNull();
        store.Vote(Session, old.PollId, An, 0, T0.AddMinutes(1)).ShouldBe(PollVoteStatus.NotFound);

        store
            .State(Session, An, T0.AddMinutes(1) + QnaRules.IdleExpiry + TimeSpan.FromSeconds(1))
            .Poll.ShouldBeNull();
    }
}
