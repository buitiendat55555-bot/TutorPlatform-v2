using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using TutorPlatform.Api.Resources;

namespace TutorPlatform.Api.Infrastructure;

/// <summary>Giới hạn tần suất cho nhóm endpoint xác thực (mục <c>RateLimiting:Auth</c>).</summary>
public sealed class AuthRateLimitOptions
{
    public const string SectionName = "RateLimiting:Auth";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất riêng cho <c>POST /api/auth/refresh</c> (mục <c>RateLimiting:Refresh</c>) theo IP: rộng hơn đăng nhập
/// (mặc định 60/phút) vì web gọi refresh mỗi lần mở tab/tải trang và mỗi 15 phút; refresh token là chuỗi ngẫu nhiên
/// 256 bit nên không cần ngân sách chặt như dò mật khẩu, và không ăn chung ngân sách với login.
/// </summary>
public sealed class RefreshRateLimitOptions
{
    public const string SectionName = "RateLimiting:Refresh";

    public int PermitLimit { get; set; } = 60;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất cho dữ liệu công khai đọc nặng (tìm kiếm, hồ sơ gia sư — mục <c>RateLimiting:Public</c>): đủ rộng
/// cho người dùng thật, chặn thu thập dữ liệu hàng loạt.
/// </summary>
public sealed class PublicRateLimitOptions
{
    public const string SectionName = "RateLimiting:Public";

