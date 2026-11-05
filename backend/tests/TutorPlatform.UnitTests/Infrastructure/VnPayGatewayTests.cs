using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Payments.Abstractions;
using TutorPlatform.Infrastructure.Payments;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>URL thanh toán VNPay đủ tham số theo tài liệu, giờ Việt Nam, đọc/kiểm IPN; cổng giả lập ký callback.</summary>
public class VnPayGatewayTests
{
    private const string Secret = "khoa-test-khong-phai-that";

    private static readonly VnPayOptions Options = new()
    {
        TmnCode = "TESTTMN1",
        HashSecret = Secret,
        BaseUrl = VnPayOptions.SandboxPayUrl,
        ReturnUrl = "https://api.example.com/api/payments/vnpay/return",
    };

    private static VnPayGateway Gateway() =>
        new(Microsoft.Extensions.Options.Options.Create(Options), BookingSettings.CreateDefault());

    private static Dictionary<string, string> QueryOf(string url) =>
        QueryHelpers
            .ParseQuery(new Uri(url).Query)
            .ToDictionary(q => q.Key, q => q.Value.ToString(), StringComparer.Ordinal);

    [Fact]
    public void CreatePaymentUrl_HasDocumentedParameters_AmountTimes100_VietnamTime_AndValidSignature()
    {
        var url = Gateway()
            .CreatePaymentUrl(
                new PaymentUrlRequest(
                    "0123456789abcdef0123456789abcdef",
                    233_333m,
                    "Thanh toan lich hoc 0123456789abcdef0123456789abcdef",
                    "203.0.113.7",
                    new DateTimeOffset(2026, 11, 4, 17, 0, 5, TimeSpan.Zero),
                    new DateTimeOffset(2026, 11, 4, 17, 15, 5, TimeSpan.Zero)
                )
            );

        url.ShouldStartWith(VnPayOptions.SandboxPayUrl + "?");
        var query = QueryOf(url);
        query.Keys.ShouldBe([
            "vnp_Amount",
            "vnp_Command",
            "vnp_CreateDate",
            "vnp_CurrCode",
            "vnp_ExpireDate",
            "vnp_IpAddr",
            "vnp_Locale",
            "vnp_OrderInfo",
            "vnp_OrderType",
            "vnp_ReturnUrl",
            "vnp_TmnCode",
            "vnp_TxnRef",
            "vnp_Version",
            "vnp_SecureHash",
        ]);
        query["vnp_Version"].ShouldBe("2.1.0");
        query["vnp_Command"].ShouldBe("pay");
        query["vnp_TmnCode"].ShouldBe("TESTTMN1");
        query["vnp_Amount"].ShouldBe("23333300");
        query["vnp_CurrCode"].ShouldBe("VND");
        query["vnp_Locale"].ShouldBe("vn");
        query["vnp_OrderType"].ShouldBe("other");
        query["vnp_IpAddr"].ShouldBe("203.0.113.7");
        query["vnp_ReturnUrl"].ShouldBe(Options.ReturnUrl);
        query["vnp_TxnRef"].ShouldBe("0123456789abcdef0123456789abcdef");
        // 17:00:05 UTC = 00:00:05 ngày hôm sau giờ Việt Nam (GMT+7).
        query["vnp_CreateDate"].ShouldBe("20261105000005");
        query["vnp_ExpireDate"].ShouldBe("20261105001505");
        VnPaySigner.Verify(Secret, query).ShouldBeTrue();
        // Chuỗi ký chính là query string gửi đi (trước chữ ký).
        var raw = new Uri(url).Query.TrimStart('?');
        raw[..raw.IndexOf("&vnp_SecureHash=", StringComparison.Ordinal)]
            .ShouldBe(VnPaySigner.BuildSignData(query));
    }

