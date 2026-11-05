using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Ledger;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Users;
using TutorPlatform.Infrastructure.Payments;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>
/// Thanh toán trong test qua luồng thật (P7): <c>POST /api/bookings/{id}/payments</c> rồi IPN
/// <c>GET /api/payments/vnpay/ipn</c> ký HMAC-SHA512 bằng khoá VNPay giả của <see cref="ApiFactory"/>.
/// </summary>
internal static class TestPayments
{
    public const string IpnUrl = "/api/payments/vnpay/ipn";
    public const string ReturnUrl = "/api/payments/vnpay/return";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>
    /// Học viên của lịch tạo thanh toán rồi IPN thành công ⇒ lịch <c>Pending</c>, tiền vào Escrow học viên (journal
    /// Deposit). Trả mã giao dịch.
    /// </summary>
    public static async Task<string> MarkBookingPaidAsync(this ApiFactory factory, Guid bookingId)
    {
        Guid studentId;
        await using (var scope = factory.CreateScope())
        {
            studentId = await scope
                .ServiceProvider.GetRequiredService<AppDbContext>()
                .Bookings.Where(b => b.Id == bookingId)
                .Select(b => b.StudentId)
                .SingleAsync(Ct);
        }

        using var client = factory.CreateClient();
        var (txnRef, amount) = await factory.CreatePaymentAsync(
            client,
            factory.StudentToken(studentId),
            bookingId
        );
        var rsp = await factory.SendIpnAsync(client, IpnParameters(txnRef, amount));
        rsp.ShouldBe("00");
        return txnRef;
    }

    /// <summary>Access token vai trò Student cho <paramref name="userId"/> (không cần đăng nhập lại).</summary>
    public static string StudentToken(this ApiFactory factory, Guid userId) =>
        factory.TokenFor(userId, Roles.Student);

    /// <summary>
    /// Access token vai trò <paramref name="role"/> cho <paramref name="userId"/>, phát theo đồng hồ giả hiện tại — dùng
    /// lại sau khi tiến giờ (token cũ hết hạn sau 15 phút).
    /// </summary>
    public static string TokenFor(this ApiFactory factory, Guid userId, string role)
    {
        using var scope = factory.CreateScope();
        return scope
            .ServiceProvider.GetRequiredService<ITokenService>()
            .CreateAccessToken(
                new UserAccount(
                    userId,
                    $"{role.ToLowerInvariant()}@example.com",
                    role,
                    [role],
                    EmailConfirmed: true,
                    IsLockedOut: false,
                    factory.Time.GetUtcNow()
                )
            )
            .Token;
    }

