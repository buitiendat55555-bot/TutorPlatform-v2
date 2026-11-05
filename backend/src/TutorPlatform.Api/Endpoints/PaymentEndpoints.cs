using Mediator;
using Microsoft.Extensions.Options;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Payments.Callbacks;
using TutorPlatform.Application.Payments.Common;
using TutorPlatform.Application.Payments.Create;
using TutorPlatform.Application.Payments.PayWithWallet;
using TutorPlatform.Application.Payments.Queries;
using TutorPlatform.Infrastructure.Authorization;
using TutorPlatform.Infrastructure.Email;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Thanh toán (GD3 — P6, P7, P8): tạo giao dịch cổng / trả bằng ví cho lịch chờ thanh toán (học viên chủ lịch), IPN và
/// return URL của VNPay (ẩn danh, xác thực bằng chữ ký HMAC-SHA512), xem trạng thái giao dịch (chủ giao dịch).
/// </summary>
public sealed class PaymentEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/payments";
    public const string IpnPath = "/vnpay/ipn";
    public const string ReturnPath = "/vnpay/return";

    public void Map(IEndpointRouteBuilder app)
    {
        var bookings = app.MapGroup(BookingEndpoints.GroupPath)
            .WithTags("Payments")
            .RequireAuthorization(Policies.Student);

        bookings
            .MapPost(
                "/{id:guid}/payments",
                async (Guid id, HttpContext http, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new CreatePaymentCommand(id, ClientIp(http)), ct)
                    ).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.PaymentCreatePolicy)
            .WithName("CreateBookingPayment")
            .WithSummary(
                "Học viên tạo giao dịch thanh toán cổng (VNPay hoặc cổng giả lập) cho lịch AwaitingPayment của mình → "
                    + "{paymentUrl, txnRef, expiresAt}. Còn giao dịch chờ chưa hết hạn thì trả lại chính giao dịch đó. "
                    + "Lịch đã trả/huỷ → 409 payment.booking_not_payable; quá hạn giữ chỗ → 409 payment.booking_expired; "
                    + "rate limit theo người dùng (429)."
            )
            .Produces<PaymentUrlDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        bookings
            .MapPost(
                "/{id:guid}/pay-with-wallet",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new PayWithWalletCommand(id), ct)).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.PaymentCreatePolicy)
            .WithName("PayBookingWithWallet")
            .WithSummary(
                "Học viên trả lịch AwaitingPayment bằng số dư ví (Available → Escrow, journal WalletPayment; không tạo "
                    + "bản ghi payments). Thiếu số dư → 400 wallet.insufficient_funds."
            )
            .Produces<BookingDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        var payments = app.MapGroup(GroupPath).WithTags("Payments");

        payments
            .MapGet(
                IpnPath,
                async (HttpRequest request, ISender sender, CancellationToken ct) =>
                    TypedResults.Ok(
                        await sender.Send(
                            new HandlePaymentIpnCommand(QueryParameters.From(request)),
                            ct
                        )
                    )
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.PaymentCallbackPolicy)
            .WithName("VnPayIpn")
            .WithSummary(
                "IPN của VNPay (server-to-server, ẩn danh, kiểm chữ ký). Luôn trả 200 JSON {RspCode, Message}: 00 xử lý "
                    + "xong, 01 không thấy giao dịch, 02 đã xử lý, 04 sai số tiền, 97 sai chữ ký hoặc không phải kết quả giao dịch, 99 lỗi khác. Rate limit theo IP "
                    + "(RateLimiting:PaymentCallback) → 429."
            )
            .Produces<IpnResponse>()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        payments
            .MapGet(
                ReturnPath,
                async (
                    HttpRequest request,
                    ISender sender,
                    IOptions<AppOptions> appOptions,
                    CancellationToken ct
                ) =>
                    PaymentRedirects.ToWebResult(
                        appOptions.Value,
                        await sender.Send(
                            new VerifyPaymentReturnQuery(QueryParameters.From(request)),
                            ct
                        )
                    )
            )
            .AllowAnonymous()
            .RequireRateLimiting(RateLimiting.PaymentCallbackPolicy)
            .WithName("VnPayReturn")
            .WithSummary(
                "Return URL của VNPay: chỉ kiểm chữ ký rồi redirect tới App:WebBaseUrl/payments/result?txnRef=&status="
                    + "success|failed|invalid; không đổi dữ liệu — trạng thái thật lấy qua GET /api/payments/{txnRef}."
            )
            .Produces(StatusCodes.Status302Found)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        payments
            .MapGet(
                "/{txnRef:maxlength(100)}",
                async (string txnRef, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetPaymentQuery(txnRef), ct)).ToHttpResult()
            )
            .RequireAuthorization()
            .WithName("GetPayment")
            .WithSummary(
                "Trạng thái giao dịch thanh toán (chỉ chủ giao dịch; người khác → 404 payment.not_found)."
            )
            .Produces<PaymentDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static string ClientIp(HttpContext http) =>
        http.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
}
