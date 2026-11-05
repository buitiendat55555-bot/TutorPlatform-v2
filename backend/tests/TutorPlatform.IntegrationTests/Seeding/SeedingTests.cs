using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.Infrastructure.Persistence.Seeding;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Seeding;

public class SeedingTests(ApiFactory factory) : DatabaseTest(factory)
{
    // Chỉ dùng trong test; giá trị thật đặt bằng user-secrets.
    private const string AdminPassword = "QuanTri-test-2026";
    private const string DemoPassword = "DemoTest-2026";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static SeedOptions FullDemo =>
        new()
        {
            Demo = true,
            AdminPassword = AdminPassword,
            DemoPassword = DemoPassword,
        };

    [Fact]
    public async Task ReferenceData_RunTwice_IsIdempotent()
    {
        await Factory.SeedReferenceDataAsync();
        var first = await CountsAsync();
        await Factory.SeedReferenceDataAsync();
        var second = await CountsAsync();

        first.Roles.ShouldBe(3);
        first.Subjects.ShouldBe(SeedData.Subjects.Count);
        first.GradeLevels.ShouldBe(SeedData.GradeLevels.Count);
        second.ShouldBe(first);
    }

    [Fact]
    public async Task ReferenceData_HasExpectedCatalog()
    {
        await Factory.SeedReferenceDataAsync();

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var subjects = await db.Subjects.Select(s => s.Slug).ToListAsync(Ct);
        var grades = await db
            .GradeLevels.OrderBy(g => g.SortOrder)
            .Select(g => g.Name)
            .ToListAsync(Ct);

        subjects.ShouldContain("toan");
        subjects.ShouldContain("ielts");
        subjects.ShouldContain("lap-trinh");
        subjects.Count.ShouldBe(12);
        grades.ShouldBe([
            "Tiểu học",
            "THCS",
            "THPT",
            "Luyện thi đại học",
            "Đại học",
            "Người đi làm",
        ]);
    }

    [Fact]
    public async Task Demo_RunTwice_DoesNotDuplicateUsersOrProfiles()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        var first = await CountsAsync();
        await RunDemoAsync(FullDemo);
        var second = await CountsAsync();

