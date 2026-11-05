using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Bookings.Abstractions;
using TutorPlatform.Application.Bookings.Actions;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Bookings.Create;
using TutorPlatform.Application.Bookings.Queries;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Tutors.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.UnitTests.Application.Auth;
using TutorPlatform.UnitTests.Domain;

namespace TutorPlatform.UnitTests.Application.Bookings;

/// <summary>
/// CSDL trong bộ nhớ cho handler đặt lịch: hồ sơ gia sư, người dùng, môn/cấp, booking (buổi học lấy từ aggregate).
/// Đồng hồ giả bắt đầu ở <see cref="DomainTestData.Now"/> (thứ Tư 04/11/2026 08:00 giờ VN).
/// </summary>
internal sealed class BookingTestContext
{
    public BookingTestContext()
    {
        Subject = Subject.Create("Toán", "toan");
        Grade = GradeLevel.Create("Lớp 10", "lop-10", 10);

        CurrentUser.UserId.Returns(_ => CurrentUserId);
        CurrentUser
            .IsInRole(Arg.Any<string>())
            .Returns(ci => CurrentRoles.Contains(ci.Arg<string>()));
        Db.Subjects.Returns(_ => new[] { Subject }.AsQueryable());
        Db.GradeLevels.Returns(_ => new[] { Grade }.AsQueryable());
        Db.TutorProfiles.Returns(_ => Profiles.AsQueryable());
        Db.TutorSubjects.Returns(_ => Profiles.SelectMany(p => p.Subjects).AsQueryable());
        Db.TutorAvailabilities.Returns(_ => Profiles.SelectMany(p => p.Availability).AsQueryable());
        Db.Bookings.Returns(_ => Bookings.AsQueryable());
        Db.BookingSessions.Returns(_ => Bookings.SelectMany(b => b.Sessions).AsQueryable());
        Db.When(d => d.Add(Arg.Any<Booking>())).Do(ci => Bookings.Add(ci.Arg<Booking>()));
        Db.Reviews.Returns(_ => Reviews.AsQueryable());
        Db.When(d => d.Add(Arg.Any<Review>())).Do(ci => Reviews.Add(ci.Arg<Review>()));
        Users.Users.Returns(_ => DirectoryUsers.AsQueryable());
        TutorRepository
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(ci => Profiles.Find(p => p.Id == ci.Arg<Guid>()));
        BookingRepository
            .GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(ci => Bookings.Find(b => b.Id == ci.Arg<Guid>()));
    }

    public FakeTimeProvider Time { get; } = new(DomainTestData.Now);

    public Subject Subject { get; }

    public GradeLevel Grade { get; }

    public Guid? CurrentUserId { get; set; }

    public HashSet<string> CurrentRoles { get; } = new(StringComparer.Ordinal);

    public ICurrentUser CurrentUser { get; } = Substitute.For<ICurrentUser>();

    public IAppDbContext Db { get; } = Substitute.For<IAppDbContext>();

    public IUserDirectory Users { get; } = Substitute.For<IUserDirectory>();

    public ITutorProfileRepository TutorRepository { get; } =
        Substitute.For<ITutorProfileRepository>();

    public IBookingRepository BookingRepository { get; } = Substitute.For<IBookingRepository>();

    public PassThroughUnitOfWork UnitOfWork { get; } = new();

    public IQueryExecutor Executor { get; } = new EfQueryExecutor();

    public BookingSettings Settings { get; } = BookingSettings.CreateDefault();

    public List<TutorProfile> Profiles { get; } = [];

    public List<DirectoryUser> DirectoryUsers { get; } = [];

    public List<Booking> Bookings { get; } = [];

    public List<Review> Reviews { get; } = [];

    public Guid NewUser(string fullName, bool disabled = false)
    {
        var id = Guid.CreateVersion7();
        DirectoryUsers.Add(
            new DirectoryUser
            {
                Id = id,
                FullName = fullName,
                Email = $"{id:N}@example.com",
                IsDisabled = disabled,
            }
        );
        return id;
    }

    /// <summary>Gia sư (mặc định đã duyệt, online, 200.000đ/giờ) dạy Toán lớp 10, rảnh thứ Hai 17:00–22:00.</summary>
    public TutorProfile AddTutor(
        string fullName = "Gia sư A",
        TutorStatus status = TutorStatus.Approved,
        TeachingMode mode = TeachingMode.Online,
        bool disabled = false
    )
    {
        var userId = NewUser(fullName, disabled);
        var tutor = TutorProfile.Create(
            userId,
            200_000m,
            mode,
            area: mode == TeachingMode.Online ? null : "Cầu Giấy, Hà Nội"
        );
        tutor.AddSubject(Subject.Id, Grade.Id);
        tutor.ReplaceAvailability([(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(22, 0))]);
        if (status == TutorStatus.Approved)
        {
            tutor.Approve();
        }

        Profiles.Add(tutor);
        return tutor;
    }

    /// <summary>
    /// Booking của <paramref name="studentId"/> với <paramref name="tutor"/> lưu sẵn trong "CSDL"; mặc định đã thanh toán ngay
    /// lúc đặt (<see cref="BookingStatus.Pending"/>), <paramref name="paid"/> = false ⇒ <see cref="BookingStatus.AwaitingPayment"/>.
    /// </summary>
    public Booking AddBooking(
        TutorProfile tutor,
        Guid studentId,
        DateTimeOffset? start = null,
        int weeks = 1,
        bool paid = true
    )
    {
        var booking = Booking.Create(
            studentId,
            tutor,
            Subject.Id,
            Grade.Id,
            BookingMode.Online,
            start ?? DomainTestData.NextMonday18,
            90,
            weeks,
            Time.GetUtcNow(),
            Settings.TimeZone
        );
        if (paid)
        {
            booking.MarkPaid(Time.GetUtcNow());
        }

        Bookings.Add(booking);
        return booking;
    }

    public void SignInAs(Guid userId, string role)
    {
        CurrentUserId = userId;
        CurrentRoles.Clear();
        CurrentRoles.Add(role);
    }

    public CreateBookingCommand CreateCommand(
        TutorProfile tutor,
        DateTimeOffset? start = null,
        int duration = 90,
        int? weeks = null,
        BookingMode mode = BookingMode.Online
    ) =>
        new(
            tutor.Id,
            Subject.Id,
            Grade.Id,
            mode,
            start ?? DomainTestData.NextMonday18,
            duration,
            weeks
        );

    public CreateBookingCommandHandler CreateHandler() =>
        new(
            TutorRepository,
            BookingRepository,
            UnitOfWork,
            Db,
            Users,
            Executor,
            CurrentUser,
            Time,
            Settings
        );

    public GetBookingQueryHandler GetHandler() => new(Db, Users, Executor, CurrentUser);

    public ListMyBookingsQueryHandler ListHandler() => new(Db, Users, Executor, CurrentUser);

    public BookingActionContext ActionContext() =>
        new(BookingRepository, Db, Users, Executor, CurrentUser, Time, Settings);

    public static string StudentRole => Roles.Student;

    public static string TutorRole => Roles.Tutor;

    public static string AdminRole => Roles.Admin;
}
