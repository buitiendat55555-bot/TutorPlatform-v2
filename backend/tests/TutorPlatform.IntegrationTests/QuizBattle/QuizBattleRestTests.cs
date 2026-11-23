using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.Domain.Users;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.QuizBattle;

/// <summary>REST của Quiz Battle: phân quyền, tạo/vào phòng, ghép nhanh, giới hạn, lịch sử, bảng xếp hạng, môn chơi được.</summary>
public class QuizBattleRestTests(ApiFactory factory) : QuizBattleTestBase(factory)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await Factory.SeedReferenceDataAsync();
    }

    // ---------- Phân quyền ----------

    public static TheoryData<string, string> StudentEndpoints =>
        new()
        {
            { "GET", "/api/quiz-battle/subjects" },
            { "POST", "/api/quiz-battle/matches" },
            { "POST", "/api/quiz-battle/matches/join" },
            { "POST", "/api/quiz-battle/matches/quick" },
            { "GET", "/api/quiz-battle/matches/mine" },
            { "GET", "/api/quiz-battle/leaderboard" },
        };

    [Theory]
    [MemberData(nameof(StudentEndpoints))]
    public async Task StudentEndpoints_Anonymous_Returns401(string method, string url)
    {
        using var response = await SendAsync(new HttpMethod(method), url, null, new { });

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [MemberData(nameof(StudentEndpoints))]
    public async Task StudentEndpoints_TutorAndAdmin_Return403(string method, string url)
    {
        foreach (var role in new[] { Roles.Tutor, Roles.Admin })
        {
            var token = Factory.TokenFor(Guid.CreateVersion7(), role);

            using var response = await SendAsync(new HttpMethod(method), url, token, new { });

            response.StatusCode.ShouldBe(HttpStatusCode.Forbidden, $"{role} {method} {url}");
        }
    }

    [Fact]
    public async Task AdminEndpoints_StudentAndAnonymous_AreRejected()
    {
        var student = await StudentAsync();
        var id = Guid.CreateVersion7();
        (string Method, string Url)[] calls =
        [
            ("GET", AdminRest),
            ("POST", AdminRest),
            ("PUT", $"{AdminRest}/{id}"),
            ("POST", $"{AdminRest}/{id}/deactivate"),
        ];

        foreach (var (method, url) in calls)
        {
            using var anonymous = await SendAsync(new HttpMethod(method), url, null, new { });
            using var asStudent = await SendAsync(
                new HttpMethod(method),
                url,
                student.Token,
                new { }
            );
            anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized, $"{method} {url}");
            asStudent.StatusCode.ShouldBe(HttpStatusCode.Forbidden, $"{method} {url}");
        }
    }

    // ---------- Tạo phòng ----------

    [Fact]
    public async Task Create_ReturnsWaitingTicketWithValidCode()
    {
        var host = await StudentAsync("Lan");

        var ticket = await CreateMatchAsync(host);

        QuizBattleMatch.IsValidCode(CodeOf(ticket)).ShouldBeTrue();
        ticket.GetProperty("status").GetString().ShouldBe("Waiting");
        ticket.GetProperty("questionCount").GetInt32().ShouldBe(5);
        ticket.GetProperty("isHost").GetBoolean().ShouldBeTrue();
        ticket.GetProperty("opponent").ValueKind.ShouldBe(JsonValueKind.Null);
        ticket.GetProperty("subjectKey").ValueKind.ShouldBe(JsonValueKind.Null);
        var match = await MatchAsync(IdOf(ticket));
        match.HostUserId.ShouldBe(host.Id);
        match.IsPublic.ShouldBeFalse();
        (
            await WithDbAsync(db =>
                db.QuizBattleParticipants.CountAsync(p => p.MatchId == match.Id, Ct)
            )
        ).ShouldBe(1);
    }

    [Fact]
    public async Task Create_WithSubject_NormalizesKey()
    {
        var host = await StudentAsync();

        var ticket = await CreateMatchAsync(host, " Toan ");

        ticket.GetProperty("subjectKey").GetString().ShouldBe("toan");
    }

    [Theory]
    [InlineData("Môn Toán")]
    [InlineData("toan/../x")]
    [InlineData("-toan")]
    public async Task Create_InvalidSubjectKey_Returns400(string subject)
    {
        var host = await StudentAsync();

        var code = await ErrorCodeAsync(
            HttpMethod.Post,
            $"{Rest}/matches",
            host.Token,
            HttpStatusCode.BadRequest,
            new { subjectKey = subject }
        );

        code.ShouldBe("validation_failed");
    }

    [Fact]
    public async Task Create_SubjectWithoutEnoughQuestions_Returns409()
    {
        var host = await StudentAsync();
        await AddQuestionsAsync("mon-it-cau", 3);

        var code = await ErrorCodeAsync(
            HttpMethod.Post,
            $"{Rest}/matches",
            host.Token,
            HttpStatusCode.Conflict,
            new { subjectKey = "mon-it-cau" }
        );

        code.ShouldBe("quiz_battle.not_enough_questions");
    }

    [Fact]
    public async Task Create_LimitsOpenMatchesPerUser_AndFreesSlotsWhenStale()
    {
        var host = await StudentAsync();
        var first = await CreateMatchAsync(host);
        await CreateMatchAsync(host);
        await CreateMatchAsync(host);

        (
            await ErrorCodeAsync(
                HttpMethod.Post,
                $"{Rest}/matches",
                host.Token,
                HttpStatusCode.TooManyRequests,
                new { subjectKey = (string?)null }
            )
        ).ShouldBe("quiz_battle.too_many_open_matches");

        // Phòng chờ bị bỏ quên quá 15 phút ⇒ hết hạn và nhả suất.
        Factory.Time.Advance(TimeSpan.FromMinutes(16));
        Refresh(host);
        await CreateMatchAsync(host);

        var expired = await MatchAsync(IdOf(first));
        expired.Status.ShouldBe(QuizBattleStatus.Abandoned);
        expired.EndReason.ShouldBe(QuizBattleEndReason.Expired);
    }

    [Fact]
    public async Task Create_ConcurrentRequests_NeverExceedOpenMatchLimit()
    {
        var host = await StudentAsync();

        var statuses = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(async _ =>
                {
                    using var response = await SendAsync(
                        HttpMethod.Post,
                        $"{Rest}/matches",
                        host.Token,
                        new { subjectKey = (string?)null }
                    );
                    return response.StatusCode;
                })
        );

        // Khoá theo người chơi + kiểm lại trong giao dịch: đúng 3 (MaxOpenMatchesPerUser) lọt qua, 5 còn lại 429.
        statuses.Count(s => s == HttpStatusCode.OK).ShouldBe(3);
        statuses.Count(s => s == HttpStatusCode.TooManyRequests).ShouldBe(5);
        (
            await WithDbAsync(db =>
                db.QuizBattleParticipants.CountAsync(p => p.UserId == host.Id, Ct)
            )
        ).ShouldBe(3);
    }

    // ---------- Vào bằng mã ----------

    [Fact]
    public async Task Join_ByCode_AddsSecondPlayer_CaseInsensitive()
    {
        var host = await StudentAsync("Lan");
        var guest = await StudentAsync("Minh");
        var ticket = await CreateMatchAsync(host);

        var joined = await JoinAsync(guest, CodeOf(ticket).ToLowerInvariant());

        IdOf(joined).ShouldBe(IdOf(ticket));
        joined.GetProperty("isHost").GetBoolean().ShouldBeFalse();
        joined.GetProperty("opponent").GetProperty("displayName").GetString().ShouldBe("Lan");
        joined.GetProperty("opponent").GetProperty("userId").GetGuid().ShouldBe(host.Id);
        var seats = await WithDbAsync(db =>
            db.QuizBattleParticipants.Where(p => p.MatchId == IdOf(ticket))
                .OrderBy(p => p.Seat)
                .Select(p => p.UserId)
                .ToListAsync(Ct)
        );
        seats.ShouldBe([host.Id, guest.Id]);
    }

    [Fact]
    public async Task Join_AgainWhenAlreadyInside_IsIdempotent()
    {
        var host = await StudentAsync();
        var guest = await StudentAsync();
        var ticket = await CreateMatchAsync(host);
        await JoinAsync(guest, CodeOf(ticket));

        var again = await JoinAsync(guest, CodeOf(ticket));

        IdOf(again).ShouldBe(IdOf(ticket));
        (await WithDbAsync(db => db.QuizBattleParticipants.CountAsync(Ct))).ShouldBe(2);
    }

    [Fact]
    public async Task Join_ErrorCases()
    {
        var host = await StudentAsync();
        var guest = await StudentAsync();
        var third = await StudentAsync();
        var ticket = await CreateMatchAsync(host);
        var url = $"{Rest}/matches/join";

        (
            await ErrorCodeAsync(
                HttpMethod.Post,
                url,
                guest.Token,
                HttpStatusCode.NotFound,
                new { code = "ZZZZZZ" }
            )
        ).ShouldBe("quiz_battle.match_not_found");
        (
            await ErrorCodeAsync(
                HttpMethod.Post,
                url,
                host.Token,
                HttpStatusCode.BadRequest,
                new { code = CodeOf(ticket) }
            )
        ).ShouldBe("quiz_battle.cannot_join_own");
        foreach (var bad in new[] { "", "ABC", "ABCDEFG", "ABCI01" })
        {
            (
                await ErrorCodeAsync(
                    HttpMethod.Post,
                    url,
                    guest.Token,
                    HttpStatusCode.BadRequest,
                    new { code = bad }
                )
            ).ShouldBe("validation_failed", bad);
        }

        await JoinAsync(guest, CodeOf(ticket));
        (
            await ErrorCodeAsync(
                HttpMethod.Post,
                url,
                third.Token,
                HttpStatusCode.Conflict,
                new { code = CodeOf(ticket) }
            )
        ).ShouldBe("quiz_battle.match_full");
        (await WithDbAsync(db => db.QuizBattleParticipants.CountAsync(Ct))).ShouldBe(2);
    }

    [Fact]
    public async Task Join_MatchAlreadyStartedOrExpired_Returns409()
    {
        var host = await StudentAsync();
        var late = await StudentAsync();
        var ticket = await CreateMatchAsync(host);
        await WithDbAsync(async db =>
        {
            var match = await db.QuizBattleMatches.SingleAsync(m => m.Id == IdOf(ticket), Ct);
            match.Start(Factory.Time.GetUtcNow());
            await db.SaveChangesAsync(Ct);
            return 0;
        });

        (
            await ErrorCodeAsync(
                HttpMethod.Post,
                $"{Rest}/matches/join",
                late.Token,
                HttpStatusCode.Conflict,
                new { code = CodeOf(ticket) }
            )
        ).ShouldBe("quiz_battle.match_unavailable");
    }

    [Fact]
    public async Task Join_ConcurrentSeatClaims_OnlyOneWins()
    {
        var host = await StudentAsync();
        var ticket = await CreateMatchAsync(host);
        var rivals = new List<Student>();
        for (var i = 0; i < 6; i++)
        {
            rivals.Add(await StudentAsync());
        }

        var statuses = await Task.WhenAll(
            rivals.Select(async r =>
            {
                using var response = await SendAsync(
                    HttpMethod.Post,
                    $"{Rest}/matches/join",
                    r.Token,
                    new { code = CodeOf(ticket) }
                );
                return response.StatusCode;
            })
        );

        statuses.Count(s => s == HttpStatusCode.OK).ShouldBe(1);
        statuses.Count(s => s == HttpStatusCode.Conflict).ShouldBe(5);
        (await WithDbAsync(db => db.QuizBattleParticipants.CountAsync(Ct))).ShouldBe(2);
    }

    // ---------- Ghép nhanh ----------

    [Fact]
    public async Task Quick_FirstWaits_SecondIsPaired()
    {
        var a = await StudentAsync("An");
        var b = await StudentAsync("Bình");

        var waiting = await QuickAsync(a);
        var paired = await QuickAsync(b);

        waiting.GetProperty("opponent").ValueKind.ShouldBe(JsonValueKind.Null);
        IdOf(paired).ShouldBe(IdOf(waiting));
        paired.GetProperty("opponent").GetProperty("displayName").GetString().ShouldBe("An");
        paired.GetProperty("isHost").GetBoolean().ShouldBeFalse();
        (await MatchAsync(IdOf(waiting))).IsPublic.ShouldBeTrue();
    }

    [Fact]
    public async Task Quick_DoesNotPairWithSelf_PrivateRooms_OrOtherSubjects()
    {
        var a = await StudentAsync();
        var b = await StudentAsync();
        var priv = await CreateMatchAsync(a); // phòng riêng: không bị ghép ngẫu nhiên
        var mine = await QuickAsync(a, "toan");

        var self = await QuickAsync(a, "toan"); // chính mình
        var other = await QuickAsync(b, "tieng-anh"); // khác môn
        var anyone = await QuickAsync(b); // không môn ≠ phòng "toan"

        IdOf(self).ShouldNotBe(IdOf(mine));
        IdOf(other).ShouldNotBe(IdOf(mine));
        IdOf(anyone).ShouldNotBe(IdOf(priv));
        IdOf(anyone).ShouldNotBe(IdOf(mine));
        (
            await WithDbAsync(db =>
                db.QuizBattleParticipants.CountAsync(p => p.MatchId == IdOf(priv), Ct)
            )
        ).ShouldBe(1);
    }

    [Fact]
    public async Task Quick_ConcurrentJoinersOfOneWaitingRoom_PairExactlyOne()
    {
        var host = await StudentAsync();
        var waiting = await QuickAsync(host);
        var rivals = new List<Student>();
        for (var i = 0; i < 4; i++)
        {
            rivals.Add(await StudentAsync());
        }

        var tickets = await Task.WhenAll(
            rivals.Select(async r =>
            {
                using var response = await SendAsync(
                    HttpMethod.Post,
                    $"{Rest}/matches/quick",
                    r.Token,
                    new { subjectKey = (string?)null }
                );
                response.StatusCode.ShouldBe(HttpStatusCode.OK);
                return await ReadAsync(response);
            })
        );

        tickets.Count(t => IdOf(t) == IdOf(waiting)).ShouldBe(1);
        (
            await WithDbAsync(db =>
                db.QuizBattleParticipants.CountAsync(p => p.MatchId == IdOf(waiting), Ct)
            )
        ).ShouldBe(2);
        var seats = await WithDbAsync(db =>
            db.QuizBattleParticipants.Select(p => new { p.MatchId, p.Seat }).ToListAsync(Ct)
        );
        seats.GroupBy(s => (s.MatchId, s.Seat)).ShouldAllBe(g => g.Count() == 1);
    }

    // ---------- Lịch sử + bảng xếp hạng ----------

    [Fact]
    public async Task Mine_ListsOnlyMyMatches_NewestFirst_WithOpponentAndOutcome()
    {
        var me = await StudentAsync("Tôi");
        var rival = await StudentAsync("Đối thủ");
        var stranger = await StudentAsync();
        var won = await FinishedMatchAsync(me, rival, 500, 300);
        var lost = await FinishedMatchAsync(
            rival,
            me,
            450,
            200,
            Factory.Time.GetUtcNow().AddMinutes(1)
        );
        var draw = await FinishedMatchAsync(
            me,
            rival,
            300,
            300,
            Factory.Time.GetUtcNow().AddMinutes(2),
            draw: true
        );
        await FinishedMatchAsync(rival, stranger, 400, 100);
        var open = await CreateMatchAsync(me);

        var page = await OkAsync(HttpMethod.Get, $"{Rest}/matches/mine", me.Token);

        page.GetProperty("totalCount").GetInt32().ShouldBe(4);
        var items = page.GetProperty("items").EnumerateArray().ToList();
        items
            .Select(i => i.GetProperty("matchId").GetGuid())
            .ShouldBe([IdOf(open), draw, lost, won]);
        items[0].GetProperty("outcome").ValueKind.ShouldBe(JsonValueKind.Null);
        items[1].GetProperty("outcome").GetString().ShouldBe("Draw");
        items[2].GetProperty("outcome").GetString().ShouldBe("Loss");
        items[3].GetProperty("outcome").GetString().ShouldBe("Win");
        items[3].GetProperty("opponent").GetProperty("displayName").GetString().ShouldBe("Đối thủ");
        items[3].GetProperty("myScore").GetInt32().ShouldBe(500);
        items[3].GetProperty("opponentScore").GetInt32().ShouldBe(300);
        items[3].GetProperty("status").GetString().ShouldBe("Finished");
        page.GetRawText().ShouldNotContain("@example.com");
    }

    [Fact]
    public async Task Mine_Paginates()
    {
        var me = await StudentAsync();
        var rival = await StudentAsync();
        for (var i = 0; i < 3; i++)
        {
            await FinishedMatchAsync(me, rival, 100, 0, Factory.Time.GetUtcNow().AddMinutes(i));
        }

        var page2 = await OkAsync(
            HttpMethod.Get,
            $"{Rest}/matches/mine?page=2&pageSize=2",
            me.Token
        );

        page2.GetProperty("items").GetArrayLength().ShouldBe(1);
        page2.GetProperty("totalCount").GetInt32().ShouldBe(3);
        page2.GetProperty("page").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task Leaderboard_RanksByWinsThenScore_OnlyFinished_NoEmail_MarksMe()
    {
        var champion = await StudentAsync("Nhà vô địch");
        var solid = await StudentAsync("Đều tay");
        var loser = await StudentAsync("Thua nhiều");
        var quitter = await StudentAsync("Bỏ cuộc");
        await FinishedMatchAsync(champion, loser, 700, 100);
        await FinishedMatchAsync(champion, solid, 600, 200);
        await FinishedMatchAsync(solid, loser, 800, 300);
        // Trận bỏ dở có người thắng chỉ định không được tính vào bảng xếp hạng.
        await FinishedMatchAsync(
            quitter,
            loser,
            900,
            0,
            reason: QuizBattleEndReason.OpponentDisconnected
        );

        var board = await OkAsync(HttpMethod.Get, $"{Rest}/leaderboard", solid.Token);

        var rows = board.GetProperty("items").EnumerateArray().ToList();
        rows.Select(r => r.GetProperty("displayName").GetString())
            .ShouldBe(["Nhà vô địch", "Đều tay", "Thua nhiều"]);
        rows.Select(r => r.GetProperty("rank").GetInt32()).ShouldBe([1, 2, 3]);
        rows[0].GetProperty("wins").GetInt32().ShouldBe(2);
        rows[0].GetProperty("matches").GetInt32().ShouldBe(2);
        rows[0].GetProperty("totalScore").GetInt64().ShouldBe(1300);
        rows[1].GetProperty("wins").GetInt32().ShouldBe(1);
        rows[1].GetProperty("totalScore").GetInt64().ShouldBe(1000);
        rows[2].GetProperty("wins").GetInt32().ShouldBe(0);
        rows.Select(r => r.GetProperty("isMe").GetBoolean()).ShouldBe([false, true, false]);
        var raw = board.GetRawText();
        raw.ShouldNotContain("@");
        raw.ShouldNotContain("email", Case.Insensitive);
        raw.ShouldNotContain(champion.Id.ToString());
    }

    [Fact]
    public async Task Leaderboard_WeekExcludesOlderMatches_AllIncludesThem()
    {
        var old = await StudentAsync("Cựu binh");
        var fresh = await StudentAsync("Tân binh");
        var other = await StudentAsync();
        var now = Factory.Time.GetUtcNow();
        await FinishedMatchAsync(old, other, 500, 0, now.AddDays(-30));
        await FinishedMatchAsync(old, other, 500, 0, now.AddDays(-8));
        await FinishedMatchAsync(fresh, other, 300, 0, now.AddDays(-2));

        var week = await OkAsync(HttpMethod.Get, $"{Rest}/leaderboard?period=week", fresh.Token);
        var all = await OkAsync(HttpMethod.Get, $"{Rest}/leaderboard?period=all", fresh.Token);
        var byDefault = await OkAsync(HttpMethod.Get, $"{Rest}/leaderboard", fresh.Token);

        week.GetProperty("items")
            .EnumerateArray()
            .Select(r => r.GetProperty("displayName").GetString())
            .ShouldBe(["Tân binh", other.Name]);
        week.GetProperty("items")[0].GetProperty("wins").GetInt32().ShouldBe(1);
        all.GetProperty("items")[0].GetProperty("displayName").GetString().ShouldBe("Cựu binh");
        all.GetProperty("items")[0].GetProperty("wins").GetInt32().ShouldBe(2);
        byDefault.GetRawText().ShouldBe(all.GetRawText());
    }

    [Fact]
    public async Task Leaderboard_Paginates_RankContinuesAcrossPages_AndRejectsBadPeriod()
    {
        var viewer = await StudentAsync();
        var loser = await StudentAsync();
        for (var i = 0; i < 3; i++)
        {
            var winner = await StudentAsync($"Người thắng {i}");
            await FinishedMatchAsync(winner, loser, 100 + i, 0);
        }

        var page2 = await OkAsync(
            HttpMethod.Get,
            $"{Rest}/leaderboard?page=2&pageSize=2",
            viewer.Token
        );

        page2.GetProperty("totalCount").GetInt32().ShouldBe(4); // 3 người thắng + người thua
        page2.GetProperty("items")[0].GetProperty("rank").GetInt32().ShouldBe(3);
        (
            await ErrorCodeAsync(
                HttpMethod.Get,
                $"{Rest}/leaderboard?period=month",
                viewer.Token,
                HttpStatusCode.BadRequest
            )
        ).ShouldBe("validation_failed");
    }

    // ---------- Môn chơi được ----------

    [Fact]
    public async Task Subjects_ListsOnlyPlayableSubjects_WithCatalogNames()
    {
        var student = await StudentAsync();
        await AddQuestionsAsync("mon-moi", 5);
        await AddQuestionsAsync("mon-thieu", 4);

        var subjects = await OkAsync(HttpMethod.Get, $"{Rest}/subjects", student.Token);

        var list = subjects.EnumerateArray().ToList();
        var toan = list.Single(s => s.GetProperty("key").GetString() == "toan");
        toan.GetProperty("name").GetString().ShouldBe("Toán");
        toan.GetProperty("questionCount").GetInt32().ShouldBeGreaterThanOrEqualTo(5);
        list.Single(s => s.GetProperty("key").GetString() == "mon-moi")
            .GetProperty("name")
            .GetString()
            .ShouldBe("mon-moi"); // chưa có trong danh mục môn ⇒ dùng khoá
        list.ShouldNotContain(s => s.GetProperty("key").GetString() == "mon-thieu");
    }
}