        first.Users.ShouldBe(10);
        first.Students.ShouldBe(3);
        first.Tutors.ShouldBe(6);
        first.Availabilities.ShouldBeGreaterThan(0);
        first.Bookings.ShouldBe(SeedData.Bookings.Count);
        first.Sessions.ShouldBe(SeedData.Bookings.Sum(b => b.Weeks));
        first.Reviews.ShouldBe(3);
        second.ShouldBe(first);
    }

    [Fact]
    public async Task Demo_CreatesConfirmedAccounts_AndApprovedTutorsWithSubjects()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.Users.AllAsync(u => u.EmailConfirmed, Ct)).ShouldBeTrue();
        (
            await db.Users.CountAsync(u => u.Email!.EndsWith("@demo.tutorplatform.local"), Ct)
        ).ShouldBe(9);

        var tutors = await db.TutorProfiles.AsNoTracking().Include(t => t.Subjects).ToListAsync(Ct);
        tutors.Count(t => t.Status == TutorStatus.Approved).ShouldBe(4);
        tutors.Count(t => t.Status == TutorStatus.Pending).ShouldBe(2);
        tutors.ShouldAllBe(t => t.Subjects.Count >= 1 && t.Subjects.Count <= 3);
        tutors.ShouldAllBe(t => t.HourlyRate >= 150_000m && t.HourlyRate <= 500_000m);
        tutors.Where(t => t.TeachingMode != TeachingMode.Online).ShouldAllBe(t => t.Area != null);
    }

    [Fact]
    public async Task Demo_WithoutPasswords_CreatesNoUsers_AndDoesNotThrow()
    {
        await Factory.SeedReferenceDataAsync();

        await RunDemoAsync(new SeedOptions { Demo = true });

        (await CountsAsync()).Users.ShouldBe(0);
    }

    [Fact]
    public async Task Demo_WithoutAdminPassword_SkipsOnlyAdmin()
    {
        await Factory.SeedReferenceDataAsync();

        await RunDemoAsync(new SeedOptions { Demo = true, DemoPassword = DemoPassword });

        var counts = await CountsAsync();
        counts.Users.ShouldBe(9);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (
            await db.Users.AnyAsync(u => u.Email == SeedOptions.DefaultAdminEmail, Ct)
        ).ShouldBeFalse();
    }

    [Fact]
    public async Task Demo_DoesNotLogPasswords()
    {
        await Factory.SeedReferenceDataAsync();
        Factory.Logs.Clear();

        await RunDemoAsync(FullDemo);
        await RunDemoAsync(new SeedOptions { Demo = true });

        Factory.Logs.Events.ShouldNotBeEmpty();
        Factory.Logs.Events.ShouldAllBe(e =>
            !e.RenderMessage(null).Contains(AdminPassword)
            && !e.RenderMessage(null).Contains(DemoPassword)
        );
    }

    [Fact]
    public async Task Demo_ExistingAccountWithOtherRole_IsNotPromotedToAdmin()
    {
        await Factory.SeedReferenceDataAsync();
        await Factory.CreateUserAsync(SeedOptions.DefaultAdminEmail, "Student");

        await RunDemoAsync(FullDemo);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var adminRoleId = await db
            .Roles.Where(r => r.Name == "Admin")
            .Select(r => r.Id)
            .SingleAsync(Ct);
        (await db.UserRoles.AnyAsync(ur => ur.RoleId == adminRoleId, Ct)).ShouldBeFalse();
    }

    [Fact]
    public async Task SeededAdmin_CanLogIn_AndListAllTenUsers()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        var api = new AuthApi(Factory, Factory.CreateClient());

        using var login = await api.LoginAsync(SeedOptions.DefaultAdminEmail, AdminPassword);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var loginJson = await AuthApi.ReadJsonAsync(login);
        var token = loginJson.RootElement.GetProperty("accessToken").GetString();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/users?pageSize=100");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await api.Client.SendAsync(request, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var page = (
            await response.Content.ReadFromJsonAsync<PagedResult<UserSummaryDto>>(
                JsonSerializerOptions.Web,
                Ct
            )
        )!;
        page.TotalCount.ShouldBe(10);
        page.Items.Count(u => u.Roles.Contains("Tutor")).ShouldBe(6);
        page.Items.Count(u => u.Roles.Contains("Student")).ShouldBe(3);

        // Học viên demo đăng nhập được bằng mật khẩu demo.
        var student = page.Items.First(u => u.Roles.Contains("Student"));
        (await api.LoginAsync(student.Email, DemoPassword)).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Demo_SeedsAvailabilityVideoBookingsAndConsistentRatings()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);

        var now = Factory.Time.GetUtcNow();
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var approved = await db
            .TutorProfiles.AsNoTracking()
            .Include(t => t.Availability)
            .Where(t => t.Status == TutorStatus.Approved)
            .ToListAsync(Ct);
        approved.ShouldAllBe(t => t.Availability.Count > 0);
        approved.ShouldAllBe(t => t.IntroVideoUrl != null && t.IntroVideoUrl.Contains("youtu"));
        // Ngày nào trong tuần cũng có khung rảnh.
        approved.ShouldAllBe(t => t.Availability.Select(a => a.DayOfWeek).Distinct().Count() == 7);

        var bookings = await db.Bookings.AsNoTracking().Include(b => b.Sessions).ToListAsync(Ct);
        var completed = bookings.Where(b => b.Status == BookingStatus.Completed).ToList();
        completed.Count.ShouldBe(3);
        completed
            .SelectMany(b => b.Sessions)
            .ShouldAllBe(s => s.Status == SessionStatus.Completed && s.EndsAt < now);
        var confirmed = bookings.Single(b => b.Status == BookingStatus.Confirmed);
        confirmed.Sessions.Count.ShouldBe(4);
        confirmed.Sessions.ShouldAllBe(s =>
            s.Status == SessionStatus.Scheduled && s.StartsAt > now
        );
        var pending = bookings.Where(b => b.Status == BookingStatus.Pending).ToList();
        pending.Count.ShouldBe(2);
        pending.SelectMany(b => b.Sessions).ShouldAllBe(s => s.StartsAt > now);

        var reviews = await db.Reviews.AsNoTracking().ToListAsync(Ct);
        reviews.Select(r => r.BookingId).ShouldBe(completed.Select(b => b.Id), ignoreOrder: true);

        // Điểm trên hồ sơ khớp aggregate bảng đánh giá (Lan: 5 + 4 → 4,5; Quân: 5).
        var tutors = await db.TutorProfiles.AsNoTracking().ToListAsync(Ct);
        foreach (var tutor in tutors)
        {
            var own = reviews.Where(r => r.TutorProfileId == tutor.Id).ToList();
            tutor.ReviewCount.ShouldBe(own.Count);
            tutor.RatingAverage.ShouldBe(
                own.Count == 0 ? 0m : Math.Round((decimal)own.Average(r => r.Rating), 2)
            );
        }

        tutors.Select(t => t.RatingAverage).ShouldContain(4.5m);
    }

    [Fact]
    public async Task Demo_SecondRun_RestoresMissingAvailabilityAndVideo_WithoutDuplicatingBookings()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        var first = await CountsAsync();

        // Mô phỏng CSDL seed từ giai đoạn 1 (hồ sơ chưa có lịch rảnh/video).
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tutor = await db
                .TutorProfiles.Include(t => t.Availability)
                .FirstAsync(t => t.IntroVideoUrl != null, Ct);
            tutor.ReplaceAvailability([]);
            tutor.SetIntroVideo(null);
            await db.SaveChangesAsync(Ct);
        }

        await RunDemoAsync(FullDemo);

        (await CountsAsync()).ShouldBe(first);
        await using var check = Factory.CreateScope();
        var checkDb = check.ServiceProvider.GetRequiredService<AppDbContext>();
        (
            await checkDb.TutorProfiles.CountAsync(
                t => t.Status == TutorStatus.Approved && t.IntroVideoUrl == null,
                Ct
            )
        ).ShouldBe(0);
    }

    [Fact]
    public async Task Demo_PublicApi_ShowsSeededRatingAndReviews()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        using var client = Factory.CreateClient();

        var page = await client.GetFromJsonAsync<JsonElement>("/api/tutors?sort=rating", Ct);
        var top = page.GetProperty("items")[0];
        top.GetProperty("ratingAverage").GetDecimal().ShouldBeGreaterThan(0m);
        var id = top.GetProperty("id").GetGuid();

        var detail = await client.GetFromJsonAsync<JsonElement>($"/api/tutors/{id}", Ct);
        var count = detail.GetProperty("reviewCount").GetInt32();
        count.ShouldBeGreaterThan(0);
        detail.GetProperty("availability").GetArrayLength().ShouldBeGreaterThan(0);

        var reviews = await client.GetFromJsonAsync<JsonElement>($"/api/tutors/{id}/reviews", Ct);
        reviews.GetProperty("totalCount").GetInt32().ShouldBe(count);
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

    private async Task<Counts> CountsAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return new Counts(
            await db.Roles.CountAsync(Ct),
            await db.Subjects.CountAsync(Ct),
            await db.GradeLevels.CountAsync(Ct),
            await db.Users.CountAsync(Ct),
            await db.StudentProfiles.CountAsync(Ct),
            await db.TutorProfiles.CountAsync(Ct),
            await db.TutorSubjects.CountAsync(Ct),
            await db.TutorAvailabilities.CountAsync(Ct),
            await db.Bookings.CountAsync(Ct),
            await db.BookingSessions.CountAsync(Ct),
            await db.Reviews.CountAsync(Ct)
        );
    }

    private sealed record Counts(
        int Roles,
        int Subjects,
        int GradeLevels,
        int Users,
        int Students,
        int Tutors,
        int TutorSubjects,
        int Availabilities,
        int Bookings,
        int Sessions,
        int Reviews
    );
}