    public int PermitLimit { get; set; } = 120;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất đặt lịch (<c>POST /api/bookings</c>, mục <c>RateLimiting:BookingCreate</c>) theo người dùng (fallback IP):
/// chặn spam lịch chờ chiếm khung rảnh của gia sư.
/// </summary>
public sealed class BookingCreateRateLimitOptions
{
    public const string SectionName = "RateLimiting:BookingCreate";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất tạo thanh toán (<c>POST /api/bookings/{id}/payments</c>, <c>pay-with-wallet</c>; mục
/// <c>RateLimiting:PaymentCreate</c>) theo người dùng: chặn spam tạo giao dịch/URL cổng.
/// </summary>
public sealed class PaymentCreateRateLimitOptions
{
    public const string SectionName = "RateLimiting:PaymentCreate";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất tạo yêu cầu rút tiền (<c>POST /api/withdrawals</c>, mục <c>RateLimiting:WithdrawalCreate</c>) theo
/// người dùng: chặn dò/spam yêu cầu rút.
/// </summary>
public sealed class WithdrawalCreateRateLimitOptions
{
    public const string SectionName = "RateLimiting:WithdrawalCreate";

    public int PermitLimit { get; set; } = 5;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất theo IP cho callback cổng thanh toán (IPN, return URL, trang cổng giả lập — mục
/// <c>RateLimiting:PaymentCallback</c>): rộng (mặc định 300/phút) vì VNPay gọi lại IPN nhiều lần, đủ chặn dò chữ ký hàng loạt.
/// </summary>
public sealed class PaymentCallbackRateLimitOptions
{
    public const string SectionName = "RateLimiting:PaymentCallback";

    public int PermitLimit { get; set; } = 300;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất kiểm mã giảm giá (<c>POST /api/coupons/validate</c>, mục <c>RateLimiting:CouponValidate</c>) theo
/// người dùng: chặn dò mã hàng loạt.
/// </summary>
public sealed class CouponValidateRateLimitOptions
{
    public const string SectionName = "RateLimiting:CouponValidate";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất mở khiếu nại (<c>POST /api/bookings/{id}/sessions/{sessionId}/dispute</c>, mục
/// <c>RateLimiting:DisputeCreate</c>) theo người dùng.
/// </summary>
public sealed class DisputeCreateRateLimitOptions
{
    public const string SectionName = "RateLimiting:DisputeCreate";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất mở hội thoại chat (<c>POST /api/conversations</c>, mục <c>RateLimiting:ChatConversationCreate</c>) theo
/// người dùng: chặn dò/spam mở hội thoại hàng loạt.
/// </summary>
public sealed class ChatConversationCreateRateLimitOptions
{
    public const string SectionName = "RateLimiting:ChatConversationCreate";

    public int PermitLimit { get; set; } = 20;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>
/// Giới hạn tần suất tải đính kèm chat (<c>POST /api/conversations/{id}/attachments</c>, mục
/// <c>RateLimiting:ChatAttachmentUpload</c>) theo người dùng: chặn lấp đầy ổ đĩa.
/// </summary>
public sealed class ChatAttachmentUploadRateLimitOptions
{
    public const string SectionName = "RateLimiting:ChatAttachmentUpload";

    public int PermitLimit { get; set; } = 20;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>Giới hạn tần suất hỏi trợ giảng AI (<c>POST /api/ai/conversations/{id}/messages</c>, mục <c>RateLimiting:AiChat</c>) theo người dùng.</summary>
public sealed class AiChatRateLimitOptions
{
    public const string SectionName = "RateLimiting:AiChat";

    public int PermitLimit { get; set; } = 6;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>Giới hạn tạo nội dung bằng AI (quiz, flashcard, tóm tắt, kế hoạch, gợi ý gia sư; mục <c>RateLimiting:AiGenerate</c>).</summary>
public sealed class AiGenerateRateLimitOptions
{
    public const string SectionName = "RateLimiting:AiGenerate";

    public int PermitLimit { get; set; } = 3;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>Giới hạn chuyển giọng nói thành chữ (mục <c>RateLimiting:AiTranscribe</c>).</summary>
public sealed class AiTranscribeRateLimitOptions
{
    public const string SectionName = "RateLimiting:AiTranscribe";

    public int PermitLimit { get; set; } = 6;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>Giới hạn thao tác ghi nhẹ của nội dung học tập (nộp quiz, chia sẻ; mục <c>RateLimiting:AiStudyWrite</c>) theo người dùng.</summary>
public sealed class AiStudyWriteRateLimitOptions
{
    public const string SectionName = "RateLimiting:AiStudyWrite";

    public int PermitLimit { get; set; } = 30;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>Giới hạn tải tài liệu cho trợ giảng (mục <c>RateLimiting:AiDocumentUpload</c>), cửa sổ 1 giờ.</summary>
public sealed class AiDocumentUploadRateLimitOptions
{
    public const string SectionName = "RateLimiting:AiDocumentUpload";

    public int PermitLimit { get; set; } = 10;

    public int WindowSeconds { get; set; } = 3600;
}

/// <summary>
/// Giới hạn chung cho thao tác ghi của người dùng (hồ sơ, lịch rảnh, bằng cấp, xác nhận/huỷ/chốt lịch, xoá nội dung AI;
/// mục <c>RateLimiting:Write</c>, bảo mật L5): rộng (60/phút) vì dùng thật không chạm tới, đủ chặn script spam.
/// </summary>
public sealed class WriteRateLimitOptions
{
    public const string SectionName = "RateLimiting:Write";

    public int PermitLimit { get; set; } = 60;

    public int WindowSeconds { get; set; } = 60;
}

/// <summary>Giới hạn email thử của admin (<c>POST /api/admin/email/test</c>, mục <c>RateLimiting:EmailTest</c>) theo người dùng.</summary>
public sealed class EmailTestRateLimitOptions
{
    public const string SectionName = "RateLimiting:EmailTest";

    public int PermitLimit { get; set; } = 3;

    public int WindowSeconds { get; set; } = 600;
}

/// <summary>Giới hạn đăng ký/gỡ token push thiết bị (mục <c>RateLimiting:PushToken</c>) theo người dùng.</summary>
public sealed class PushTokenRateLimitOptions
{
    public const string SectionName = "RateLimiting:PushToken";

    public int PermitLimit { get; set; } = 30;

    public int WindowSeconds { get; set; } = 60;
}

public static class RateLimiting
{
    /// <summary>Policy email thử của admin: fixed window theo id người dùng.</summary>
    public const string EmailTestPolicy = "email-test";

    /// <summary>Policy đăng ký/gỡ token push: fixed window theo id người dùng.</summary>
    public const string PushTokenPolicy = "push-token";

    /// <summary>Policy thao tác ghi chung: fixed window theo id người dùng.</summary>
    public const string WritePolicy = "write";

    /// <summary>Policy mở hội thoại chat: fixed window theo id người dùng.</summary>
    public const string ChatConversationCreatePolicy = "chat-conversation-create";

    /// <summary>Policy tải đính kèm chat: fixed window theo id người dùng.</summary>
    public const string ChatAttachmentUploadPolicy = "chat-attachment-upload";

    /// <summary>Policy cho IPN/return/cổng giả lập: fixed window theo IP, ngân sách rộng.</summary>
    public const string PaymentCallbackPolicy = "payment-callback";

    /// <summary>Policy cho mở khiếu nại: fixed window theo id người dùng.</summary>
    public const string DisputeCreatePolicy = "dispute-create";

    /// <summary>Policy kiểm mã giảm giá: fixed window theo id người dùng, chặt để chống dò mã.</summary>
    public const string CouponValidatePolicy = "coupon-validate";

    /// <summary>Policy cho tạo yêu cầu rút tiền: fixed window theo id người dùng.</summary>
    public const string WithdrawalCreatePolicy = "withdrawal-create";

    /// <summary>Policy cho đăng ký/đăng nhập/gửi lại mail/xác nhận/đặt lại mật khẩu: fixed window theo IP.</summary>
    public const string AuthPolicy = "auth";

    /// <summary>Policy riêng cho làm mới token: fixed window theo IP, ngân sách rộng hơn <see cref="AuthPolicy"/>.</summary>
    public const string RefreshPolicy = "auth-refresh";

    /// <summary>Policy cho API công khai truy vấn CSDL (tìm/xem gia sư): fixed window theo IP, ngân sách riêng.</summary>
    public const string PublicPolicy = "public";

    /// <summary>Policy cho tạo lịch đặt: fixed window theo id người dùng (claim <c>sub</c>), chưa xác thực thì theo IP.</summary>
    public const string BookingCreatePolicy = "booking-create";

    /// <summary>Policy cho tạo thanh toán: fixed window theo id người dùng.</summary>
    public const string PaymentCreatePolicy = "payment-create";

    /// <summary>Policy hỏi trợ giảng AI: fixed window theo người dùng.</summary>
    public const string AiChatPolicy = "ai-chat";

    /// <summary>Policy tạo nội dung bằng AI (quiz, flashcard, tóm tắt, kế hoạch, gợi ý gia sư).</summary>
    public const string AiGeneratePolicy = "ai-generate";

    /// <summary>Policy chuyển giọng nói thành chữ.</summary>
    public const string AiTranscribePolicy = "ai-transcribe";

    /// <summary>Policy nộp quiz / chia sẻ nội dung học tập: fixed window theo người dùng.</summary>
    public const string AiStudyWritePolicy = "ai-study-write";

    /// <summary>Policy tải tài liệu cho trợ giảng.</summary>
    public const string AiDocumentUploadPolicy = "ai-document-upload";

    /// <summary>Mã lỗi 429 của các policy AI (tiền tố <c>ai-</c> ở tên policy).</summary>
    public const string AiRateLimitedCode = "ai.rate_limited";

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services
            .AddOptions<AuthRateLimitOptions>()
            .BindConfiguration(AuthRateLimitOptions.SectionName)
            .Validate(o => o.PermitLimit > 0 && o.WindowSeconds > 0, "RateLimiting:Auth phải > 0.")
            .ValidateOnStart();
        services
            .AddOptions<RefreshRateLimitOptions>()
            .BindConfiguration(RefreshRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:Refresh phải > 0."
            )
            .ValidateOnStart();
        services
            .AddOptions<PublicRateLimitOptions>()
            .BindConfiguration(PublicRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:Public phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<BookingCreateRateLimitOptions>()
            .BindConfiguration(BookingCreateRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:BookingCreate phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<PaymentCreateRateLimitOptions>()
            .BindConfiguration(PaymentCreateRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:PaymentCreate phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<WithdrawalCreateRateLimitOptions>()
            .BindConfiguration(WithdrawalCreateRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:WithdrawalCreate phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<PaymentCallbackRateLimitOptions>()
            .BindConfiguration(PaymentCallbackRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:PaymentCallback phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<ChatConversationCreateRateLimitOptions>()
            .BindConfiguration(ChatConversationCreateRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:ChatConversationCreate phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<ChatAttachmentUploadRateLimitOptions>()
            .BindConfiguration(ChatAttachmentUploadRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:ChatAttachmentUpload phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<EmailTestRateLimitOptions>()
            .BindConfiguration(EmailTestRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:EmailTest phải > 0."
            )
            .ValidateOnStart();
        services
            .AddOptions<PushTokenRateLimitOptions>()
            .BindConfiguration(PushTokenRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:PushToken phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<CouponValidateRateLimitOptions>()
            .BindConfiguration(CouponValidateRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:CouponValidate phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<DisputeCreateRateLimitOptions>()
            .BindConfiguration(DisputeCreateRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:DisputeCreate phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<AiChatRateLimitOptions>()
            .BindConfiguration(AiChatRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:AiChat phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<AiGenerateRateLimitOptions>()
            .BindConfiguration(AiGenerateRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:AiGenerate phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<AiTranscribeRateLimitOptions>()
            .BindConfiguration(AiTranscribeRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:AiTranscribe phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<AiStudyWriteRateLimitOptions>()
            .BindConfiguration(AiStudyWriteRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:AiStudyWrite phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<AiDocumentUploadRateLimitOptions>()
            .BindConfiguration(AiDocumentUploadRateLimitOptions.SectionName)
            .Validate(
                o => o.PermitLimit > 0 && o.WindowSeconds > 0,
                "RateLimiting:AiDocumentUpload phải > 0."
            )
            .ValidateOnStart();

        services
            .AddOptions<WriteRateLimitOptions>()
            .BindConfiguration(WriteRateLimitOptions.SectionName)
            .Validate(o => o.PermitLimit > 0 && o.WindowSeconds > 0, "RateLimiting:Write phải > 0.")
            .ValidateOnStart();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(
                AuthPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<AuthRateLimitOptions>>()
                        .Value;
                    return PerIp(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                RefreshPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<RefreshRateLimitOptions>>()
                        .Value;
                    return PerIp(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                PublicPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<PublicRateLimitOptions>>()
                        .Value;
                    return PerIp(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                BookingCreatePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<BookingCreateRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                PaymentCreatePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<PaymentCreateRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                WithdrawalCreatePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<WithdrawalCreateRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                PaymentCallbackPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<PaymentCallbackRateLimitOptions>
                        >()
                        .Value;
                    return PerIp(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                EmailTestPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<EmailTestRateLimitOptions>>()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                PushTokenPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<PushTokenRateLimitOptions>>()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                CouponValidatePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<CouponValidateRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                DisputeCreatePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<DisputeCreateRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                ChatConversationCreatePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<ChatConversationCreateRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                ChatAttachmentUploadPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<ChatAttachmentUploadRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                AiChatPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<AiChatRateLimitOptions>>()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                AiGeneratePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<AiGenerateRateLimitOptions>>()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                AiTranscribePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<AiTranscribeRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                AiStudyWritePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<AiStudyWriteRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                AiDocumentUploadPolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<
                            IOptions<AiDocumentUploadRateLimitOptions>
                        >()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.AddPolicy(
                WritePolicy,
                httpContext =>
                {
                    var limits = httpContext
                        .RequestServices.GetRequiredService<IOptions<WriteRateLimitOptions>>()
                        .Value;
                    return PerUser(httpContext, limits.PermitLimit, limits.WindowSeconds);
                }
            );
            options.OnRejected = WriteRejectionAsync;
        });

        return services;
    }

    /// <summary>
    /// Theo người dùng đã xác thực (cần <c>UseAuthentication</c> chạy trước <c>UseRateLimiter</c>); request ẩn danh rơi
    /// về theo IP (sẽ bị 401 ở bước phân quyền).
    /// </summary>
    private static RateLimitPartition<string> PerUser(
        HttpContext httpContext,
        int permitLimit,
        int windowSeconds
    )
    {
        var userId =
            httpContext.User.Identity?.IsAuthenticated == true
                ? httpContext.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
                : null;
        var key = userId is null
            ? "ip:" + (httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown")
            : "user:" + userId;
        return RateLimitPartition.GetFixedWindowLimiter(
            key,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = 0,
            }
        );
    }

    private static RateLimitPartition<string> PerIp(
        HttpContext httpContext,
        int permitLimit,
        int windowSeconds
    )
    {
        // Sau reverse proxy (Render) bật ForwardedHeaders:Enabled để RemoteIpAddress là IP thật (xem ForwardedHeadersSetup).
        // Mỗi policy có tập partition riêng nên ngân sách "auth" và "public" không ảnh hưởng nhau.
        var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return RateLimitPartition.GetFixedWindowLimiter(
            ip,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = 0,
            }
        );
    }

    private static string RejectionCode(HttpContext httpContext) =>
        httpContext
            .GetEndpoint()
            ?.Metadata.GetMetadata<EnableRateLimitingAttribute>()
            ?.PolicyName?.StartsWith("ai-", StringComparison.Ordinal) == true
            ? AiRateLimitedCode
            : "rate_limited";

    private static async ValueTask WriteRejectionAsync(
        OnRejectedContext context,
        CancellationToken cancellationToken
    )
    {
        var httpContext = context.HttpContext;
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            httpContext.Response.Headers.RetryAfter = (
                (int)Math.Ceiling(retryAfter.TotalSeconds)
            ).ToString(CultureInfo.InvariantCulture);
        }

        var problems = httpContext.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.WriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Detail = ApiMessages.RateLimited,
                    Extensions = { [ResultExtensions.CodeExtension] = RejectionCode(httpContext) },
                },
            }
        );
    }
}
