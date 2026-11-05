using System.Security.Cryptography;
using System.Text;
using TutorPlatform.Infrastructure.Payments;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>
/// Ký tham số VNPay: chuỗi ký (sắp khoá ordinal, <c>WebUtility.UrlEncode</c>), HMAC-SHA512 chuẩn, kiểm chữ ký.
/// Vector kỳ vọng tính độc lập bằng <c>openssl dgst -sha512 -hmac</c> và <see cref="HMACSHA512"/>.
/// </summary>
public class VnPaySignerTests
{
    private const string Secret = "SECRETKEY";

    private static readonly Dictionary<string, string> Sample = new(StringComparer.Ordinal)
    {
        ["vnp_TxnRef"] = "abc",
        ["vnp_ReturnUrl"] = "https://example.com/return?x=1",
        ["vnp_OrderInfo"] = "Thanh toán đơn hàng #123 a&b=c",
        ["vnp_Amount"] = "1000000",
        ["vnp_BankCode"] = "",
        ["vnp_SecureHash"] = "bo-qua",
        ["vnp_SecureHashType"] = "HmacSHA512",
        ["other"] = "khong-ky",
    };

    private const string SampleSignData =
        "vnp_Amount=1000000"
        + "&vnp_OrderInfo=Thanh+to%C3%A1n+%C4%91%C6%A1n+h%C3%A0ng+%23123+a%26b%3Dc"
        + "&vnp_ReturnUrl=https%3A%2F%2Fexample.com%2Freturn%3Fx%3D1"
        + "&vnp_TxnRef=abc";

    /// <summary><c>openssl dgst -sha512 -hmac SECRETKEY</c> của <see cref="SampleSignData"/>.</summary>
    private const string SampleSignature =
        "24f364faa18b9c3997bcdc612eb3bf053c53942e2e651e96207e77aecf01e5ce"
        + "0007679408b63f41a31233630d88dc77248f2921e0b8d19e423d5c6a4132dd3e";

    [Fact]
    public void BuildSignData_SortsOrdinal_EncodesValues_SkipsEmptyHashAndForeignKeys()
    {
        VnPaySigner.BuildSignData(Sample).ShouldBe(SampleSignData);
    }

    [Fact]
    public void BuildSignData_OrdinalOrder_UppercaseBeforeLowercase()
    {
        var data = VnPaySigner.BuildSignData(
            new Dictionary<string, string>
            {
                ["vnp_b"] = "2",
                ["vnp_a"] = "1",
                ["vnp_B"] = "3",
                ["vnp_A"] = "0",
            }
        );

        data.ShouldBe("vnp_A=0&vnp_B=3&vnp_a=1&vnp_b=2");
    }

    [Fact]
    public void Sign_MatchesRfc4231Vector()
    {
        // RFC 4231, test case 2.
        VnPaySigner
            .Sign("Jefe", "what do ya want for nothing?")
            .ShouldBe(
                "164b7a7bfcf819e2e395fbe73b56e0a387bd64222e831fd610270cd7ea2505549758bf75c05a994a6d034f65f8f0e6fdcaeab1a34d4a6b4b636e070a38bce737"
            );
    }

    [Fact]
    public void Sign_SampleVector_MatchesOpensslAndStandardHmac()
    {
        var signature = VnPaySigner.Sign(Secret, SampleSignData);

        signature.ShouldBe(SampleSignature);
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(Secret));
        signature.ShouldBe(
            Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes(SampleSignData)))
        );
    }

    [Fact]
    public void BuildSignedQuery_AppendsSignatureLast()
    {
        VnPaySigner
            .BuildSignedQuery(Secret, Sample)
            .ShouldBe($"{SampleSignData}&vnp_SecureHash={SampleSignature}");
    }

    [Fact]
    public void Verify_CorrectSignature_InAnyHexCase_ReturnsTrue()
    {
        var parameters = new Dictionary<string, string>(Sample, StringComparer.Ordinal)
        {
            ["vnp_SecureHash"] = SampleSignature,
        };
        VnPaySigner.Verify(Secret, parameters).ShouldBeTrue();

        parameters["vnp_SecureHash"] = SampleSignature.ToUpperInvariant();
        VnPaySigner.Verify(Secret, parameters).ShouldBeTrue();
    }

    [Theory]
    [InlineData("vnp_Amount", "1000001")]
    [InlineData("vnp_OrderInfo", "Thanh toan don hang #123 a&b=c")]
    [InlineData("vnp_ResponseCode", "00")]
    public void Verify_TamperedOrAddedParameter_ReturnsFalse(string key, string value)
    {
        var parameters = new Dictionary<string, string>(Sample, StringComparer.Ordinal)
        {
            ["vnp_SecureHash"] = SampleSignature,
            [key] = value,
        };

        VnPaySigner.Verify(Secret, parameters).ShouldBeFalse();
    }

    [Fact]
    public void Verify_NonSignedParameterChanged_StillTrue()
    {
        var parameters = new Dictionary<string, string>(Sample, StringComparer.Ordinal)
        {
            ["vnp_SecureHash"] = SampleSignature,
            ["other"] = "doi",
            ["vnp_SecureHashType"] = "SHA256",
        };

        VnPaySigner.Verify(Secret, parameters).ShouldBeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("24f364")]
    [InlineData("không-phải-hex")]
    public void Verify_MissingOrMalformedSignature_ReturnsFalse(string? signature)
    {
        var parameters = new Dictionary<string, string>(Sample, StringComparer.Ordinal);
        parameters.Remove("vnp_SecureHash");
        if (signature is not null)
        {
            parameters["vnp_SecureHash"] = signature;
        }

        VnPaySigner.Verify(Secret, parameters).ShouldBeFalse();
    }

    [Fact]
    public void Verify_WrongSecret_ReturnsFalse()
    {
        var parameters = new Dictionary<string, string>(Sample, StringComparer.Ordinal)
        {
            ["vnp_SecureHash"] = SampleSignature,
        };

        VnPaySigner.Verify("KHOA-KHAC", parameters).ShouldBeFalse();
    }
}
