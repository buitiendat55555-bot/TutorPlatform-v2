using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Reviews;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Identity;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Persistence;

/// <summary>Lưu/đọc entity giai đoạn 2 và các ràng buộc ở CSDL (exclusion constraint D1, unique đánh giá).</summary>
public class Phase2PersistenceTests(ApiFactory factory) : DatabaseTest(factory)
{
    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Subject _subject = null!;
    private GradeLevel _grade = null!;

    [Fact]
    public async Task TutorProfile_RoundTrips_AvailabilityAndCertificates_AndReplaceDeletesOldSlots()
    {
        var tutor = await CreateApprovedTutorAsync();

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var loaded = await db
                .TutorProfiles.Include(t => t.Availability)
                .Include(t => t.Certificates)
                .SingleAsync(t => t.Id == tutor.Id, Ct);

            loaded
                .Availability.ShouldHaveSingleItem()
                .ShouldSatisfyAllConditions(
                    a => a.DayOfWeek.ShouldBe(DayOfWeek.Monday),
                    a => a.StartTime.ShouldBe(new TimeOnly(17, 0)),
                    a => a.EndTime.ShouldBe(new TimeOnly(22, 0))
                );
            loaded.Certificates.ShouldHaveSingleItem().Title.ShouldBe("Bằng cử nhân");

            loaded.ReplaceAvailability([
                (DayOfWeek.Saturday, new TimeOnly(8, 0), new TimeOnly(11, 30)),
                (DayOfWeek.Sunday, new TimeOnly(8, 0), new TimeOnly(10, 0)),
            ]);
            loaded.SetIntroVideo("https://youtu.be/abc");
            loaded.ApplyRating(4.5m, 2);
            await db.SaveChangesAsync(Ct);
        }

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (await db.TutorAvailabilities.CountAsync(Ct)).ShouldBe(2);
            var loaded = await db
                .TutorProfiles.AsNoTracking()
                .SingleAsync(t => t.Id == tutor.Id, Ct);
            loaded.IntroVideoUrl.ShouldBe("https://youtu.be/abc");
            loaded.RatingAverage.ShouldBe(4.5m);
            loaded.ReviewCount.ShouldBe(2);
        }
    }

    [Fact]
    public async Task Booking_RoundTrips_WithSessions_AndEnumsStoredAsText()
    {
        var tutor = await CreateApprovedTutorAsync();
        var student = await CreateUserAsync();
        var booking = NewBooking(tutor, student.Id, NextMonday18(), weeks: 2);
        await SaveAsync(booking);

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var loaded = await db
                .Bookings.Include(b => b.Sessions)
                .SingleAsync(b => b.Id == booking.Id, Ct);
            loaded.Status.ShouldBe(BookingStatus.AwaitingPayment);
            loaded.Sessions.ShouldAllBe(s => s.PayoutStatus == PayoutStatus.Unpaid);
            loaded.Type.ShouldBe(BookingType.Recurring);
            loaded.TotalAmount.ShouldBe(booking.TotalAmount);
            loaded.Sessions.Count.ShouldBe(2);
            loaded.Sessions.ShouldAllBe(s => s.TutorProfileId == tutor.Id);

            loaded.MarkPaid(DateTimeOffset.UtcNow);

            loaded.Confirm(DateTimeOffset.UtcNow);
            await db.SaveChangesAsync(Ct);
        }

        (await ScalarAsync("SELECT status || '/' || type || '/' || mode FROM bookings")).ShouldBe(
            "Confirmed/Recurring/Online"
        );
        (
            await ScalarAsync(
                "SELECT string_agg(DISTINCT payout_status, ',') FROM booking_sessions"
            )
        ).ShouldBe("Held");
        (
            await ScalarAsync("SELECT string_agg(DISTINCT status, ',') FROM booking_sessions")
        ).ShouldBe("Scheduled");
    }

    [Fact]
    public async Task OverlappingScheduledSessions_SameTutor_AreRejectedByExclusionConstraint()
    {
        var tutor = await CreateApprovedTutorAsync();
        var start = NextMonday18();
        await SaveAsync(NewBooking(tutor, (await CreateUserAsync()).Id, start));

        // Học viên khác đặt chồng 30 phút (18:30–20:00 so với 18:00–19:30).
        var secondStudent = await CreateUserAsync();
        var ex = await Should.ThrowAsync<DbUpdateException>(() =>
            SaveAsync(NewBooking(tutor, secondStudent.Id, start.AddMinutes(30)))
        );

        var postgres = ex.InnerException.ShouldBeOfType<PostgresException>();
        postgres.SqlState.ShouldBe(PostgresErrorCodes.ExclusionViolation);
        postgres.ConstraintName.ShouldBe("ex_booking_sessions_tutor_no_overlap");
    }

    [Fact]
    public async Task AdjacentSessions_SameTutor_AreAllowed()
    {
        var tutor = await CreateApprovedTutorAsync();
        var start = NextMonday18();
        await SaveAsync(
            NewBooking(tutor, (await CreateUserAsync()).Id, start, durationMinutes: 90)
        );

        // 19:30–21:00 chạm mép buổi 18:00–19:30: khoảng nửa mở [) không chồng nhau.
        await SaveAsync(
            NewBooking(
                tutor,
                (await CreateUserAsync()).Id,
                start.AddMinutes(90),
                durationMinutes: 90
            )
        );

        (await CountSessionsAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task OverlappingSession_IsAllowed_WhenExistingIsCancelled()
    {
        var tutor = await CreateApprovedTutorAsync();
        var start = NextMonday18();
        var first = NewBooking(tutor, (await CreateUserAsync()).Id, start);
        first.Cancel(BookingParty.Student, null, DateTimeOffset.UtcNow, BookingPolicy.Default);
        await SaveAsync(first);

        await SaveAsync(NewBooking(tutor, (await CreateUserAsync()).Id, start));

        (await CountSessionsAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task CancellingBooking_FreesSlot_ForNewBooking()
    {
        var tutor = await CreateApprovedTutorAsync();
        var start = NextMonday18();
        var first = NewBooking(tutor, (await CreateUserAsync()).Id, start);
        await SaveAsync(first);

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var loaded = await db.Bookings.Include(b => b.Sessions).SingleAsync(Ct);
            loaded.Cancel(BookingParty.Student, null, DateTimeOffset.UtcNow, BookingPolicy.Default);
            await db.SaveChangesAsync(Ct);
        }

        await SaveAsync(NewBooking(tutor, (await CreateUserAsync()).Id, start));
        (await CountSessionsAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task OverlappingSessions_DifferentTutors_AreAllowed()
    {
        var start = NextMonday18();
        await SaveAsync(
            NewBooking(await CreateApprovedTutorAsync(), (await CreateUserAsync()).Id, start)
        );
        await SaveAsync(
            NewBooking(await CreateApprovedTutorAsync(), (await CreateUserAsync()).Id, start)
        );

        (await CountSessionsAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task SecondReview_ForSameBooking_IsRejectedByUniqueIndex()
    {
        var tutor = await CreateApprovedTutorAsync();
        var student = await CreateUserAsync();
        // Tạo lịch với "now" lùi về quá khứ để buổi học đã kết thúc → hoàn thành được ngay.
        var now = DateTimeOffset.UtcNow;
        var start = PreviousMonday18(now);
        var booking = Booking.Create(
            student.Id,
            tutor,
            _subject.Id,
            _grade.Id,
            BookingMode.Online,
            start,
            90,
            1,
            start.AddDays(-1),
            Vn
        );
        booking.MarkPaid(start.AddDays(-1));
        booking.Confirm(start.AddDays(-1));
        booking.CompleteSession(booking.Sessions.Single().Id, now);
        await SaveAsync(booking);
        await SaveAsync(Review.Create(booking, student.Id, 5, "Tốt"));

        var ex = await Should.ThrowAsync<DbUpdateException>(() =>
            SaveAsync(Review.Create(booking, student.Id, 4, null))
        );

        ex.InnerException.ShouldBeOfType<PostgresException>()
            .SqlState.ShouldBe(PostgresErrorCodes.UniqueViolation);
    }

    [Fact]
    public async Task UserDirectory_ReadsNames_AndComposesWithAppQueries()
    {
        var tutor = await CreateApprovedTutorAsync("Trần Thị Gia Sư");
        var other = await CreateUserAsync("Lê Văn Khác");

        await using var scope = Factory.CreateScope();
        var directory = scope.ServiceProvider.GetRequiredService<IUserDirectory>();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<IQueryExecutor>();

        var byIds = await directory.GetByIdsAsync([tutor.UserId, other.Id, Guid.NewGuid()], Ct);
        byIds.Count.ShouldBe(2);
        byIds[other.Id].FullName.ShouldBe("Lê Văn Khác");
        byIds[other.Id].Email.ShouldBe(other.Email);
        (await directory.GetByIdsAsync([], Ct)).ShouldBeEmpty();

        // Ghép hồ sơ gia sư với tên người dùng trong một truy vấn (cho tìm kiếm theo tên ở task sau).
        var names = await executor.ToListAsync(
            db.TutorProfiles.Join(
                    directory.Users,
                    t => t.UserId,
                    u => u.Id,
                    (t, u) => new { t.Id, u.FullName }
                )
                .Where(x => x.FullName.Contains("Gia Sư")),
            Ct
        );
        names.ShouldHaveSingleItem().Id.ShouldBe(tutor.Id);
    }

    public override async ValueTask InitializeAsync()
    {
        await base.InitializeAsync();
        _subject = Subject.Create("Toán", "toan");
        _grade = GradeLevel.Create("THPT", "thpt", 3);
        await SaveAsync(_subject, _grade);
    }

    private Booking NewBooking(
        TutorProfile tutor,
        Guid studentId,
        DateTimeOffset start,
        int durationMinutes = 90,
        int weeks = 1
    ) =>
        Booking.Create(
            studentId,
            tutor,
            _subject.Id,
            _grade.Id,
            BookingMode.Online,
            start,
            durationMinutes,
            weeks,
            DateTimeOffset.UtcNow,
            Vn
        );

    /// <summary>Thứ Hai 18:00 giờ Việt Nam gần nhất cách hiện tại ít nhất 2 ngày (trong khung rảnh 17–22h).</summary>
    private static DateTimeOffset NextMonday18()
    {
        var local = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Vn).Date.AddDays(2);
        while (local.DayOfWeek != DayOfWeek.Monday)
        {
            local = local.AddDays(1);
        }

        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7));
    }

    private static DateTimeOffset PreviousMonday18(DateTimeOffset now)
    {
        var local = TimeZoneInfo.ConvertTime(now, Vn).Date.AddDays(-1);
        while (local.DayOfWeek != DayOfWeek.Monday)
        {
            local = local.AddDays(-1);
        }

        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7));
    }

    private async Task<TutorProfile> CreateApprovedTutorAsync(string fullName = "Gia sư")
    {
        var user = await CreateUserAsync(fullName);
        var tutor = TutorProfile.Create(user.Id, 200_000m, TeachingMode.Online);
        tutor.AddSubject(_subject.Id, _grade.Id);
        tutor.ReplaceAvailability([(DayOfWeek.Monday, new TimeOnly(17, 0), new TimeOnly(22, 0))]);
        tutor.AddCertificate(
            "Bằng cử nhân",
            $"certificates/{Guid.NewGuid():N}.pdf",
            "bang.pdf",
            "application/pdf",
            1234,
            DateTimeOffset.UtcNow
        );
        tutor.Approve();
        await SaveAsync(tutor);
        return tutor;
    }

    private async Task<AppUser> CreateUserAsync(string fullName = "Học viên")
    {
        var email = $"{Guid.NewGuid():N}@example.test";
        var user = new AppUser
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = fullName,
        };
        await SaveAsync(user);
        return user;
    }

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }

    private async Task<long> CountSessionsAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.BookingSessions.LongCountAsync(Ct);
    }

    private async Task<string> ScalarAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Factory.ConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        return (string)(await command.ExecuteScalarAsync(Ct))!;
    }
}
