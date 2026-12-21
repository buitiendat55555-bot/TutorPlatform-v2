using TutorPlatform.Application.Ai.Study.Schemas;
using TutorPlatform.Application.Classroom;

namespace TutorPlatform.UnitTests.Application.Classroom;

/// <summary>Khách vào lớp bằng mã QR (Đợt 16): mã, hạn, số khách, token, chuẩn hoá tên, khách trong kiểm tra nhanh.</summary>
public class GuestAccessTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 13, 0, 0, TimeSpan.Zero);
    private static readonly Guid Session = Guid.NewGuid();

    private static GuestInviteDto Invite(GuestInviteStore store, int max = 3, int minutes = 30) =>
        store.Create(Session, "Toán 9", "Toán", "Cô Hạnh", T0.AddMinutes(minutes), max, T0);

    [Theory]
    [InlineData("  Cô   Lan ", "Cô Lan")]
    [InlineData("Nguyễn Văn A", "Nguyễn Văn A")]
    public void NormalizeName_CollapsesSpaces(string input, string expected) =>
        GuestRules.NormalizeName(input).ShouldBe(expected);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("An\u0007")]
    [InlineData("An‮evil")]
    [InlineData("An​")]
    public void NormalizeName_RejectsEmptyControlAndFormatChars(string? input) =>
        GuestRules.NormalizeName(input).ShouldBeNull();

    [Fact]
    public void NormalizeName_RejectsTooLong() =>
        GuestRules.NormalizeName(new string('a', GuestRules.NameMaxLength + 1)).ShouldBeNull();

    [Fact]
    public void Dot18_GuestGroup_FollowsCurrentInvite_NullAfterRevokeOrExpiry()
    {
        var store = new GuestInviteStore();
        store.GuestGroup(Session, T0).ShouldBeNull();

        var first = Invite(store, minutes: 30);
        var firstGroup = store.GuestGroup(Session, T0);
        firstGroup.ShouldBe(RealtimeGroupsName(first.Code));

        // Tạo lại ⇒ mã mới ⇒ nhóm mới: kết nối của khách mã cũ không còn được gửi tới.
        var second = Invite(store, minutes: 30);
        store.GuestGroup(Session, T0).ShouldBe(RealtimeGroupsName(second.Code));
        store.GuestGroup(Session, T0).ShouldNotBe(firstGroup);

        // Hết hạn ⇒ không có nhóm nào.
        store.GuestGroup(Session, T0.AddMinutes(30)).ShouldBeNull();

        Invite(store);
        store.Revoke(Session, T0).ShouldBeTrue();
        store.GuestGroup(Session, T0).ShouldBeNull();
    }

    private static string RealtimeGroupsName(string code) =>
        TutorPlatform.Application.Common.Realtime.RealtimeGroups.ClassroomGuests(Session, code);

    [Fact]
    public void Create_SixDigitCode_JoinPath()
    {
        var invite = Invite(new GuestInviteStore());
        invite.Code.Length.ShouldBe(6);
        invite.Code.ShouldAllBe(c => char.IsAsciiDigit(c));
        invite.JoinPath.ShouldBe($"/khach/{invite.Code}");
        invite.Guests.ShouldBeEmpty();
    }

    [Fact]
    public void Join_IssuesOpaqueToken_Authenticates_RespectsMaxGuests()
    {
        var store = new GuestInviteStore();
        var invite = Invite(store, max: 2);
        var a = store.Join(invite.Code, "An", T0);
        var b = store.Join(invite.Code, "Bình", T0);
        store.Join(invite.Code, "Chi", T0).Status.ShouldBe(GuestJoinStatus.Full);
        a.Status.ShouldBe(GuestJoinStatus.Joined);
        a.Token.ShouldNotBe(b.Token);
        a.Token!.Length.ShouldBeGreaterThanOrEqualTo(40);
        store.Authenticate(a.Token, T0)!.Name.ShouldBe("An");
        store.Authenticate(a.Token + "x", T0).ShouldBeNull();
        store.Authenticate(null, T0).ShouldBeNull();
        store.Authenticate(new string('a', 500), T0).ShouldBeNull();
        store.GuestsOf(Session, T0).Select(g => g.Name).ShouldBe(["An", "Bình"]);
        store.Get(Session, T0)!.Guests.ShouldBe(["An", "Bình"]);
    }

    [Fact]
    public void Expiry_InvalidatesCodeAndTokens()
    {
        var store = new GuestInviteStore();
        var invite = Invite(store, minutes: 10);
        var token = store.Join(invite.Code, "An", T0).Token;
        var later = T0.AddMinutes(10);
        store.Authenticate(token, later).ShouldBeNull();
        store.Join(invite.Code, "Bình", later).Status.ShouldBe(GuestJoinStatus.NotFound);
        store.Get(Session, later).ShouldBeNull();
        store.GuestsOf(Session, later).ShouldBeEmpty();
    }

    [Fact]
    public void Recreate_And_Revoke_KickOldGuests()
    {
        var store = new GuestInviteStore();
        var first = Invite(store);
        var token = store.Join(first.Code, "An", T0).Token;
        var second = Invite(store);
        store.Authenticate(token, T0).ShouldBeNull();
        if (first.Code != second.Code)
        {
            store.Join(first.Code, "An", T0).Status.ShouldBe(GuestJoinStatus.NotFound);
        }

        var token2 = store.Join(second.Code, "Bình", T0).Token;
        store.Revoke(Session, T0).ShouldBeTrue();
        store.Revoke(Session, T0).ShouldBeFalse();
        store.Authenticate(token2, T0).ShouldBeNull();
        store.Join(second.Code, "Chi", T0).Status.ShouldBe(GuestJoinStatus.NotFound);
    }

    [Fact]
    public void LiveQuiz_GuestCanAnswer_AppearsOnLeaderboard_UnknownStillRejected()
    {
        var student = Guid.NewGuid();
        var guest = Guid.NewGuid();
        var run = new LiveQuizRun(
            Guid.NewGuid(),
            Session,
            LiveQuizSources.Lecture,
            T0,
            [
                .. Enumerable
                    .Range(0, 3)
                    .Select(i => new QuizQuestionDto($"Câu {i}", ["A", "B", "C", "D"], 0, "Vì.")),
            ],
            new Dictionary<Guid, string> { [student] = "An" }
        );
        var open = LiveQuizRules.OpensAt(T0, 0);
        run.Answer(guest, 0, 0, open).Status.ShouldBe(LiveQuizAnswerStatus.NoQuiz);

        run.AddGuest(guest, "Lan (khách)");
        run.AddGuest(guest, "Đổi tên");
        run.AddGuest(student, "Không ghi đè học viên");
        var outcome = run.Answer(guest, 0, 0, open);
        outcome.Status.ShouldBe(LiveQuizAnswerStatus.Accepted);
        outcome.Result!.Points.ShouldBe(150);
        outcome.Scores!.Leaderboard[0].Name.ShouldBe("Lan (khách)");
        outcome.Scores.Leaderboard.Count.ShouldBe(2);
        outcome.Scores.Leaderboard.Single(e => e.UserId == student).Name.ShouldBe("An");
    }

    [Fact]
    public void Restore_ReloadsInviteAndGuests_SkipsExpired()
    {
        var store = new GuestInviteStore();
        var guestId = Guid.NewGuid();
        var snapshot = new GuestInviteSnapshot(
            Session,
            "123456",
            "Toán 9",
            "Toán",
            "Cô Hạnh",
            T0.AddMinutes(20),
            3,
            [new GuestSnapshot(guestId, "An", GuestInviteStore.HashToken("tok-an"))]
        );
        store.Restore(snapshot, T0);

        store.Authenticate("tok-an", T0)!.GuestId.ShouldBe(guestId);
        store.Get(Session, T0)!.Guests.ShouldBe(["An"]);
        store.Join("123456", "Bình", T0).Status.ShouldBe(GuestJoinStatus.Joined);

        var expired = new GuestInviteStore();
        expired.Restore(snapshot with { ExpiresAt = T0 }, T0);
        expired.Get(Session, T0).ShouldBeNull();
        expired.Authenticate("tok-an", T0).ShouldBeNull();
    }

    [Fact]
    public void Present_ReadOnlyPass_NotCountedAsGuest_OldestReplaced_RevokedWithInvite()
    {
        var store = new GuestInviteStore();
        var invite = Invite(store, max: 1);
        var key = KeyOf(invite);
        store.Present("999999" == invite.Code ? "888888" : "999999", key, T0).ShouldBeNull();
        var tokens = Enumerable
            .Range(0, GuestRules.MaxPresenters + 1)
            .Select(_ => store.Present(invite.Code, key, T0)!.Token)
            .ToList();
        store.Authenticate(tokens[0], T0).ShouldBeNull();
        var pass = store.Authenticate(tokens[^1], T0)!;
        pass.Presenter.ShouldBeTrue();
        store.GuestsOf(Session, T0).ShouldBeEmpty();
        store.Join(invite.Code, "An", T0).Status.ShouldBe(GuestJoinStatus.Joined);
        store.Get(Session, T0)!.Guests.ShouldBe(["An"]);

        store.Revoke(Session, T0);
        store.Authenticate(tokens[^1], T0).ShouldBeNull();
    }

    /// <summary>Khoá máy chiếu nằm sau "#k=" trong đường dẫn màn trình chiếu của lời mời (chỉ gia sư nhận).</summary>
    private static string KeyOf(GuestInviteDto invite)
    {
        invite.PresentPath.ShouldNotBeNull();
        invite.PresentPath.ShouldStartWith($"/trinh-chieu/{invite.Code}#k=");
        return invite.PresentPath[
            (invite.PresentPath.IndexOf("#k=", StringComparison.Ordinal) + 3)..
        ];
    }

    [Fact]
    public void Dot19_Present_CodeAloneIsNotEnough_NeedsTutorsPresenterKey()
    {
        var store = new GuestInviteStore();
        var invite = Invite(store, max: 1);
        var key = KeyOf(invite);
        key.Length.ShouldBe(GuestRules.PresenterKeyLength);
        key.ShouldAllBe(c => GuestRules.PresenterKeyAlphabet.Contains(c));
        // Gõ chữ thường trên laptop vẫn nhận (chuẩn hoá chữ hoa).
        store.Present(invite.Code, key.ToLowerInvariant(), T0).ShouldNotBeNull();

        // Người chỉ có mã QR (công khai) không xin được vé, nên không đẩy được vé của máy chiếu thật ra.
        var real = store.Present(invite.Code, key, T0)!.Token;
        for (var i = 0; i < GuestRules.MaxPresenters + 2; i++)
        {
            store.Present(invite.Code, "", T0).ShouldBeNull();
            store
                .Present(invite.Code, key == "AAAAAAAA" ? "BBBBBBBB" : "AAAAAAAA", T0)
                .ShouldBeNull();
        }
        store.Authenticate(real, T0)!.Presenter.ShouldBeTrue();

        // Khoá ổn định trong một lời mời; tạo lại lời mời ⇒ khoá mới, khoá cũ hết dùng.
        store.Get(Session, T0)!.PresentPath.ShouldBe(invite.PresentPath);
        var renewed = Invite(store, max: 1);
        KeyOf(renewed).ShouldNotBe(key);
        store.Present(renewed.Code, key, T0).ShouldBeNull();
        store.Present(renewed.Code, KeyOf(renewed), T0).ShouldNotBeNull();
    }
}
