using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Disputes;
using TutorPlatform.Domain.Focus;
using TutorPlatform.Domain.Gamification;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Withdrawals;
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

        first.Users.ShouldBe(1 + SeedData.Students.Count + SeedData.Tutors.Count);
        first.Students.ShouldBe(SeedData.Students.Count);
        first.Tutors.ShouldBe(SeedData.Tutors.Count);
        first.Availabilities.ShouldBeGreaterThan(0);
        first.Bookings.ShouldBe(SeedData.Bookings.Count - SoonSkipped());
        first.Sessions.ShouldBe(SeedData.Bookings.Sum(b => b.Weeks) - SoonSkipped());
        first.Reviews.ShouldBe(6 + SeedData.HistoryBookings.Count); // Đợt 18: mỗi buổi lịch sử một đánh giá
        second.ShouldBe(first);
    }

    [Fact]
    public async Task Demo_SeedsOneUpcomingGroupClass_WithTwoStudents_Idempotent()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        await RunDemoAsync(FullDemo);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var group = await db
            .GroupClasses.Include(g => g.Enrollments)
            .SingleAsync(g => g.Title == DemoSeeder.DemoGroupClassTitle, Ct);
        group.ActiveCount.ShouldBe(2);
        group.Capacity.ShouldBe(4);
        var now = Factory.Time.GetUtcNow();
        group.StartsAt.ShouldBeGreaterThan(now);
        group.StartsAt.ShouldBeLessThanOrEqualTo(now.AddMinutes(90));
    }

    [Fact]
    public async Task Demo_SoonStartOverride_GroupClassAndOneToOneExactMinutes()
    {
        await Factory.SeedReferenceDataAsync();
        var options = FullDemo;
        options.SoonStartInMinutes = 16;
        await RunDemoAsync(options);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = Factory.Time.GetUtcNow();
        var group = await db.GroupClasses.SingleAsync(
            g => g.Title == DemoSeeder.DemoGroupClassTitle,
            Ct
        );
        group.StartsAt.ShouldBe(DemoSeeder.DemoGroupClassStart(now, 16));
        group.StartsAt.ShouldBeGreaterThanOrEqualTo(now.AddMinutes(16));
        group.StartsAt.ShouldBeLessThan(now.AddMinutes(17));

        var soon = await db
            .Bookings.Include(b => b.Sessions)
            .Where(b => b.Status == BookingStatus.Confirmed && b.Sessions.Count == 1)
            .SelectMany(b => b.Sessions)
            .ToListAsync(Ct);
        // Đợt 17: buổi 1-1 bắt đầu đúng như lớp nhóm (không làm tròn lên mốc 30 phút). Thầy Huy rảnh 00:00–23:30.
        // Đợt 19: giờ nào reset cũng có đúng một buổi 1-1, kể cả khi buổi vắt qua nửa đêm.
        var exact = DemoSeeder.SoonExactStart(now, 16)!.Value;
        soon.Count.ShouldBe(1);
        soon.ShouldAllBe(s => s.StartsAt == exact && s.EndsAt == exact.AddMinutes(60));
        exact.ShouldBe(group.StartsAt);
    }

    [Fact]
    public async Task Demo_Dot19_ResetAt2352_OneToOneAndGroupClassStartIn5Minutes_CrossingMidnight()
    {
        await Factory.SeedReferenceDataAsync();
        // Đồng hồ giả chỉ chạy tới: tiến tới 23:52 giờ Việt Nam kế tiếp (16:52Z).
        var current = Factory.Time.GetUtcNow();
        var target = new DateTimeOffset(
            current.Year,
            current.Month,
            current.Day,
            16,
            52,
            0,
            TimeSpan.Zero
        );
        if (target <= current)
        {
            target = target.AddDays(1);
        }
        Factory.Time.Advance(target - current);
        var options = FullDemo;
        options.SoonStartInMinutes = 5;
        await RunDemoAsync(options);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = Factory.Time.GetUtcNow();
        var exact = DemoSeeder.SoonExactStart(now, 5)!.Value;
        exact.ShouldBe(target.AddMinutes(5));
        var group = await db.GroupClasses.SingleAsync(
            g => g.Title == DemoSeeder.DemoGroupClassTitle,
            Ct
        );
        group.StartsAt.ShouldBe(exact);

        var zone = TimeZoneInfo.FindSystemTimeZoneById(BookingPolicy.TimeZoneId);
        var soon = await db
            .Bookings.Include(b => b.Sessions)
            .Where(b => b.Status == BookingStatus.Confirmed && b.Sessions.Count == 1)
            .SelectMany(b => b.Sessions)
            .ToListAsync(Ct);
        var session = soon.ShouldHaveSingleItem();
        session.StartsAt.ShouldBe(exact);
        session.EndsAt.ShouldBe(exact.AddMinutes(60));
        // 23:57 → 00:57 hôm sau: vắt qua nửa đêm.
        TimeZoneInfo
            .ConvertTime(session.EndsAt, zone)
            .Date.ShouldBe(TimeZoneInfo.ConvertTime(session.StartsAt, zone).Date.AddDays(1));
    }

    [Fact]
    public void DemoGroupClassStart_DefaultRoundsToHalfHour_OverrideRoundsToMinute()
    {
        var now = new DateTimeOffset(2026, 12, 4, 13, 7, 30, TimeSpan.Zero);
        DemoSeeder
            .DemoGroupClassStart(now, null)
            .ShouldBe(new DateTimeOffset(2026, 12, 4, 14, 30, 0, TimeSpan.Zero));
        DemoSeeder
            .DemoGroupClassStart(now, 16)
            .ShouldBe(new DateTimeOffset(2026, 12, 4, 13, 24, 0, TimeSpan.Zero));
        DemoSeeder.SoonExactStart(now, null).ShouldBeNull();
        DemoSeeder
            .SoonExactStart(now, 5)
            .ShouldBe(new DateTimeOffset(2026, 12, 4, 13, 13, 0, TimeSpan.Zero));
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
        ).ShouldBe(SeedData.Students.Count + SeedData.Tutors.Count);

        var tutors = await db.TutorProfiles.AsNoTracking().Include(t => t.Subjects).ToListAsync(Ct);
        tutors.Count(t => t.Status == TutorStatus.Approved).ShouldBe(12);
        tutors.Count(t => t.Status == TutorStatus.Pending).ShouldBe(2);
        tutors.Count.ShouldBeInRange(12, 15);
        tutors.ShouldAllBe(t => t.Subjects.Count >= 1 && t.Subjects.Count <= 3);
        tutors.ShouldAllBe(t => t.HourlyRate >= 150_000m && t.HourlyRate <= 500_000m);
        tutors.Where(t => t.TeachingMode != TeachingMode.Online).ShouldAllBe(t => t.Area != null);
    }

    [Fact]
    public async Task Demo_TutorsGetEmbeddedAvatar_ServedAsPng_AndRerunKeepsKey()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);

        Guid profileId;
        string? firstKey;
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tutorEmails = SeedData.Tutors.Select(t => t.Email.ToUpperInvariant()).ToList();
            var keys = await db
                .Users.Where(u => tutorEmails.Contains(u.NormalizedEmail!))
                .Select(u => u.AvatarKey)
                .ToListAsync(Ct);
            keys.Count.ShouldBe(SeedData.Tutors.Count);
            keys.ShouldAllBe(k => k != null && k.StartsWith("avatars/") && k.EndsWith(".png"));
            var lan = await db.Users.SingleAsync(
                u => u.NormalizedEmail == "LAN.NGUYEN@DEMO.TUTORPLATFORM.LOCAL",
                Ct
            );
            firstKey = lan.AvatarKey;
            profileId = (await db.TutorProfiles.SingleAsync(p => p.UserId == lan.Id, Ct)).Id;
        }

        using var response = await Factory
            .CreateClient()
            .GetAsync($"/api/tutors/{profileId}/avatar", Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var bytes = await response.Content.ReadAsByteArrayAsync(Ct);
        bytes
            .AsSpan(0, 8)
            .ToArray()
            .ShouldBe(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });

        await RunDemoAsync(FullDemo);
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (
                await db
                    .Users.Where(u => u.NormalizedEmail == "LAN.NGUYEN@DEMO.TUTORPLATFORM.LOCAL")
                    .Select(u => u.AvatarKey)
                    .SingleAsync(Ct)
            ).ShouldBe(firstKey);
        }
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
        counts.Users.ShouldBe(SeedData.Students.Count + SeedData.Tutors.Count);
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
        page.TotalCount.ShouldBe(1 + SeedData.Students.Count + SeedData.Tutors.Count);
        page.Items.Count(u => u.Roles.Contains("Tutor")).ShouldBe(SeedData.Tutors.Count);
        page.Items.Count(u => u.Roles.Contains("Student")).ShouldBe(SeedData.Students.Count);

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
        approved
            .Count(t => t.IntroVideoUrl != null)
            .ShouldBe(SeedData.Tutors.Count(t => t.Approved && t.IntroVideoUrl != null));
        approved
            .Where(t => t.IntroVideoUrl != null)
            .ShouldAllBe(t => t.IntroVideoUrl!.Contains("youtu"));
        // Ngày nào trong tuần cũng có khung rảnh.
        approved.ShouldAllBe(t => t.Availability.Select(a => a.DayOfWeek).Distinct().Count() == 7);

        var bookings = await db.Bookings.AsNoTracking().Include(b => b.Sessions).ToListAsync(Ct);
        var completed = bookings.Where(b => b.Status == BookingStatus.Completed).ToList();
        // 6 lịch đã học xong + đã giải ngân, 1 lịch hôm qua đang bị khiếu nại (cũng đã hoàn thành).
        completed.Count.ShouldBe(
            SeedData.Bookings.Count(b =>
                b.Outcome is DemoBookingOutcome.Completed or DemoBookingOutcome.Disputed
            )
        );
        completed
            .SelectMany(b => b.Sessions)
            .ShouldAllBe(s => s.Status == SessionStatus.Completed && s.EndsAt < now);
        // Đợt 12: lịch đã diễn ra được "đặt" trước buổi đầu (không phải giờ chạy seed).
        completed.ShouldAllBe(b => b.CreatedAt < b.Sessions.Min(s => s.StartsAt));
        // Đánh giá mẫu ghi ngày sau buổi cuối của lịch, không phải giờ chạy seed.
        var seededReviews = await db.Reviews.AsNoTracking().ToListAsync(Ct);
        seededReviews.ShouldNotBeEmpty();
        seededReviews.ShouldAllBe(r =>
            r.CreatedAt > completed.Single(b => b.Id == r.BookingId).Sessions.Max(s => s.EndsAt)
            && r.CreatedAt < now
        );
        var released = completed
            .Where(b => b.Sessions.All(s => s.PayoutStatus == PayoutStatus.Released))
            .ToList();
        released.Count.ShouldBe(6 + SeedData.HistoryBookings.Count);
        completed
            .Except(released)
            .Single()
            .Sessions.Single()
            .PayoutStatus.ShouldBe(PayoutStatus.Disputed);
        var confirmed = bookings.Single(b =>
            b.Status == BookingStatus.Confirmed && b.Sessions.Count == 4
        );
        var soon = bookings
            .Where(b => b.Status == BookingStatus.Confirmed && b.Sessions.Count == 1)
            .ToList();
        soon.Count.ShouldBe(1 - SoonSkipped());
        soon.SelectMany(b => b.Sessions)
            .ShouldAllBe(s =>
                s.StartsAt > now
                && s.StartsAt <= now.AddHours(2)
                && s.Status == SessionStatus.Scheduled
            );
        confirmed.Sessions.Count.ShouldBe(4);
        confirmed.Sessions.ShouldAllBe(s =>
            s.Status == SessionStatus.Scheduled && s.StartsAt > now
        );
        var pending = bookings.Where(b => b.Status == BookingStatus.Pending).ToList();
        pending.Count.ShouldBe(3);
        pending.SelectMany(b => b.Sessions).ShouldAllBe(s => s.StartsAt > now);

        // Lịch định kỳ phải có nhiều buổi (không có "Định kỳ · 0 buổi" hay 1 buổi).
        bookings
            .Where(b => b.Type == BookingType.Recurring)
            .ShouldAllBe(b => b.Sessions.Count >= 2);

        // Trang chủ gia sư Lan có việc: buổi đã xác nhận trong hôm nay/ngày mai + một yêu cầu chờ xác nhận.
        var lanUserId = await db
            .Users.Where(u => u.Email == SeedData.Withdrawal.Email)
            .Select(u => u.Id)
            .SingleAsync(Ct);
        var lanProfileId = await db
            .TutorProfiles.Where(t => t.UserId == lanUserId)
            .Select(t => t.Id)
            .SingleAsync(Ct);
        var lanBookings = bookings.Where(b => b.TutorProfileId == lanProfileId).ToList();
        lanBookings
            .Where(b => b.Status == BookingStatus.Confirmed)
            .SelectMany(b => b.Sessions)
            .Any(s => s.StartsAt > now && s.StartsAt <= now.AddHours(48))
            .ShouldBeTrue();
        lanBookings.ShouldContain(b => b.Status == BookingStatus.Pending);

        var reviews = await db.Reviews.AsNoTracking().ToListAsync(Ct);
        reviews.Select(r => r.BookingId).ShouldBe(released.Select(b => b.Id), ignoreOrder: true);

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
        ).ShouldBe(SeedData.Tutors.Count(t => t.Approved && t.IntroVideoUrl == null));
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

    [Fact]
    public async Task Demo_Finance_LedgerConsistent_IntegrityOk_AndNotDuplicatedOnSecondRun()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        var first = await FinanceCountsAsync();
        await RunDemoAsync(FullDemo);
        var second = await FinanceCountsAsync();

        second.ShouldBe(first);
        var paidBookings = SeedData.Bookings.Count - SoonSkipped();
        first.Payments.ShouldBe(paidBookings);
        first.Deposits.ShouldBe(paidBookings);
        // Lịch hoàn thành: Lan 3 buổi, Quân 1 buổi, Hương/Duyên/Khoa mỗi người 1 buổi.
        first.Releases.ShouldBe(
            SeedData
                .Bookings.Where(b => b.Outcome == DemoBookingOutcome.Completed)
                .Sum(b => b.Weeks)
        );
        first.OpenDisputes.ShouldBe(1);
        first.RequestedWithdrawals.ShouldBe(1);
        await Factory.ShouldHaveConsistentLedgerAsync();

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (
                await db.Payments.AllAsync(p => p.Status == PaymentStatus.Succeeded, Ct)
            ).ShouldBeTrue();

            // Gia sư Lan: tiền 3 buổi đã giải ngân (sau phí 10%) trừ 200.000đ đang chờ rút.
            var lanUserId = await db
                .Users.Where(u => u.Email == SeedData.Withdrawal.Email)
                .Select(u => u.Id)
                .SingleAsync(Ct);
            var lanProfileId = await db
                .TutorProfiles.Where(t => t.UserId == lanUserId)
                .Select(t => t.Id)
                .SingleAsync(Ct);
            var lanSessions = await db
                .BookingSessions.Where(s =>
                    s.PayoutStatus == PayoutStatus.Released
                    && db.Bookings.Any(b => b.Id == s.BookingId && b.TutorProfileId == lanProfileId)
                )
                .Select(s => s.Amount)
                .ToListAsync(Ct);
            lanSessions.Count.ShouldBe(
                3 + SeedData.HistoryBookings.Count(b => b.TutorEmail == SeedData.Withdrawal.Email)
            );
            var earned = lanSessions.Sum(a => a - PayoutSettings.Default.PlatformFee(a));
            await Factory.ShouldHaveBalancesAsync(
                (LedgerAccountKey.Available(lanUserId), earned - SeedData.Withdrawal.Amount),
                (LedgerAccountKey.WithdrawalHold(lanUserId), SeedData.Withdrawal.Amount)
            );
        }

        // Admin demo thấy kiểm tra toàn vẹn đạt qua API.
        var api = new AuthApi(Factory, Factory.CreateClient());
        using var login = await api.LoginAsync(SeedOptions.DefaultAdminEmail, AdminPassword);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var loginJson = await AuthApi.ReadJsonAsync(login);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/admin/finance/integrity");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            loginJson.RootElement.GetProperty("accessToken").GetString()
        );
        using var response = await api.Client.SendAsync(request, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var report = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        report.GetProperty("ok").GetBoolean().ShouldBeTrue(report.ToString());
    }

    [Fact]
    public async Task Demo_Realtime_ConversationsMessagesNotifications_IdempotentAndVisibleViaApi()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        var first = await RealtimeCountsAsync();
        await RunDemoAsync(FullDemo);
        var second = await RealtimeCountsAsync();

        second.ShouldBe(first);
        first.Conversations.ShouldBe(SeedData.Conversations.Count);
        first.Messages.ShouldBe(SeedData.Conversations.Sum(c => c.Messages.Count));
        // Lịch chờ xác nhận 3 (BookingPaid chưa đọc) + đã xác nhận 3 (BookingPaid + BookingConfirmed, đã đọc) + 4 buổi
        // đã giải ngân (đã đọc) + 3 buổi hoàn thành mới (đã đọc) + 2 thông báo của buổi sắp diễn ra (đã đọc, nếu không bị bỏ qua) + 1 khiếu nại đang mở (chưa đọc) + 1 tin nhắn gia sư chưa đọc.
        // Đợt 8: + 1 thông báo "đã có tóm tắt" của buổi Toán đã xong (chưa đọc).
        // Đợt 18: + 1 thông báo giải ngân (đã đọc) cho mỗi buổi lịch sử.
        first.Notifications.ShouldBe(
            17 + (2 * (1 - SoonSkipped())) + SeedData.HistoryBookings.Count
        );
        first.Unread.ShouldBe(6);

        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            (
                await db.Messages.AllAsync(m => m.Type == Domain.Chat.MessageType.Text, Ct)
            ).ShouldBeTrue();
            var titles = await db.Notifications.Select(n => n.Title).ToListAsync(Ct);
            titles.ShouldAllBe(t => !string.IsNullOrWhiteSpace(t));
        }

        // Gia sư Quân đăng nhập bằng mật khẩu demo: 1 tin chưa đọc trong hội thoại với Khánh Linh, thông báo chưa đọc
        // gồm BookingPaid + NewMessage.
        var api = new AuthApi(Factory, Factory.CreateClient());
        var quan = SeedData.Conversations.Single(c => !c.TutorHasReadAll);
        using var login = await api.LoginAsync(quan.TutorEmail, DemoPassword);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var loginJson = await AuthApi.ReadJsonAsync(login);
        var token = loginJson.RootElement.GetProperty("accessToken").GetString()!;

        var conversations = await GetJsonAsync(api.Client, "/api/conversations", token);
        var item = conversations.GetProperty("items").EnumerateArray().ShouldHaveSingleItem();
        item.GetProperty("unreadCount").GetInt32().ShouldBe(1);
        item.GetProperty("counterpart")
            .GetProperty("fullName")
            .GetString()
            .ShouldBe("Lê Khánh Linh");
        item.GetProperty("lastMessage")
            .GetProperty("preview")
            .GetString()!
            .ShouldStartWith("Dạ em vừa đặt lịch");

        var messages = await GetJsonAsync(
            api.Client,
            $"/api/conversations/{item.GetProperty("id").GetGuid()}/messages",
            token
        );
        messages.GetProperty("items").GetArrayLength().ShouldBe(quan.Messages.Count);

        var unread = await GetJsonAsync(api.Client, "/api/notifications/unread-count", token);
        unread.GetProperty("count").GetInt32().ShouldBe(2);
        var notifications = await GetJsonAsync(api.Client, "/api/notifications", token);
        notifications
            .GetProperty("items")
            .EnumerateArray()
            .Where(n => !n.GetProperty("isRead").GetBoolean())
            .Select(n => n.GetProperty("type").GetString())
            .ShouldBe(["BookingPaid", "NewMessage"], ignoreOrder: true);
    }

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, string url, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private async Task<RealtimeCounts> RealtimeCountsAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return new RealtimeCounts(
            await db.Conversations.CountAsync(Ct),
            await db.Messages.CountAsync(Ct),
            await db.Notifications.CountAsync(Ct),
            await db.Notifications.CountAsync(n => n.ReadAt == null, Ct)
        );
    }

    private sealed record RealtimeCounts(
        int Conversations,
        int Messages,
        int Notifications,
        int Unread
    );

    private async Task<FinanceCounts> FinanceCountsAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return new FinanceCounts(
            await db.Payments.CountAsync(Ct),
            await db.Journals.CountAsync(j => j.Type == JournalType.Deposit, Ct),
            await db.Journals.CountAsync(j => j.Type == JournalType.Release, Ct),
            await db.LedgerEntries.CountAsync(Ct),
            await db.SessionDisputes.CountAsync(d => d.Status == DisputeStatus.Open, Ct),
            await db.Withdrawals.CountAsync(w => w.Status == WithdrawalStatus.Requested, Ct)
        );
    }

    private sealed record FinanceCounts(
        int Payments,
        int Deposits,
        int Releases,
        int Entries,
        int OpenDisputes,
        int RequestedWithdrawals
    );

    /// <summary>1 nếu buổi "sắp diễn ra" bị bỏ qua vì giờ làm tròn rơi sát nửa đêm (ngoài lịch rảnh cả ngày), ngược lại 0.</summary>
    private int SoonSkipped()
    {
        var step = TimeSpan.FromMinutes(30).Ticks;
        var raw = Factory.Time.GetUtcNow().AddMinutes(60).UtcTicks;
        var start = new DateTimeOffset((raw + step - 1) / step * step, TimeSpan.Zero);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(BookingPolicy.TimeZoneId);
        return TimeZoneInfo.ConvertTime(start, zone).TimeOfDay > new TimeSpan(22, 30, 0) ? 1 : 0;
    }

    [Fact]
    public async Task Demo_Dot12_LedgerJournalsDatedByPaymentAndPayout_BalancesFollowThatOrder()
    {
        await Factory.SeedReferenceDataAsync();
        // Đợt 18: mốc lấy TRƯỚC khi seed — bút toán "đúng giờ seed" (trùng giờ nhau, không xét thứ tự) luôn bị loại.
        var now = Factory.Time.GetUtcNow();
        await RunDemoAsync(FullDemo);

        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var releases = await db
            .Journals.AsNoTracking()
            .Where(j => j.Type == JournalType.Release)
            .ToListAsync(Ct);
        releases.ShouldNotBeEmpty();
        // Giải ngân của các buổi đã xong ghi ngày cửa sổ khiếu nại hết hạn, không phải giờ chạy seed.
        releases.ShouldAllBe(j => j.CreatedAt < now);

        var entries = await (
            from e in db.LedgerEntries.AsNoTracking()
            join j in db.Journals.AsNoTracking() on e.JournalId equals j.Id
            select new
            {
                e.AccountId,
                e.Amount,
                e.BalanceAfter,
                j.CreatedAt,
                e.Id,
            }
        ).ToListAsync(Ct);
        // Bút toán lùi ngày (trước giờ seed) là phần đầu sổ của mỗi tài khoản: sắp theo ngày thì số dư cộng dồn từ 0.
        // (Bút toán ghi đúng giờ seed trùng giờ nhau nên không xét thứ tự.) Đợt 18: nhiều buổi lịch sử ⇒ có lúc hai
        // bút toán lùi ngày trùng giờ (hai buổi cùng giải ngân một lúc); trong nhóm trùng giờ thứ tự ghi không xác định
        // được từ ngày, nên kiểm số dư sau cả nhóm là một trong các BalanceAfter của nhóm (bút toán ghi sau cùng).
        foreach (var account in entries.Where(e => e.CreatedAt < now).GroupBy(e => e.AccountId))
        {
            var balance = 0m;
            foreach (var sameTime in account.GroupBy(e => e.CreatedAt).OrderBy(g => g.Key))
            {
                balance += sameTime.Sum(e => e.Amount);
                sameTime.Select(e => e.BalanceAfter).ShouldContain(balance);
            }
        }
    }

    [Fact]
    public async Task Demo_SeedsAiNotesQuizAndFlashcardsPerStudent_Idempotent()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        var first = await AiCountsAsync();
        await RunDemoAsync(FullDemo);
        var second = await AiCountsAsync();

        second.ShouldBe(first);
        first.Notes.ShouldBe(AiDemoData.PerStudent.Sum(s => s.Notes.Count));
        // +1: bài ôn mẫu của buổi Toán đã xong (Đợt 8, DemoSeeder.Lessons).
        first.Quizzes.ShouldBe(AiDemoData.PerStudent.Count + 1);
        // + thẻ ôn các buổi lịch sử của Minh Anh (Đợt 18, SeedData.HistoryLessons).
        first.Decks.ShouldBe(AiDemoData.PerStudent.Count + 1 + SeedData.HistoryLessons.Count);
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (
            await db.LearningDocuments.AllAsync(d => d.Status == DocumentStatus.Pending, Ct)
        ).ShouldBeTrue();
        foreach (var student in AiDemoData.PerStudent)
        {
            student.Quiz.Questions.ShouldAllBe(q =>
                q.Options.Count == 4 && q.CorrectIndex >= 0 && q.CorrectIndex < 4
            );
        }
    }

    [Fact]
    public async Task Demo_Dot8_FinishedMathLesson_HasLectureAndSummary_ReviewJobRunsRightAway()
    {
        await Factory.SeedReferenceDataAsync();
        await RunDemoAsync(FullDemo);
        await RunDemoAsync(FullDemo); // idempotent

        Guid sessionId;
        await using (var scope = Factory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var segments = await db.LectureSegments.ToListAsync(Ct);
            segments.Count.ShouldBe(DemoSeeder.DemoLecture.Count);
            sessionId = segments
                .Select(s => s.BookingSessionId!.Value)
                .Distinct()
                .ShouldHaveSingleItem();
            // Lưu như Whisper + chuẩn hoá thuật ngữ: không còn "đen ta", có Δ và ≥.
            var text = string.Join(' ', segments.Select(s => s.Text));
            text.ShouldNotContain("đen ta", Case.Insensitive);
            text.ShouldContain("Δ ≥");

            var session = await db.BookingSessions.SingleAsync(s => s.Id == sessionId, Ct);
            session.Status.ShouldBe(SessionStatus.Completed);
            var summaries = await db
                .StudyItems.Where(i =>
                    i.Kind == StudyItemKind.Summary && i.BookingId == session.BookingId
                )
                .ToListAsync(Ct);
            summaries.ShouldHaveSingleItem().CreatedAt.ShouldBeGreaterThan(session.EndsAt);
            (await db.FocusSessions.CountAsync(Ct)).ShouldBe(4);
            // Đợt 12: 3 phiên xong được cộng XP như luồng thật (phiên héo thì không), có XpEvent tương ứng.
            var focus = await db
                .FocusSessions.Where(f => f.Status == FocusStatus.Completed)
                .ToListAsync(Ct);
            focus.Count.ShouldBe(3);
            focus.ShouldAllBe(f => f.XpAwarded == FocusRules.CompletedPoints);
            (await db.XpEvents.CountAsync(e => e.Kind == XpKind.FocusCompleted, Ct)).ShouldBe(3);
        }

        // Minh Anh đăng nhập bằng mật khẩu demo và bấm "Tạo bài ôn từ buổi này": chạy được ngay, không cần chuẩn bị.
        Factory.FakeAi.Reset();
        var api = new AuthApi(Factory, Factory.CreateClient());
        using var login = await api.LoginAsync(SeedData.Students[0].Email, DemoPassword);
        using var loginJson = await AuthApi.ReadJsonAsync(login);
        var token = loginJson.RootElement.GetProperty("accessToken").GetString()!;
        using var start = new HttpRequestMessage(HttpMethod.Post, "/api/ai/session-reviews/jobs")
        {
            Content = JsonContent.Create(new { sessionId }),
        };
        start.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var started = await api.Client.SendAsync(start, Ct);
        started.StatusCode.ShouldBe(
            HttpStatusCode.Accepted,
            await started.Content.ReadAsStringAsync(Ct)
        );
        var jobId = (await started.Content.ReadFromJsonAsync<JsonElement>(Ct))
            .GetProperty("id")
            .GetGuid();

        var deadline = DateTime.UtcNow.AddSeconds(30);
        string? step;
        do
        {
            await Task.Delay(50, Ct);
            var job = await GetJsonAsync(
                api.Client,
                $"/api/ai/session-reviews/jobs/{jobId}",
                token
            );
            step = job.GetProperty("step").GetString();
        } while (step is not ("Done" or "Failed") && DateTime.UtcNow < deadline);
        step.ShouldBe("Done");
        // Prompt gửi model có lời giảng đã chuẩn hoá và tóm tắt của buổi.
        Factory.FakeAi.LastMessages![^1].Text.ShouldContain("Vi-ét");
    }

    private async Task<(int Notes, int Quizzes, int Decks)> AiCountsAsync()
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (
            await db.LearningDocuments.CountAsync(Ct),
            await db.StudyItems.CountAsync(i => i.Kind == StudyItemKind.Quiz, Ct),
            await db.StudyItems.CountAsync(i => i.Kind == StudyItemKind.Flashcards, Ct)
        );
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
