using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.QuizBattle;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.QuizBattle;

/// <summary>
/// Trần XP Quiz Battle chống cày XP: tối đa 5 trận được cộng XP mỗi người mỗi ngày (giờ VN) và 2 trận mỗi cặp đối thủ mỗi
/// ngày. Trận vẫn được lưu (Finished) và vào bảng xếp hạng. Kết quả cuối ghi qua lệnh nội bộ của engine nên test gửi thẳng
/// <see cref="CompleteQuizBattleMatchCommand"/> (không cần chơi qua hub).
/// </summary>
public class QuizBattleXpCapTests(ApiFactory factory) : QuizBattleTestBase(factory)
{
    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await AddQuestionsAsync("toan", 10);
    }

    /// <summary>Tạo trận a↔b qua REST, bắt đầu rồi ghi kết quả "chơi hết" (a thắng). Trả id trận.</summary>
    private async Task<Guid> PlayAsync(Student a, Student b)
    {
        Refresh(a);
        Refresh(b);
        var ticket = await CreateMatchAsync(a);
        await JoinAsync(b, CodeOf(ticket));
        var matchId = IdOf(ticket);
        await WithDbAsync(async db =>
        {
            var match = await db.QuizBattleMatches.SingleAsync(m => m.Id == matchId, Ct);
            match.Start(Factory.Time.GetUtcNow());
            await db.SaveChangesAsync(Ct);
            return 0;
        });

        await using var scope = Factory.CreateScope();
        var result = await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(
                new CompleteQuizBattleMatchCommand(
                    new QuizBattleOutcome(
                        matchId,
                        QuizBattleEndReason.Completed,
                        a.Id,
                        [new OutcomePlayer(a.Id, 300, 3), new OutcomePlayer(b.Id, 100, 1)],
                        []
                    )
                ),
                Ct
            );
        result.IsSuccess.ShouldBeTrue();
        return matchId;
    }

    private Task<int> XpAsync(Guid matchId, Guid userId, XpKind kind) =>
        WithDbAsync(db =>
            db.XpEvents.CountAsync(
                e => e.RefId == matchId && e.UserId == userId && e.Kind == kind,
                Ct
            )
        );

    [Fact]
    public async Task SamePair_OnlyFirstTwoMatchesOfTheDay_AwardXp_ThenResetsNextDay()
    {
        var a = await StudentAsync();
        var b = await StudentAsync();

        var first = await PlayAsync(a, b);
        var second = await PlayAsync(a, b);
        var third = await PlayAsync(a, b);

        (await XpAsync(first, a.Id, XpKind.QuizBattlePlayed)).ShouldBe(1);
        (await XpAsync(first, b.Id, XpKind.QuizBattlePlayed)).ShouldBe(1);
        (await XpAsync(second, a.Id, XpKind.QuizBattlePlayed)).ShouldBe(1);
        (await XpAsync(third, a.Id, XpKind.QuizBattlePlayed)).ShouldBe(0);
        (await XpAsync(third, b.Id, XpKind.QuizBattlePlayed)).ShouldBe(0);
        // Trận thứ ba vẫn được lưu là đã kết thúc (vào bảng xếp hạng), chỉ không có XP (kể cả XP thắng).
        (await MatchAsync(third)).Status.ShouldBe(QuizBattleStatus.Finished);
        (await WithDbAsync(db => db.XpEvents.CountAsync(e => e.RefId == third, Ct))).ShouldBe(0);

        Factory.Time.Advance(TimeSpan.FromHours(24));
        var nextDay = await PlayAsync(a, b);
        (await XpAsync(nextDay, a.Id, XpKind.QuizBattlePlayed)).ShouldBe(1);
    }

    [Fact]
    public async Task PerUser_OnlyFirstFiveMatchesOfTheDay_AwardXp_OpponentsStillEarn()
    {
        var farmer = await StudentAsync();
        var matches = new List<Guid>();
        var opponents = new List<Student>();
        for (var i = 0; i < 6; i++)
        {
            var opponent = await StudentAsync();
            opponents.Add(opponent);
            matches.Add(await PlayAsync(farmer, opponent));
        }

        for (var i = 0; i < 5; i++)
        {
            (await XpAsync(matches[i], farmer.Id, XpKind.QuizBattlePlayed)).ShouldBe(1);
        }

        // Vượt trần ngày: farmer (người thắng) không có XP chơi lẫn XP thắng; đối thủ chưa chạm trần vẫn có XP chơi.
        (await XpAsync(matches[5], farmer.Id, XpKind.QuizBattlePlayed)).ShouldBe(0);
        (await XpAsync(matches[5], farmer.Id, XpKind.QuizBattleWon)).ShouldBe(0);
        (await XpAsync(matches[5], opponents[5].Id, XpKind.QuizBattlePlayed)).ShouldBe(1);
        (await MatchAsync(matches[5])).Status.ShouldBe(QuizBattleStatus.Finished);
    }
}
