using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Bookings.AutoComplete;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Notifications;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Gamification;

/// <summary>
/// <c>GET /api/gamification/me</c> và việc cộng XP/huy hiệu nối vào hoàn thành buổi học (gia sư đánh dấu, job tự hoàn
/// thành) và đánh giá: số điểm, cấp độ, huy hiệu, thông báo, idempotent, song song không trùng, rollback không để lại gì,
/// không lộ dữ liệu người khác, seed demo nhất quán.
/// </summary>
public class GamificationTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly PaymentScenario _s = new(factory);

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        await _s.InitializeAsync();
    }

    [Fact]
    public async Task Me_Anonymous_Returns401()
    {
        using var client = Factory.CreateClient();

        using var response = await client.GetAsync("/api/gamification/me", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Me_NewStudent_ZeroXp_LevelOne_AllStudentBadgesUnearned()
    {
        var student = await _s.StudentAsync();

        var me = await MeAsync(_s.StudentToken(student));

        me.GetProperty("totalXp").GetInt64().ShouldBe(0);
        me.GetProperty("level").GetInt32().ShouldBe(1);
        me.GetProperty("xpIntoLevel").GetInt64().ShouldBe(0);
        me.GetProperty("xpForNextLevel").GetInt64().ShouldBe(100);
        me.GetProperty("recent").GetArrayLength().ShouldBe(0);
        me.GetProperty("badges")
            .EnumerateArray()
            .Select(b => b.GetProperty("code").GetString())
            .ShouldBe([
                "first_session",
                "five_sessions",
                "first_review",
                "first_submission",
                "high_scorer",
                "first_battle_win",
            ]);
        foreach (var badge in me.GetProperty("badges").EnumerateArray())
        {
            badge.GetProperty("earned").GetBoolean().ShouldBeFalse();
            badge.GetProperty("awardedAt").ValueKind.ShouldBe(JsonValueKind.Null);
            badge.GetProperty("name").GetString().ShouldNotBeNullOrWhiteSpace();
            badge.GetProperty("description").GetString().ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public async Task Me_Tutor_SeesTutorBadges()
    {
        var me = await MeAsync(_s.TutorToken());

        me.GetProperty("badges")
            .EnumerateArray()
            .Select(b => b.GetProperty("code").GetString())
            .ShouldBe(["tutor_first_session", "tutor_ten_sessions"]);
    }

    [Fact]
    public async Task CompleteSession_AwardsBothParties_BadgesNotifications_AndNoLeakToOthers()
    {
        var student = await _s.StudentAsync();
        var stranger = await _s.StudentAsync("Người lạ");
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);

        await _s.CompleteSingleSessionAsync(booking);

        var mine = await MeAsync(_s.StudentToken(student));
        mine.GetProperty("totalXp").GetInt64().ShouldBe(50);
        mine.GetProperty("level").GetInt32().ShouldBe(1);
        mine.GetProperty("xpIntoLevel").GetInt64().ShouldBe(50);
        var recent = mine.GetProperty("recent").EnumerateArray().ShouldHaveSingleItem();
        recent.GetProperty("kind").GetString().ShouldBe("SessionCompleted");
        recent.GetProperty("points").GetInt32().ShouldBe(50);
        var first = Badge(mine, "first_session");
        first.GetProperty("earned").GetBoolean().ShouldBeTrue();
        first.GetProperty("awardedAt").ValueKind.ShouldBe(JsonValueKind.String);
        first.GetProperty("name").GetString().ShouldBe("Buổi học đầu tiên");
        Badge(mine, "five_sessions").GetProperty("earned").GetBoolean().ShouldBeFalse();

        var tutor = await MeAsync(_s.TutorToken());
        tutor.GetProperty("totalXp").GetInt64().ShouldBe(50);
        Badge(tutor, "tutor_first_session").GetProperty("earned").GetBoolean().ShouldBeTrue();
        Badge(tutor, "tutor_ten_sessions").GetProperty("earned").GetBoolean().ShouldBeFalse();

        (await MeAsync(_s.StudentToken(stranger))).GetProperty("totalXp").GetInt64().ShouldBe(0);

        // Thông báo huy hiệu qua hệ thống thông báo sẵn có.
        var notes = await _s.SendOkAsync(
            HttpMethod.Get,
            "/api/notifications",
            _s.StudentToken(student)
        );
        var badgeNote = notes
            .GetProperty("items")
            .EnumerateArray()
            .Single(n => n.GetProperty("type").GetString() == nameof(NotificationType.BadgeEarned));
        badgeNote.GetProperty("body").GetString()!.ShouldContain("Buổi học đầu tiên");
    }

    [Fact]
    public async Task CompleteSession_Repeated_DoesNotDoubleCount()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();

        using var again = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/sessions/{session.Id}/complete",
            _s.TutorToken(),
            new { }
        );
        again.IsSuccessStatusCode.ShouldBeFalse();

        (await MeAsync(_s.StudentToken(student))).GetProperty("totalXp").GetInt64().ShouldBe(50);
        (await CountAsync<XpEvent>(e => e.UserId == student)).ShouldBe(1);
    }

    [Fact]
    public async Task Review_AwardsTenXp_AndFirstReviewBadge_OnlyOnce()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        await _s.CompleteSingleSessionAsync(booking);

        await _s.SendOkAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/review",
            _s.StudentToken(student),
            new { rating = 5, comment = "Rất hay" },
            HttpStatusCode.Created
        );
        using var second = await _s.SendAsync(
            HttpMethod.Post,
            $"/api/bookings/{booking}/review",
            _s.StudentToken(student),
            new { rating = 1 }
        );
        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        var me = await MeAsync(_s.StudentToken(student));
        me.GetProperty("totalXp").GetInt64().ShouldBe(60);
        Badge(me, "first_review").GetProperty("earned").GetBoolean().ShouldBeTrue();
        me.GetProperty("recent")
            .EnumerateArray()
            .Select(r => r.GetProperty("kind").GetString())
            .ShouldBe(["ReviewGiven", "SessionCompleted"], ignoreOrder: true);
        (await CountAsync<XpEvent>(e => e.Kind == XpKind.ReviewGiven)).ShouldBe(1);
    }

    [Fact]
    public async Task AutoCompleteJob_AwardsStudentAndTutor_Once()
    {
        var student = await _s.StudentAsync();
        var booking = await _s.BookPaidAsync(student);
        await _s.ConfirmAsync(booking);
        var session = (await _s.BookingAsync(booking)).Sessions.Single();
        Factory.Time.Advance(
            session.EndsAt
                + TimeSpan.FromHours(BookingPolicy.DefaultAutoCompleteAfterHours)
                - Factory.Time.GetUtcNow()
        );

        await using (var scope = Factory.CreateScope())
        {
            (
                await scope
                    .ServiceProvider.GetRequiredService<ISender>()
                    .Send(new AutoCompleteSessionsCommand(), Ct)
            ).ShouldBe(1);
        }

        await using (var scope = Factory.CreateScope())
        {
            (
                await scope
                    .ServiceProvider.GetRequiredService<ISender>()
                    .Send(new AutoCompleteSessionsCommand(), Ct)
            ).ShouldBe(0);
        }

        (await MeAsync(_s.StudentToken(student))).GetProperty("totalXp").GetInt64().ShouldBe(50);
        (await MeAsync(_s.TutorToken())).GetProperty("totalXp").GetInt64().ShouldBe(50);
        (await CountAsync<XpEvent>(e => e.RefId == session.Id)).ShouldBe(2);
    }

    [Fact]
    public async Task ParallelAwards_SameEvent_CountedOnce_OneBadge_OneNotification()
    {
        var student = await _s.StudentAsync();
        var sessionId = Guid.NewGuid();

        var results = await Task.WhenAll(
            Enumerable
                .Range(0, 8)
                .Select(_ =>
                    Task.Run(
                        async () =>
                        {
                            await using var scope = Factory.CreateScope();
                            var sp = scope.ServiceProvider;
                            var result = await sp.GetRequiredService<IUnitOfWork>()
                                .ExecuteInTransactionAsync(
                                    async ct =>
                                    {
                                        var awarded =
                                            await sp.GetRequiredService<IGamificationService>()
                                                .AwardAsync(
                                                    student,
                                                    XpKind.SessionCompleted,
                                                    sessionId,
                                                    ct
                                                );
                                        await sp.GetRequiredService<IAppDbContext>()
                                            .SaveChangesAsync(ct);
                                        return Result<bool>.Success(awarded);
                                    },
                                    Ct
                                );
                            return result.Value;
                        },
                        Ct
                    )
                )
        );

        results.Count(r => r).ShouldBe(1);
        (await CountAsync<XpEvent>(e => e.UserId == student)).ShouldBe(1);
        (await CountAsync<UserBadge>(b => b.UserId == student)).ShouldBe(1);
        (
            await CountAsync<Notification>(n =>
                n.UserId == student && n.Type == NotificationType.BadgeEarned
            )
        ).ShouldBe(1);
        (await MeAsync(_s.StudentToken(student))).GetProperty("totalXp").GetInt64().ShouldBe(50);
    }

    [Fact]
    public async Task Award_InsideFailedTransaction_LeavesNothing_AndLaterAwardWorks()
    {
        var student = await _s.StudentAsync();
        var sessionId = Guid.NewGuid();

        await using (var scope = Factory.CreateScope())
        {
            var sp = scope.ServiceProvider;
            var result = await sp.GetRequiredService<IUnitOfWork>()
                .ExecuteInTransactionAsync(
                    async ct =>
                    {
                        await sp.GetRequiredService<IGamificationService>()
                            .AwardAsync(student, XpKind.SessionCompleted, sessionId, ct);
                        return Result<bool>.Failure(Error.Conflict("test.fail", "rollback"));
                    },
                    Ct
                );
            result.IsFailure.ShouldBeTrue();
        }

        (await CountAsync<XpEvent>(e => e.UserId == student)).ShouldBe(0);
        (await CountAsync<UserBadge>(b => b.UserId == student)).ShouldBe(0);

        await using var scope2 = Factory.CreateScope();
        (
            await scope2
                .ServiceProvider.GetRequiredService<IGamificationService>()
                .AwardAsync(student, XpKind.SessionCompleted, sessionId, Ct)
        ).ShouldBeTrue();
    }

    [Fact]
    public async Task AssignmentKinds_ArePriceCorrect_AndHighScorerComesFromRealScore()
    {
        var student = await _s.StudentAsync();
        var tutor = _s.Tutor.UserId;
        var assignmentId = Guid.NewGuid();

        await using (var scope = Factory.CreateScope())
        {
            var service = scope.ServiceProvider.GetRequiredService<IGamificationService>();
            await service.AwardAsync(student, XpKind.AssignmentSubmitted, assignmentId, Ct);
            await service.AwardAsync(
                student,
                XpKind.AssignmentGraded,
                assignmentId,
                new XpContext(Score: 9.5m),
                Ct
            );
            await service.AwardAsync(
                tutor,
                XpKind.AssignmentGraded,
                assignmentId,
                new XpContext(IsTutor: true, Score: 9.5m),
                Ct
            );
            await scope.ServiceProvider.GetRequiredService<IAppDbContext>().SaveChangesAsync(Ct);
        }

        var me = await MeAsync(_s.StudentToken(student));
        me.GetProperty("totalXp").GetInt64().ShouldBe(50);
        Badge(me, "first_submission").GetProperty("earned").GetBoolean().ShouldBeTrue();
        Badge(me, "high_scorer").GetProperty("earned").GetBoolean().ShouldBeTrue();
        (await MeAsync(_s.TutorToken())).GetProperty("totalXp").GetInt64().ShouldBe(10);
    }

    [Fact]
    public async Task DemoSeed_AwardsXpConsistentWithCompletedSessionsAndReviews_Idempotent()
    {
        await Factory.SeedReferenceDataAsync();
        var options = new SeedOptions
        {
            Demo = true,
            AdminPassword = "QuanTri-test-2026",
            DemoPassword = "DemoTest-2026",
        };
        await RunDemoAsync(options);
        var first = await XpSnapshotAsync();
        await RunDemoAsync(options);
        var second = await XpSnapshotAsync();

        second.ShouldBe(first);
        first.Xp.ShouldBeGreaterThan(0);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var completed = await db.BookingSessions.CountAsync(
            s => s.Status == SessionStatus.Completed,
            Ct
        );
        var reviews = await db.Reviews.CountAsync(Ct);
        (await db.XpEvents.CountAsync(e => e.Kind == XpKind.SessionCompleted, Ct)).ShouldBe(
            completed * 2
        );
        (await db.XpEvents.CountAsync(e => e.Kind == XpKind.ReviewGiven, Ct)).ShouldBe(reviews);
        (await db.UserBadges.CountAsync(Ct)).ShouldBeGreaterThan(0);
        // Seed không gửi thông báo huy hiệu.
        (
            await db.Notifications.CountAsync(n => n.Type == NotificationType.BadgeEarned, Ct)
        ).ShouldBe(0);
    }

    // ---------- Hỗ trợ ----------

    private Task<JsonElement> MeAsync(string token) =>
        _s.SendOkAsync(HttpMethod.Get, "/api/gamification/me", token);

    private static JsonElement Badge(JsonElement me, string code) =>
        me.GetProperty("badges")
            .EnumerateArray()
            .Single(b => b.GetProperty("code").GetString() == code);

    private async Task<int> CountAsync<T>(
        System.Linq.Expressions.Expression<Func<T, bool>> predicate
    )
        where T : class
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Set<T>()
            .CountAsync(predicate, Ct);
    }

    private async Task RunDemoAsync(SeedOptions options)
    {
        await using var scope = Factory.CreateScope();
        var seeder = ActivatorUtilities.CreateInstance<DemoSeeder>(
            scope.ServiceProvider,
            Options.Create(options)
        );
        await seeder.SeedAsync(Ct);
    }

    private async Task<(int Events, long Xp, int Badges)> XpSnapshotAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (
            await db.XpEvents.CountAsync(Ct),
            await db.XpEvents.SumAsync(e => (long)e.Points, Ct),
            await db.UserBadges.CountAsync(Ct)
        );
    }
}
