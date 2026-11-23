namespace TutorPlatform.Api.Infrastructure;

/// <summary>
/// Header bảo mật cho mọi response: chống đoán MIME (<c>nosniff</c>), chống nhúng iframe (clickjacking), không gửi
/// Referer (URL có thể chứa token). Response xác thực và thông tin tài khoản thêm <c>Cache-Control: no-store</c> để
/// token/thông tin cá nhân không nằm lại trong cache trình duyệt/proxy.
/// Ghi trong <c>OnStarting</c> vì exception handler xoá header của response khi xử lý lỗi.
/// </summary>
public static class SecurityHeaders
{
    private static readonly PathString[] NoStorePaths =
    [
        "/api/auth",
        "/api/users/me",
        // Hồ sơ gia sư, bằng cấp (dữ liệu cá nhân).
        "/api/tutors/me",
        "/api/admin/tutors",
        // Lịch đặt (tên, lịch học, tiền của người dùng).
        "/api/bookings",
        // Tiền: ví, lịch sử giao dịch, rút tiền (số tài khoản ngân hàng), đối soát admin.
        "/api/payments",
        "/api/wallet",
        "/api/withdrawals",
        "/api/admin/withdrawals",
        "/api/admin/finance",
        "/api/admin/payments",
        "/api/admin/disputes",
        // Chat: hội thoại, tin nhắn, đính kèm (dữ liệu cá nhân).
        "/api/conversations",
        // Thông báo (nội dung lịch đặt, tiền, tin nhắn).
        "/api/notifications",
        // Phòng học: link phòng dự phòng, ICE/TURN credential.
        "/api/classroom",
        // Trợ giảng AI: hội thoại, tài liệu, quiz/flashcard (nội dung học tập riêng tư) và tổng quan AI của admin.
        "/api/ai",
        "/api/admin/ai",
        // Danh sách người dùng (email, họ tên) của admin.
        "/api/admin/users",
        // Mọi nhóm quản trị (hiện có và sẽ thêm): dữ liệu người dùng/tiền/nội dung chưa công bố.
        "/api/admin",
        // Bài tập (đề, bài nộp, điểm), game hoá (XP, huy hiệu), mã giảm giá, Quiz Battle, token thiết bị push.
        "/api/assignments",
        "/api/gamification",
        "/api/coupons",
        "/api/quiz-battle",
        "/api/devices",
    ];

    /// <summary>Đặt NGOÀI CÙNG pipeline để áp cho cả response lỗi, 401/403, 429.</summary>
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app) =>
        app.Use(
            (context, next) =>
            {
                context.Response.OnStarting(
                    static state =>
                    {
                        var ctx = (HttpContext)state;
                        var headers = ctx.Response.Headers;
                        headers.XContentTypeOptions = "nosniff";
                        headers.XFrameOptions = "DENY";
                        headers["Referrer-Policy"] = "no-referrer";
                        if (IsNoStore(ctx.Request.Path))
                        {
                            // Giữ chỉ thị đã có (vd. SSE đặt "no-cache"), chỉ bổ sung no-store.
                            var existing = headers.CacheControl.ToString();
                            headers.CacheControl =
                                string.IsNullOrEmpty(existing) ? "no-store"
                                : existing.Contains("no-store", StringComparison.OrdinalIgnoreCase)
                                    ? existing
                                : existing + ", no-store";
                        }

                        return Task.CompletedTask;
                    },
                    context
                );
                return next(context);
            }
        );

    public static bool IsNoStore(PathString path) =>
        Array.Exists(
            NoStorePaths,
            p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase)
        );
}