    [Theory]
    [InlineData("::1")]
    [InlineData("")]
    public void CreatePaymentUrl_ShortOrMissingIp_UsesLoopbackIpv4(string ip)
    {
        var url = Gateway()
            .CreatePaymentUrl(
                new PaymentUrlRequest(
                    "abc",
                    10_000m,
                    "x",
                    ip,
                    DateTimeOffset.UnixEpoch,
                    DateTimeOffset.UnixEpoch.AddMinutes(15)
                )
            );

        QueryOf(url)["vnp_IpAddr"].ShouldBe("127.0.0.1");
    }

    private static Dictionary<string, string> SignedCallback(
        string secret = Secret,
        string amount = "30000000",
        Action<Dictionary<string, string>>? change = null
    )
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Amount"] = amount,
            ["vnp_PayDate"] = "20261105093000",
            ["vnp_ResponseCode"] = "00",
            ["vnp_TmnCode"] = "TESTTMN1",
            ["vnp_TransactionStatus"] = "00",
            ["vnp_TransactionNo"] = "14123456",
            ["vnp_TxnRef"] = "0123456789abcdef0123456789abcdef",
            ["vnp_OrderInfo"] = "Thanh toan lich hoc",
        };
        change?.Invoke(parameters);
        parameters["vnp_SecureHash"] = VnPaySigner.Sign(
            secret,
            VnPaySigner.BuildSignData(parameters)
        );
        parameters["vnp_SecureHashType"] = "HmacSHA512";
        return parameters;
    }

    [Theory]
    [InlineData("vnp_ResponseCode")]
    [InlineData("vnp_TransactionStatus")]
    [InlineData("vnp_TransactionNo")]
    [InlineData("vnp_PayDate")]
    [InlineData("vnp_TmnCode")]
    public void VerifyCallback_SignedButMissingResultParameter_NotACallback(string key)
    {
        Gateway()
            .VerifyCallback(SignedCallback(change: p => p.Remove(key)))
            .Status.ShouldBe(PaymentCallbackStatus.NotACallback);
    }

    [Theory]
    [InlineData("vnp_Command", "pay")]
    [InlineData("vnp_ReturnUrl", "https://api.example.com/r")]
    [InlineData("vnp_CreateDate", "20261105093000")]
    [InlineData("vnp_IpAddr", "203.0.113.7")]
    [InlineData("vnp_ExpireDate", "20261105094500")]
    [InlineData("vnp_Locale", "vn")]
    [InlineData("vnp_CurrCode", "VND")]
    [InlineData("vnp_OrderType", "other")]
    [InlineData("vnp_Version", "2.1.0")]
    public void VerifyCallback_SignedWithRequestOnlyParameter_NotACallback(string key, string value)
    {
        Gateway()
            .VerifyCallback(SignedCallback(change: p => p[key] = value))
            .Status.ShouldBe(PaymentCallbackStatus.NotACallback);
    }

    [Fact]
    public void VerifyCallback_OtherMerchantTmnCode_NotACallback()
    {
        Gateway()
            .VerifyCallback(SignedCallback(change: p => p["vnp_TmnCode"] = "KHACTMN1"))
            .Status.ShouldBe(PaymentCallbackStatus.NotACallback);
    }

    [Fact]
    public void VerifyCallback_QueryOfOwnSignedPaymentUrl_NotACallback()
    {
        var gateway = Gateway();
        var url = gateway.CreatePaymentUrl(
            new PaymentUrlRequest(
                "0123456789abcdef0123456789abcdef",
                300_000m,
                "x",
                "203.0.113.7",
                DateTimeOffset.UnixEpoch,
                DateTimeOffset.UnixEpoch.AddMinutes(15)
            )
        );

        gateway.VerifyCallback(QueryOf(url)).Status.ShouldBe(PaymentCallbackStatus.NotACallback);
    }

    [Fact]
    public void VerifyCallback_Valid_ReadsFields_AmountDividedBy100_RawWithoutSignature()
    {
        var verification = Gateway().VerifyCallback(SignedCallback());

        verification.Status.ShouldBe(PaymentCallbackStatus.Valid);
        var callback = verification.Callback.ShouldNotBeNull();
        callback.TxnRef.ShouldBe("0123456789abcdef0123456789abcdef");
        callback.Amount.ShouldBe(300_000m);
        callback.ResponseCode.ShouldBe("00");
        callback.TransactionStatus.ShouldBe("00");
        callback.ProviderTxnNo.ShouldBe("14123456");
        callback.IsSuccess.ShouldBeTrue();
        callback.Raw.Keys.ShouldNotContain("vnp_SecureHash");
        callback.Raw.Keys.ShouldNotContain("vnp_SecureHashType");
        callback.Raw["vnp_OrderInfo"].ShouldBe("Thanh toan lich hoc");
    }

    [Fact]
    public void VerifyCallback_WrongSecretOrTampered_InvalidSignature()
    {
        Gateway()
            .VerifyCallback(SignedCallback(secret: "khoa-khac"))
            .Status.ShouldBe(PaymentCallbackStatus.InvalidSignature);

        var tampered = SignedCallback();
        tampered["vnp_Amount"] = "1";
        Gateway().VerifyCallback(tampered).Status.ShouldBe(PaymentCallbackStatus.InvalidSignature);
    }

    [Fact]
    public void VerifyCallback_SignedButNonNumericAmount_Malformed()
    {
        Gateway()
            .VerifyCallback(SignedCallback(amount: "12,5"))
            .Status.ShouldBe(PaymentCallbackStatus.Malformed);
    }

    [Fact]
    public void VerifyCallback_TooManyParameters_RejectedBeforeHashing()
    {
        var parameters = SignedCallback();
        for (var i = 0; i < VnPayProtocolGateway.MaxParameters; i++)
        {
            parameters["x" + i] = "1";
        }

        Gateway()
            .VerifyCallback(parameters)
            .Status.ShouldBe(PaymentCallbackStatus.InvalidSignature);
    }

    [Fact]
    public void Simulated_CreateCallback_SignedWithSimulatorKey_SuccessAndFailure()
    {
        var gateway = new SimulatedPaymentGateway(
            Microsoft.Extensions.Options.Options.Create(new PaymentOptions()),
            BookingSettings.CreateDefault(),
            new FakeTimeProvider(new DateTimeOffset(2026, 11, 4, 1, 0, 0, TimeSpan.Zero))
        );
        var url = gateway.CreatePaymentUrl(
            new PaymentUrlRequest(
                "0123456789abcdef0123456789abcdef",
                300_000m,
                "Thanh toan lich hoc",
                "127.0.0.1",
                DateTimeOffset.UnixEpoch,
                DateTimeOffset.UnixEpoch.AddMinutes(15)
            )
        );
        url.ShouldStartWith("http://localhost:5080" + SimulatedPaymentGateway.SimulatorPath + "?");
        var order = QueryOf(url);

        var success = gateway.CreateCallback(order, success: true).ShouldNotBeNull();
        var verified = gateway.VerifyCallback(success).Callback.ShouldNotBeNull();
        verified.IsSuccess.ShouldBeTrue();
        verified.Amount.ShouldBe(300_000m);
        success["vnp_PayDate"].ShouldBe("20261104080000");

        var failure = gateway.CreateCallback(order, success: false).ShouldNotBeNull();
        var failed = gateway.VerifyCallback(failure).Callback.ShouldNotBeNull();
        failed.IsSuccess.ShouldBeFalse();
        failed.ResponseCode.ShouldBe("24");

        // Khoá giả lập không phải khoá VNPay thật: cổng VNPay từ chối.
        Gateway().VerifyCallback(success).Status.ShouldBe(PaymentCallbackStatus.InvalidSignature);

        // URL giả lập đã ký không dùng làm IPN được; tham số IPN không dùng làm đơn được.
        gateway.VerifyCallback(order).Status.ShouldBe(PaymentCallbackStatus.NotACallback);
        gateway.ReadOrder(success).ShouldBeNull();
        gateway.ReadOrder(order).ShouldNotBeNull();

        order["vnp_Amount"] = "1";
        gateway.CreateCallback(order, success: true).ShouldBeNull();
    }
}
