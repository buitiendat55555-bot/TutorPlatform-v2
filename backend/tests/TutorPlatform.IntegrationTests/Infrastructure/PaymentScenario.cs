using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Payouts;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Catalog;
using TutorPlatform.Domain.Tutors;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Persistence;
using TutorPlatform.IntegrationTests.Tutors;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Dựng kịch bản tiền qua API thật (cùng cách <c>EscrowScenarioTests</c> của Task 4): môn/cấp học, gia sư đã duyệt
/// 200.000đ/giờ (buổi 90 phút = 300.000đ), học viên, admin; đặt lịch → thanh toán IPN/ví → xác nhận → hoàn thành →
/// tiến đồng hồ → job giải ngân. Dùng cho test ví/rút tiền (Task 5) và đối soát (Task 6).
/// </summary>
public sealed class PaymentScenario(ApiFactory factory)
{
    public const decimal SessionAmount = 300_000m;
    public const decimal TutorShare = 270_000m;
    public const decimal Fee = 30_000m;

    private static readonly TimeZoneInfo Vn = TimeZoneInfo.FindSystemTimeZoneById(
        BookingPolicy.TimeZoneId
    );

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly HttpClient _client = factory.CreateClient();
    private Subject _math = null!;
    private GradeLevel _grade = null!;

    public ApiFactory Factory { get; } = factory;

    public TutorProfile Tutor { get; private set; } = null!;

    /// <summary>Môn Toán mặc định (lớp nhóm cần môn gia sư dạy).</summary>
    public Guid MathId => _math.Id;

    /// <summary>Tạo môn, cấp học và gia sư mặc định (gọi sau khi reset CSDL).</summary>
    public async Task InitializeAsync()
    {
        _math = Subject.Create("Toán", "toan");
        _grade = GradeLevel.Create("Lớp 10", "lop-10", 10);
        await SaveAsync(_math, _grade);
        Tutor = await TutorAsync(200_000m);
    }

    public async Task<TutorProfile> TutorAsync(decimal hourlyRate)
    {
        var userId = await Factory.CreateUserAsync(
            $"gs-{Guid.NewGuid():N}@example.com",
            Roles.Tutor,
            "Gia sư Toán"
        );
        var tutor = TutorProfile.Create(userId, hourlyRate, TeachingMode.Online);
        tutor.AddSubject(_math.Id, _grade.Id);
        tutor.ReplaceAvailability(
            Enum.GetValues<DayOfWeek>().Select(d => (d, new TimeOnly(6, 0), new TimeOnly(22, 0)))
        );
        tutor.Approve();
        await SaveAsync(tutor);
        return tutor;
    }

    public Task<Guid> StudentAsync(string fullName = "Học viên") =>
        Factory.CreateUserAsync($"hv-{Guid.NewGuid():N}@example.com", Roles.Student, fullName);

    public Task<Guid> AdminAsync() =>
        Factory.CreateUserAsync($"ad-{Guid.NewGuid():N}@example.com", Roles.Admin, "Quản trị");

    public string StudentToken(Guid student) => Factory.StudentToken(student);

    public string TutorToken(TutorProfile? tutor = null) =>
        Factory.TokenFor((tutor ?? Tutor).UserId, Roles.Tutor);

    public string AdminToken(Guid admin) => Factory.TokenFor(admin, Roles.Admin);

    /// <summary>Đặt lịch 90 phút qua API ⇒ <c>AwaitingPayment</c>; trả id.</summary>
    public async Task<Guid> BookAsync(
        Guid student,
        DateTimeOffset? start = null,
        int weeks = 1,
        TutorProfile? tutor = null,
        string? couponCode = null
    )
    {
        using var response = await PostBookingAsync(student, start, weeks, tutor, couponCode);
        response.StatusCode.ShouldBe(HttpStatusCode.Created, await TextAsync(response));
        return (await TutorApi.ReadAsync(response)).GetProperty("id").GetGuid();
    }

    /// <summary><c>POST /api/bookings</c> (90 phút) trả nguyên response — cho test cần kiểm lỗi.</summary>
    public Task<HttpResponseMessage> PostBookingAsync(
        Guid student,
        DateTimeOffset? start = null,
        int weeks = 1,
        TutorProfile? tutor = null,
        string? couponCode = null
    ) =>
        SendAsync(
            HttpMethod.Post,
            "/api/bookings",
            StudentToken(student),
            new
            {
                tutorId = (tutor ?? Tutor).Id,
                subjectId = _math.Id,
                gradeLevelId = _grade.Id,
                mode = "Online",
                startsAt = start ?? Start(),
                durationMinutes = 90,
                weeks,
                couponCode,
            }
        );

