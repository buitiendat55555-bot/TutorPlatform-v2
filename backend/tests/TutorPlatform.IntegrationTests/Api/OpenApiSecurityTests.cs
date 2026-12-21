using System.Net;
using System.Text.Json;
using TutorPlatform.IntegrationTests.Infrastructure;

namespace TutorPlatform.IntegrationTests.Api;

/// <summary>
/// Mọi operation trong tài liệu OpenAPI: yêu cầu Bearer đúng khi endpoint cần đăng nhập, không có khi ẩn danh — client
/// sinh từ OpenAPI (web/mobile) dựa vào đây để gắn access token.
/// </summary>
[Collection(DatabaseTestGroup.Name)]
public class OpenApiSecurityTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly HashSet<string> Protected =
    [
        "GET /api/users/me",
        "PUT /api/users/me/avatar",
        "DELETE /api/users/me/avatar",
        "GET /api/users/{id}/avatar",
        "POST /api/auth/logout",
        "POST /api/admin/email/test",
        "PUT /api/devices/push-token",
        "DELETE /api/devices/push-token",
        "GET /api/admin/users",
        "POST /api/admin/users/{id}/lock",
        "POST /api/admin/users/{id}/unlock",
        "GET /api/admin/ai/overview",
        "GET /api/tutors/me/profile",
        "PUT /api/tutors/me/profile",
        "PUT /api/tutors/me/subjects",
        "GET /api/tutors/me/availability",
        "PUT /api/tutors/me/availability",
        "POST /api/tutors/me/certificates",
        "DELETE /api/tutors/me/certificates/{id}",
        "GET /api/tutors/me/certificates/{id}/file",
        "GET /api/admin/tutors",
        "GET /api/admin/tutors/{id}",
        "GET /api/admin/tutors/{id}/certificates/{certId}/file",
        "POST /api/admin/tutors/{id}/approve",
        "POST /api/admin/tutors/{id}/reject",
        "POST /api/bookings",
        "GET /api/bookings",
        "GET /api/bookings/{id}",
        "POST /api/bookings/{id}/confirm",
        "POST /api/bookings/{id}/reject",
        "POST /api/bookings/{id}/cancel",
        "POST /api/bookings/{id}/sessions/{sessionId}/complete",
        "POST /api/bookings/{id}/sessions/{sessionId}/no-show",
        "POST /api/bookings/{id}/review",
        "POST /api/bookings/{id}/payments",
        "POST /api/bookings/{id}/pay-with-wallet",
        "GET /api/payments/{txnRef}",
        "POST /api/bookings/{id}/sessions/{sessionId}/dispute",
        "GET /api/admin/disputes",
        "POST /api/admin/disputes/{id}/resolve",
        "GET /api/wallet",
        "GET /api/wallet/transactions",
        "POST /api/withdrawals",
        "GET /api/withdrawals",
        "POST /api/withdrawals/{id}/cancel",
        "GET /api/admin/withdrawals",
        "GET /api/admin/withdrawals/{id}",
        "POST /api/admin/withdrawals/{id}/approve",
        "POST /api/admin/withdrawals/{id}/reject",
        "GET /api/admin/payments",
        "GET /api/admin/finance/summary",
        "GET /api/admin/finance/trend",
        "GET /api/admin/finance/integrity",
        "POST /api/coupons/validate",
        "GET /api/admin/coupons",
        "POST /api/admin/coupons",
        "PUT /api/admin/coupons/{id}",
        "GET /api/admin/coupons/{id}/redemptions",
        "GET /api/admin/blog",
        "POST /api/admin/blog",
        "GET /api/admin/blog/{id}",
        "PUT /api/admin/blog/{id}",
        "DELETE /api/admin/blog/{id}",
        "POST /api/admin/blog/{id}/publish",
        "POST /api/admin/blog/{id}/unpublish",
        "GET /api/conversations",
        "POST /api/conversations",
        "GET /api/conversations/{id}/messages",
        "POST /api/conversations/{id}/messages",
        "POST /api/conversations/{id}/read",
        "POST /api/conversations/{id}/attachments",
        "GET /api/conversations/{id}/attachments/{attachmentId}",
        "GET /api/ai/status",
        "POST /api/ai/transcriptions",
        "POST /api/ai/homework/read",
        "POST /api/ai/homework/hints",
        "GET /api/ai/homework/hints/progress/{id}",
        "GET /api/ai/conversations",
        "POST /api/ai/conversations",
        "GET /api/ai/conversations/{id}",
        "PATCH /api/ai/conversations/{id}",
        "DELETE /api/ai/conversations/{id}",
        "GET /api/ai/conversations/{id}/messages",
        "POST /api/ai/conversations/{id}/messages",
        "GET /api/ai/documents",
        "POST /api/ai/documents",
        "POST /api/ai/documents/notes",
        "GET /api/ai/documents/{id}",
        "GET /api/ai/documents/{id}/chunks/{chunkId}",
        "GET /api/ai/documents/{id}/file",
        "DELETE /api/ai/documents/{id}",
        "POST /api/ai/quizzes",
        "POST /api/ai/flashcards",
        "POST /api/ai/summaries",
        "POST /api/ai/session-reviews",
        "POST /api/ai/session-reviews/jobs",
        "GET /api/ai/session-reviews/jobs/{id}",
        "GET /api/ai/session-reviews/jobs/latest",
        "POST /api/ai/study-plans",
        "POST /api/ai/tutor-recommendations",
        "GET /api/ai/study-items",
        "GET /api/ai/study-items/{id}",
        "DELETE /api/ai/study-items/{id}",
        "POST /api/ai/study-items/{id}/share",
        "POST /api/ai/study-items/{id}/quiz-attempts",
        "GET /api/notifications",
        "GET /api/notifications/unread-count",
        "POST /api/notifications/{id}/read",
        "POST /api/notifications/read-all",
        "GET /api/gamification/me",
        "GET /api/focus/me",
        "POST /api/focus/sessions",
        "POST /api/focus/sessions/{id}/complete",
        "POST /api/focus/sessions/{id}/wilt",
        "POST /api/bookings/{bookingId}/assignments",
        "GET /api/assignments",
        "GET /api/assignments/{id}",
        "PUT /api/assignments/{id}/submission",
        "POST /api/assignments/{id}/ai-grade",
        "POST /api/assignments/{id}/grade",
        "GET /api/group-classes",
        "GET /api/group-classes/mine",
        "GET /api/group-classes/{id}",
        "POST /api/group-classes",
        "POST /api/group-classes/{id}/enroll",
        "DELETE /api/group-classes/{id}/enroll",
        "POST /api/group-classes/{id}/cancel",
        "GET /api/classroom/sessions/{sessionId}",
        "POST /api/classroom/sessions/{sessionId}/lecture/chunks",
        "GET /api/classroom/sessions/{sessionId}/lecture",
        "POST /api/classroom/sessions/{sessionId}/live-quiz",
        "POST /api/classroom/sessions/{sessionId}/guest-invite",
        "GET /api/classroom/sessions/{sessionId}/guest-invite",
        "DELETE /api/classroom/sessions/{sessionId}/guest-invite",
        "GET /api/quiz-battle/subjects",
        "POST /api/quiz-battle/matches",
        "POST /api/quiz-battle/matches/join",
        "POST /api/quiz-battle/matches/quick",
        "GET /api/quiz-battle/matches/mine",
        "GET /api/quiz-battle/leaderboard",
        "GET /api/admin/quiz-battle/questions",
        "POST /api/admin/quiz-battle/questions",
        "PUT /api/admin/quiz-battle/questions/{id}",
        "POST /api/admin/quiz-battle/questions/{id}/deactivate",
    ];

    /// <summary>Endpoint xác thực ẩn danh — đều có rate limit (429).</summary>
    private static readonly HashSet<string> AnonymousAuth =
    [
        "POST /api/auth/register",
        "POST /api/auth/confirm-email",
        "POST /api/auth/resend-confirmation",
        "POST /api/auth/login",
        "POST /api/auth/google",
        "POST /api/auth/refresh",
        "POST /api/auth/forgot-password",
        "POST /api/auth/reset-password",
        // Đợt 16: khách đổi mã QR lấy token — ẩn danh, dùng chung ngân sách rate limit của nhóm xác thực.
        "POST /api/classroom/guest/join",
        // Đợt 17: trang trình chiếu đổi mã lấy vé chỉ xem — ẩn danh, cùng ngân sách rate limit.
        "POST /api/classroom/guest/present",
    ];

    /// <summary>Dữ liệu công khai (danh mục) — không rate limit riêng.</summary>
    private static readonly HashSet<string> AnonymousPublic =
    [
        "GET /api/config",
        "GET /api/catalog/subjects",
        "GET /api/catalog/grade-levels",
    ];

    /// <summary>Tra cứu gia sư và blog công khai — rate limit policy "public" (429).</summary>
    private static readonly HashSet<string> AnonymousTutorLookup =
    [
        "GET /api/tutors",
        "GET /api/tutors/{id}",
        "GET /api/tutors/{id}/reviews",
        "GET /api/tutors/{id}/busy",
        "GET /api/tutors/{id}/avatar",
        "GET /api/blog",
        "GET /api/blog/{slug}",
    ];

    /// <summary>Callback của cổng thanh toán (VNPay gọi/redirect) — xác thực bằng chữ ký HMAC, không rate limit chặt.</summary>
    private static readonly HashSet<string> AnonymousPaymentCallbacks =
    [
        "GET /api/payments/vnpay/ipn",
        "GET /api/payments/vnpay/return",
    ];

    /// <summary>Endpoint cần đăng nhập có rate limit theo người dùng (429).</summary>
    private static readonly HashSet<string> RateLimitedProtected =
    [
        "POST /api/bookings",
        "POST /api/bookings/{id}/payments",
        "POST /api/bookings/{id}/pay-with-wallet",
        "POST /api/withdrawals",
        "POST /api/coupons/validate",
        "POST /api/conversations",
        "POST /api/conversations/{id}/messages",
        "POST /api/conversations/{id}/attachments",
        "GET /api/gamification/me",
        "GET /api/focus/me",
        "POST /api/focus/sessions",
        "POST /api/focus/sessions/{id}/complete",
        "POST /api/focus/sessions/{id}/wilt",
        "POST /api/bookings/{bookingId}/assignments",
        "GET /api/assignments",
        "GET /api/assignments/{id}",
        "PUT /api/assignments/{id}/submission",
        "POST /api/assignments/{id}/ai-grade",
        "POST /api/assignments/{id}/grade",
        "GET /api/group-classes",
        "GET /api/group-classes/mine",
        "GET /api/group-classes/{id}",
        "POST /api/group-classes",
        "POST /api/group-classes/{id}/enroll",
        "DELETE /api/group-classes/{id}/enroll",
        "POST /api/group-classes/{id}/cancel",
        "GET /api/quiz-battle/subjects",
        "POST /api/quiz-battle/matches",
        "POST /api/quiz-battle/matches/join",
        "POST /api/quiz-battle/matches/quick",
        "GET /api/quiz-battle/matches/mine",
        "GET /api/quiz-battle/leaderboard",
        "POST /api/admin/quiz-battle/questions",
        "PUT /api/admin/quiz-battle/questions/{id}",
        "POST /api/admin/quiz-battle/questions/{id}/deactivate",
    ];

    private static readonly HashSet<string> Anonymous =
    [
        .. AnonymousAuth,
        .. AnonymousPublic,
        .. AnonymousTutorLookup,
        .. AnonymousPaymentCallbacks,
    ];

    private async Task<JsonDocument> ReadDocumentAsync()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/openapi/v1.json", Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
    }

    private static Dictionary<string, JsonElement> Operations(JsonDocument doc)
    {
        var result = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var path in doc.RootElement.GetProperty("paths").EnumerateObject())
        {
            foreach (var op in path.Value.EnumerateObject())
            {
                result[$"{op.Name.ToUpperInvariant()} {path.Name}"] = op.Value;
            }
        }

        return result;
    }

    [Fact]
    public async Task Document_ListsExactlyTheKnownOperations()
    {
        using var doc = await ReadDocumentAsync();

        Operations(doc).Keys.ShouldBe(Protected.Union(Anonymous), ignoreOrder: true);
    }

    [Fact]
    public async Task ProtectedOperations_RequireBearerScheme()
    {
        using var doc = await ReadDocumentAsync();
        var operations = Operations(doc);

        foreach (var key in Protected)
        {
            var op = operations[key];
            op.TryGetProperty("security", out var security).ShouldBeTrue(key);
            var requirement = security.EnumerateArray().ShouldHaveSingleItem();
            requirement
                .EnumerateObject()
                .Select(p => p.Name)
                .ShouldBe(["Bearer"], customMessage: key);
        }
    }

    [Fact]
    public async Task AnonymousOperations_HaveNoSecurityRequirement()
    {
        using var doc = await ReadDocumentAsync();
        var operations = Operations(doc);

        foreach (var key in Anonymous)
        {
            operations[key].TryGetProperty("security", out _).ShouldBeFalse(key);
        }

        // Không có yêu cầu bảo mật toàn cục làm mọi operation (kể cả ẩn danh) đòi token.
        doc.RootElement.TryGetProperty("security", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task ProtectedOperations_Document401()
    {
        using var doc = await ReadDocumentAsync();
        var operations = Operations(doc);

        foreach (var key in Protected)
        {
            operations[key].GetProperty("responses").TryGetProperty("401", out _).ShouldBeTrue(key);
        }
    }

    [Fact]
    public async Task RateLimitedOperations_Document429()
    {
        using var doc = await ReadDocumentAsync();
        var operations = Operations(doc);

        foreach (var key in AnonymousAuth.Union(AnonymousTutorLookup).Union(RateLimitedProtected))
        {
            operations[key].GetProperty("responses").TryGetProperty("429", out _).ShouldBeTrue(key);
        }
    }
}