    /// <summary><c>POST /api/bookings/{id}/payments</c> (200) → (txnRef, số tiền đọc từ <c>vnp_Amount</c>).</summary>
    public static async Task<(string TxnRef, decimal Amount)> CreatePaymentAsync(
        this ApiFactory factory,
        HttpClient client,
        string token,
        Guid bookingId
    )
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Post,
            $"/api/bookings/{bookingId}/payments"
        );
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.SendAsync(request, Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        using var json = JsonDocument.Parse(body);
        var url = new Uri(json.RootElement.GetProperty("paymentUrl").GetString()!);
        var query = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(url.Query);
        var amount =
            long.Parse(query["vnp_Amount"].ToString(), CultureInfo.InvariantCulture) / 100m;
        return (json.RootElement.GetProperty("txnRef").GetString()!, amount);
    }

    /// <summary>Tham số IPN kiểu VNPay đã ký bằng <paramref name="hashSecret"/> (mặc định khoá test).</summary>
    public static Dictionary<string, string> IpnParameters(
        string txnRef,
        decimal amount,
        string responseCode = "00",
        string transactionStatus = "00",
        string hashSecret = ApiFactory.TestVnPayHashSecret
    )
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Amount"] = VnPayProtocolGateway.ToVnPayAmount(amount),
            ["vnp_BankCode"] = "NCB",
            ["vnp_BankTranNo"] = "VNP14000000",
            ["vnp_CardType"] = "ATM",
            ["vnp_OrderInfo"] = "Thanh toan lich hoc " + txnRef,
            ["vnp_PayDate"] = "20261105093000",
            ["vnp_ResponseCode"] = responseCode,
            ["vnp_TmnCode"] = ApiFactory.TestVnPayTmnCode,
            ["vnp_TransactionNo"] = "14000000",
            ["vnp_TransactionStatus"] = transactionStatus,
            ["vnp_TxnRef"] = txnRef,
            ["vnp_SecureHashType"] = "HmacSHA512",
        };
        parameters[VnPaySigner.SecureHashKey] = VnPaySigner.Sign(
            hashSecret,
            VnPaySigner.BuildSignData(parameters)
        );
        return parameters;
    }

    /// <summary>Query string (giá trị đã URL-encode) từ tham số.</summary>
    public static string ToQuery(IReadOnlyDictionary<string, string> parameters) =>
        string.Join(
            '&',
            parameters.Select(p => $"{Uri.EscapeDataString(p.Key)}={Uri.EscapeDataString(p.Value)}")
        );

    /// <summary>Gọi IPN (ẩn danh), kiểm 200 JSON <c>{RspCode, Message}</c>; trả RspCode.</summary>
    public static async Task<string> SendIpnAsync(
        this ApiFactory factory,
        HttpClient client,
        IReadOnlyDictionary<string, string> parameters
    )
    {
        ArgumentNullException.ThrowIfNull(factory);
        using var response = await client.GetAsync($"{IpnUrl}?{ToQuery(parameters)}", Ct);
        var body = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, body);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("Message").GetString().ShouldNotBeNullOrWhiteSpace();
        return json.RootElement.GetProperty("RspCode").GetString()!;
    }

    /// <summary>Nạp tiền thẳng vào ví (Available) học viên qua sổ cái (DepositToWallet) — dữ liệu nền cho test.</summary>
    public static Task CreditWalletAsync(this ApiFactory factory, Guid userId, decimal amount) =>
        factory.DepositAsync(
            JournalType.DepositToWallet,
            LedgerAccountKey.Available(userId),
            amount
        );

    /// <summary>
    /// Nạp tiền thẳng vào Escrow học viên (journal Deposit, như IPN thành công) — cho booking dựng qua miền với
    /// <c>MarkPaid</c> mà không đi qua cổng, để hoàn tiền/giải ngân về sau có tiền thật trong sổ cái.
    /// </summary>
    public static Task FundEscrowAsync(this ApiFactory factory, Guid studentId, decimal amount) =>
        factory.DepositAsync(JournalType.Deposit, LedgerAccountKey.Escrow(studentId), amount);

    private static async Task DepositAsync(
        this ApiFactory factory,
        JournalType type,
        LedgerAccountKey target,
        decimal amount
    )
    {
        await using var scope = factory.CreateScope();
        var services = scope.ServiceProvider;
        var ledger = services.GetRequiredService<ILedgerService>();
        var result = await services
            .GetRequiredService<IUnitOfWork>()
            .ExecuteInTransactionAsync(
                async ct =>
                {
                    var posted = await ledger.PostAsync(
                        type,
                        [new(LedgerAccountKey.GatewayClearing, -amount), new(target, amount)],
                        cancellationToken: ct
                    );
                    return posted.IsSuccess ? Result.Success() : Result.Failure(posted.Error);
                },
                Ct
            );
        result.IsSuccess.ShouldBeTrue();
    }

    /// <summary>Số dư một tài khoản sổ cái.</summary>
    public static async Task<decimal> BalanceAsync(this ApiFactory factory, LedgerAccountKey key)
    {
        await using var scope = factory.CreateScope();
        return await scope
            .ServiceProvider.GetRequiredService<ILedgerService>()
            .GetBalanceAsync(key, Ct);
    }
}
