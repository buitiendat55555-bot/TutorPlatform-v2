using TutorPlatform.Application.Bookings.Queries;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;
using static TutorPlatform.UnitTests.Domain.DomainTestData;

namespace TutorPlatform.UnitTests.Application.Bookings;

public class BookingQueryHandlerTests
{
    private readonly BookingTestContext _ctx = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // ---------- Chi tiết ----------

    [Fact]
    public async Task Get_PartiesAndAdmin_SeeBooking_OthersGetNotFound()
    {
        var tutor = _ctx.AddTutor();
        var student = _ctx.NewUser("Học viên");
        var booking = _ctx.AddBooking(tutor, student, weeks: 2);
        var query = new GetBookingQuery(booking.Id);

        _ctx.SignInAs(student, BookingTestContext.StudentRole);
        var asStudent = await _ctx.GetHandler().Handle(query, Ct);
        asStudent.Value.Sessions.Count.ShouldBe(2);

        _ctx.SignInAs(tutor.UserId, BookingTestContext.TutorRole);
        (await _ctx.GetHandler().Handle(query, Ct)).IsSuccess.ShouldBeTrue();

        _ctx.SignInAs(_ctx.NewUser("Admin"), BookingTestContext.AdminRole);
        (await _ctx.GetHandler().Handle(query, Ct)).IsSuccess.ShouldBeTrue();

        _ctx.SignInAs(_ctx.NewUser("Người lạ"), BookingTestContext.StudentRole);
        var stranger = await _ctx.GetHandler().Handle(query, Ct);
        stranger.Error!.Code.ShouldBe("booking.not_found");

        var otherTutor = _ctx.AddTutor("Gia sư khác");
        _ctx.SignInAs(otherTutor.UserId, BookingTestContext.TutorRole);
        (await _ctx.GetHandler().Handle(query, Ct)).Error!.Type.ShouldBe(ErrorType.NotFound);
    }

    [Fact]
    public async Task Get_Unknown_ReturnsNotFound()
    {
        _ctx.SignInAs(_ctx.NewUser("Học viên"), BookingTestContext.StudentRole);

        var result = await _ctx.GetHandler().Handle(new GetBookingQuery(Guid.CreateVersion7()), Ct);

        result.Error!.Code.ShouldBe("booking.not_found");
    }

    // ---------- Danh sách ----------

    [Fact]
    public async Task List_AsStudent_ReturnsOnlyOwnBookings_WithTutorName()
    {
        var tutor = _ctx.AddTutor("Gia sư X");
        var me = _ctx.NewUser("Tôi");
        var mine = _ctx.AddBooking(tutor, me);
        _ctx.AddBooking(tutor, _ctx.NewUser("Người khác"), start: NextMonday18.AddHours(2));
        _ctx.SignInAs(me, BookingTestContext.StudentRole);

        var page = (await _ctx.ListHandler().Handle(new ListMyBookingsQuery(null, null), Ct)).Value;

        var item = page.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(mine.Id);
        item.CounterpartName.ShouldBe("Gia sư X");
        item.SubjectName.ShouldBe("Toán");
        item.NextSessionStartsAt.ShouldBe(NextMonday18);
        item.SessionCount.ShouldBe(1);
        item.TotalAmount.ShouldBe(300_000m);
        page.TotalCount.ShouldBe(1);
    }

    [Fact]
    public async Task List_DefaultForTutorRole_ReturnsTutorBookings_WithStudentName()
    {
        var tutor = _ctx.AddTutor();
        var booking = _ctx.AddBooking(tutor, _ctx.NewUser("Học viên Y"));
        _ctx.AddBooking(_ctx.AddTutor("Khác"), _ctx.NewUser("Học viên Z"));
        _ctx.SignInAs(tutor.UserId, BookingTestContext.TutorRole);

        var page = (await _ctx.ListHandler().Handle(new ListMyBookingsQuery(null, null), Ct)).Value;

        var item = page.Items.ShouldHaveSingleItem();
        item.Id.ShouldBe(booking.Id);
        item.CounterpartName.ShouldBe("Học viên Y");
    }

    [Fact]
    public async Task List_AsTutorWithoutTutorRole_ReturnsForbidden()
    {
        _ctx.SignInAs(_ctx.NewUser("Học viên"), BookingTestContext.StudentRole);

        var result = await _ctx.ListHandler().Handle(new ListMyBookingsQuery("tutor", null), Ct);

        result.Error!.Code.ShouldBe("booking.tutor_role_required");
        result.Error.Type.ShouldBe(ErrorType.Forbidden);
    }

    [Fact]
    public async Task List_AsTutorWithoutProfile_ReturnsProfileNotFound()
    {
        _ctx.SignInAs(_ctx.NewUser("Gia sư mới"), BookingTestContext.TutorRole);

        var result = await _ctx.ListHandler().Handle(new ListMyBookingsQuery("tutor", null), Ct);

        result.Error!.Code.ShouldBe("tutor.profile_not_found");
    }

    [Fact]
    public async Task List_FiltersByStatus()
    {
        var tutor = _ctx.AddTutor();
        var me = _ctx.NewUser("Tôi");
        var rejected = _ctx.AddBooking(tutor, me);
        rejected.Reject(null);
        var pending = _ctx.AddBooking(tutor, me, start: NextMonday18.AddHours(2));
        _ctx.SignInAs(me, BookingTestContext.StudentRole);

        var page = (
            await _ctx.ListHandler()
                .Handle(new ListMyBookingsQuery("student", BookingStatus.Pending), Ct)
        ).Value;

        page.Items.Select(i => i.Id).ShouldBe([pending.Id]);
        page.Items[0].NextSessionStartsAt.ShouldNotBeNull();
    }

    [Theory]
    [InlineData("admin", true)]
    [InlineData("STUDENT", false)]
    [InlineData("tutor", false)]
    public void ListValidator_ChecksAs(string value, bool invalid)
    {
        new ListMyBookingsQueryValidator()
            .Validate(new ListMyBookingsQuery(value, null))
            .IsValid.ShouldBe(!invalid);
    }
}
