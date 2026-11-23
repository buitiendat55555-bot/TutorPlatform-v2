using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using TutorPlatform.Application.Bookings.Actions;
using TutorPlatform.Application.Bookings.AutoComplete;
using TutorPlatform.Application.Common.Jobs;
using TutorPlatform.Application.Gamification;
using TutorPlatform.Application.Reviews.CreateReview;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.UnitTests.Application.Bookings;

namespace TutorPlatform.UnitTests.Application.Gamification;

/// <summary>Use case hoàn thành buổi, tự hoàn thành và đánh giá gọi cộng XP đúng người, đúng ref.</summary>
public class GamificationWiringTests
{
    private readonly BookingTestContext _ctx = new();
    private readonly TutorProfile _tutor;
    private readonly Guid _studentId;

    public GamificationWiringTests()
    {
        _tutor = _ctx.AddTutor("Gia sư chủ");
        _studentId = _ctx.NewUser("Học viên chủ");
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CompleteSession_AwardsStudentAndTutor_WithSessionRef()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(_ctx.Time.GetUtcNow(), _ctx.Settings.Policy);
        var session = booking.Sessions.Single();
        _ctx.Time.SetUtcNow(session.EndsAt.AddMinutes(10));
        _ctx.SignInAs(_tutor.UserId, BookingTestContext.TutorRole);

        var result = await new CompleteBookingSessionCommandHandler(_ctx.ActionContext()).Handle(
            new CompleteBookingSessionCommand(booking.Id, session.Id),
            Ct
        );

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        _ctx.Gamification.Awards.Count.ShouldBe(2);
        var student = _ctx.Gamification.Awards.Single(a => a.UserId == _studentId);
        student.Kind.ShouldBe(XpKind.SessionCompleted);
        student.RefId.ShouldBe(session.Id);
        student.Context.IsTutor.ShouldBeFalse();
        var tutor = _ctx.Gamification.Awards.Single(a => a.UserId == _tutor.UserId);
        tutor.RefId.ShouldBe(session.Id);
        tutor.Context.IsTutor.ShouldBeTrue();
    }

    [Fact]
    public async Task CompleteSession_DomainRejects_NoAward()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(_ctx.Time.GetUtcNow(), _ctx.Settings.Policy);
        _ctx.SignInAs(_tutor.UserId, BookingTestContext.TutorRole);

        // Buổi chưa kết thúc ⇒ miền từ chối.
        var result = await new CompleteBookingSessionCommandHandler(_ctx.ActionContext()).Handle(
            new CompleteBookingSessionCommand(booking.Id, booking.Sessions.Single().Id),
            Ct
        );

        result.IsFailure.ShouldBeTrue();
        _ctx.Gamification.Awards.ShouldBeEmpty();
    }

    [Fact]
    public async Task AutoComplete_AwardsBoth()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(_ctx.Time.GetUtcNow(), _ctx.Settings.Policy);
        var session = booking.Sessions.Single();
        _ctx.Time.SetUtcNow(session.EndsAt.AddHours(49));

        var completed = await new AutoCompleteSessionsCommandHandler(
            _ctx.BookingRepository,
            _ctx.Db,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.Time,
            _ctx.Settings,
            new JobFailureTracker(_ctx.Time),
            _ctx.Notifier(),
            _ctx.Gamification,
            NullLogger<AutoCompleteSessionsCommandHandler>.Instance
        ).Handle(new AutoCompleteSessionsCommand(), Ct);

        completed.ShouldBe(1);
        _ctx.Gamification.Awards.Select(a => a.UserId)
            .ShouldBe([_studentId, _tutor.UserId], ignoreOrder: true);
        _ctx.Gamification.Awards.ShouldAllBe(a =>
            a.Kind == XpKind.SessionCompleted && a.RefId == session.Id
        );
    }

    [Fact]
    public async Task CreateReview_AwardsReviewXp_WithReviewRef()
    {
        var booking = _ctx.AddBooking(_tutor, _studentId);
        booking.Confirm(_ctx.Time.GetUtcNow(), _ctx.Settings.Policy);
        var session = booking.Sessions.Single();
        _ctx.Time.SetUtcNow(session.EndsAt.AddMinutes(10));
        booking.CompleteSession(session.Id, _ctx.Time.GetUtcNow(), _ctx.Settings.Policy);
        _ctx.TutorRepository.GetForRatingUpdateAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(_tutor);
        _ctx.SignInAs(_studentId, BookingTestContext.StudentRole);

        var result = await new CreateReviewCommandHandler(
            _ctx.BookingRepository,
            _ctx.TutorRepository,
            _ctx.Db,
            _ctx.Executor,
            _ctx.UnitOfWork,
            _ctx.CurrentUser,
            _ctx.Gamification
        ).Handle(new CreateReviewCommand(booking.Id, 5, "Tốt"), Ct);

        result.IsSuccess.ShouldBeTrue(result.Error?.Code);
        var award = _ctx.Gamification.Awards.ShouldHaveSingleItem();
        award.UserId.ShouldBe(_studentId);
        award.Kind.ShouldBe(XpKind.ReviewGiven);
        award.RefId.ShouldBe(result.Value.Id);
    }

    [Fact]
    public async Task GetMine_ReturnsTotals_LevelAndAllBadgesForRole()
    {
        var store = new InMemoryGamificationStore();
        var now = DateTimeOffset.UtcNow;
        for (var i = 0; i < 12; i++)
        {
            await store.TryAddXpAsync(
                XpEvent.Create(
                    _studentId,
                    XpKind.SessionCompleted,
                    50,
                    Guid.NewGuid(),
                    null,
                    now.AddMinutes(i)
                ),
                Ct
            );
        }

        await store.TryAddBadgeAsync(
            UserBadge.Create(_studentId, BadgeCatalog.FirstSession, now),
            Ct
        );
        await store.TryAddXpAsync(
            XpEvent.Create(Guid.NewGuid(), XpKind.ReviewGiven, 10, Guid.NewGuid(), null, now),
            Ct
        );
        _ctx.SignInAs(_studentId, BookingTestContext.StudentRole);

        var result = await new GetMyGamificationQueryHandler(
            store.Db(),
            _ctx.Executor,
            _ctx.CurrentUser
        ).Handle(new GetMyGamificationQuery(), Ct);

        var dto = result.Value;
        dto.TotalXp.ShouldBe(600);
        dto.Level.ShouldBe(3);
        dto.XpIntoLevel.ShouldBe(200);
        dto.XpForNextLevel.ShouldBe(500);
        dto.Recent.Count.ShouldBe(10);
        dto.Badges.Count.ShouldBe(6);
        dto.Badges.ShouldNotContain(b => b.Code.StartsWith("tutor_", StringComparison.Ordinal));
        dto.Badges.Single(b => b.Code == BadgeCatalog.FirstSession).Earned.ShouldBeTrue();
        dto.Badges.Single(b => b.Code == BadgeCatalog.FirstSession).AwardedAt.ShouldNotBeNull();
        dto.Badges.Single(b => b.Code == BadgeCatalog.FiveSessions).Earned.ShouldBeFalse();
        dto.Badges.ShouldAllBe(b => b.Name.Length > 0 && b.Description.Length > 0);
    }

    [Fact]
    public async Task GetMine_Anonymous_Unauthenticated()
    {
        _ctx.CurrentUserId = null;

        var result = await new GetMyGamificationQueryHandler(
            new InMemoryGamificationStore().Db(),
            _ctx.Executor,
            _ctx.CurrentUser
        ).Handle(new GetMyGamificationQuery(), Ct);

        result.IsFailure.ShouldBeTrue();
    }
}