    /// <summary>Đặt lịch rồi trả qua IPN thật ⇒ <c>Pending</c>, tiền ở Escrow học viên (journal Deposit).</summary>
    public async Task<Guid> BookPaidAsync(
        Guid student,
        DateTimeOffset? start = null,
        int weeks = 1,
        TutorProfile? tutor = null,
        string? couponCode = null
    )
    {
        var id = await BookAsync(student, start, weeks, tutor, couponCode);
        await Factory.MarkBookingPaidAsync(id);
        return id;
    }

    /// <summary>Đặt lịch rồi trả bằng số dư ví (journal WalletPayment).</summary>
    public async Task<Guid> BookPaidWithWalletAsync(
        Guid student,
        DateTimeOffset? start = null,
        string? couponCode = null
    )
    {
        var id = await BookAsync(student, start, couponCode: couponCode);
        await ShouldSucceedAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{id}/pay-with-wallet",
                StudentToken(student),
                new { }
            )
        );
        return id;
    }

    public async Task ConfirmAsync(Guid booking, TutorProfile? tutor = null) =>
        await ShouldSucceedAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/confirm",
                TutorToken(tutor),
                new { }
            )
        );

    public async Task RejectAsync(Guid booking, TutorProfile? tutor = null) =>
        await ShouldSucceedAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/reject",
                TutorToken(tutor),
                new { }
            )
        );

    /// <summary>Tiến đồng hồ qua giờ kết thúc buổi duy nhất (nếu chưa) rồi gia sư đánh dấu hoàn thành.</summary>
    public async Task CompleteSingleSessionAsync(Guid booking, TutorProfile? tutor = null)
    {
        var session = (await BookingAsync(booking)).Sessions.Single();
        var after = session.EndsAt.AddMinutes(5);
        if (Factory.Time.GetUtcNow() < after)
        {
            Factory.Time.Advance(after - Factory.Time.GetUtcNow());
        }

        await ShouldSucceedAsync(
            await SendAsync(
                HttpMethod.Post,
                $"/api/bookings/{booking}/sessions/{session.Id}/complete",
                TutorToken(tutor),
                new { }
            )
        );
    }

    /// <summary>Chạy job giải ngân một lần; trả số buổi đã giải ngân.</summary>
    public async Task<int> ReleaseAsync()
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<ISender>()
            .Send(new ReleaseDuePayoutsCommand(), Ct);
    }

    public async Task<Booking> BookingAsync(Guid id)
    {
        await using var scope = Factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<AppDbContext>()
            .Bookings.AsNoTracking()
            .Include(b => b.Sessions)
            .SingleAsync(b => b.Id == id, Ct);
    }

    /// <summary>18:00 giờ VN, ít nhất 2 ngày sau "bây giờ" của đồng hồ giả, cộng thêm <paramref name="days"/> ngày.</summary>
    public DateTimeOffset Start(int days = 0)
    {
        var local = TimeZoneInfo.ConvertTime(Factory.Time.GetUtcNow(), Vn).Date.AddDays(2 + days);
        return new DateTimeOffset(local.AddHours(18), TimeSpan.FromHours(7)).ToUniversalTime();
    }

    public Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string url,
        string token,
        object? body = null
    )
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return _client.SendAsync(request, Ct);
    }

    /// <summary>Gửi request, kiểm mã trạng thái rồi trả JSON (bản sao, dùng được sau khi response bị huỷ).</summary>
    public async Task<JsonElement> SendOkAsync(
        HttpMethod method,
        string url,
        string token,
        object? body = null,
        HttpStatusCode expected = HttpStatusCode.OK
    )
    {
        using var response = await SendAsync(method, url, token, body);
        response.StatusCode.ShouldBe(expected, await TextAsync(response));
        return await TutorApi.ReadAsync(response);
    }

    public static async Task ShouldBeProblemAsync(
        HttpResponseMessage response,
        HttpStatusCode status,
        string? code = null
    )
    {
        using (response)
        {
            response.StatusCode.ShouldBe(status, await TextAsync(response));
            if (code is not null)
            {
                (await AuthApi.ReadProblemCodeAsync(response)).ShouldBe(code);
            }
        }
    }

    public static async Task ShouldSucceedAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.IsSuccessStatusCode.ShouldBeTrue(await TextAsync(response));
        }
    }

    public static Task<string> TextAsync(HttpResponseMessage response) =>
        response.Content.ReadAsStringAsync(Ct);

    private async Task SaveAsync(params object[] entities)
    {
        await using var scope = Factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.AddRange(entities);
        await db.SaveChangesAsync(Ct);
    }
}
