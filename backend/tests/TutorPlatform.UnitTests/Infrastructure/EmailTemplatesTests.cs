using Microsoft.Extensions.Options;
using TutorPlatform.Infrastructure.Email;

namespace TutorPlatform.UnitTests.Infrastructure;

public class EmailTemplatesTests
{
    private static readonly Guid UserId = Guid.Parse("0193a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5b");

    private static EmailTemplates Create(string webBaseUrl = "http://localhost:5173") =>
        new(Options.Create(new AppOptions { WebBaseUrl = webBaseUrl }));

    [Fact]
    public void EmailConfirmation_BuildsLinkToWeb_InBothBodies()
    {
        var message = Create().EmailConfirmation("hv@example.com", UserId, "abc_DEF-123");

        var link = $"http://localhost:5173/confirm-email?userId={UserId}&token=abc_DEF-123";
        message.To.ShouldBe("hv@example.com");
        message.ToName.ShouldBeNull();
        message.Subject.ShouldBe("Xác nhận email tài khoản TutorPlatform");
        message.TextBody.ShouldContain(link);
        message.HtmlBody.ShouldContain(
            $"href=\"{link.Replace("&", "&amp;", StringComparison.Ordinal)}\""
        );
    }

    [Fact]
    public void PasswordReset_BuildsResetLink_WithResetSubject()
    {
        var message = Create().PasswordReset("hv@example.com", UserId, "tok");

        message.Subject.ShouldBe("Đặt lại mật khẩu tài khoản TutorPlatform");
        message.TextBody.ShouldContain(
            $"http://localhost:5173/reset-password?userId={UserId}&token=tok"
        );
        message.TextBody.ShouldNotContain("confirm-email");
    }

    [Theory]
    [InlineData("http://localhost:5173/")]
    [InlineData("http://localhost:5173")]
    public void WebBaseUrl_TrailingSlash_DoesNotProduceDoubleSlash(string baseUrl)
    {
        var message = Create(baseUrl).EmailConfirmation("a@example.com", UserId, "t");

        message.TextBody.ShouldContain("http://localhost:5173/confirm-email?");
        message.TextBody.ShouldNotContain("5173//");
    }

    [Fact]
    public void Token_WithReservedCharacters_IsUrlEncoded()
    {
        // Token thật là Base64Url, nhưng mẫu không được tin điều đó: ký tự đặc biệt phải được URL-encode để không
        // phá cấu trúc query (thêm tham số, cắt link).
        var message = Create().EmailConfirmation("a@example.com", UserId, "a+b/c=&x=1 \"<>");

        message.TextBody.ShouldContain("token=a%2Bb%2Fc%3D%26x%3D1%20%22%3C%3E");
        message.TextBody.ShouldNotContain("&x=1");
    }

    [Fact]
    public void HtmlBody_EncodesLink_SoBaseUrlCannotBreakOutOfAttribute()
    {
        // WebBaseUrl là cấu hình, không phải dữ liệu người dùng — nhưng bản HTML vẫn phải mã hoá giá trị chèn vào.
        var message = Create("http://localhost:5173/x\"><script>alert(1)</script>")
            .PasswordReset("a@example.com", UserId, "t");

        message.HtmlBody.ShouldNotContain("<script>");
        message.HtmlBody.ShouldNotContain("x\">");
        message.HtmlBody.ShouldContain("x&quot;&gt;&lt;script&gt;");
        // Bản text giữ nguyên (không HTML-encode).
        message.TextBody.ShouldContain("x\"><script>alert(1)</script>/reset-password?");
    }

    [Fact]
    public void Templates_HaveNoUnreplacedPlaceholders()
    {
        var templates = Create();
        var messages = new[]
        {
            templates.EmailConfirmation("a@example.com", UserId, "t"),
            templates.PasswordReset("a@example.com", UserId, "t"),
        };

        foreach (var message in messages)
        {
            message.HtmlBody.ShouldNotContain("{{");
            message.TextBody.ShouldNotContain("{{");
            message.HtmlBody.ShouldStartWith("<!doctype html>");
        }
    }

    [Fact]
    public void Templates_AreRenderedPerCall_NotCachedWithPreviousValues()
    {
        var templates = Create();

        var first = templates.EmailConfirmation("a@example.com", UserId, "token-mot");
        var second = templates.EmailConfirmation("b@example.com", UserId, "token-hai");

        first.TextBody.ShouldContain("token-mot");
        second.TextBody.ShouldContain("token-hai");
        second.TextBody.ShouldNotContain("token-mot");
    }

    [Fact]
    public void SessionReminder_ToStudent_VietnameseTime_TutorAsCounterpart_HtmlEncoded()
    {
        var bookingId = Guid.Parse("0193a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a5c");
        var message = Create()
            .SessionReminder(
                new TutorPlatform.Application.Common.Abstractions.SessionReminderEmail(
                    "hv@example.com",
                    "Lan",
                    ToTutor: false,
                    "<b>Minh</b>",
                    "Toán",
                    new DateTimeOffset(2026, 11, 9, 18, 30, 0, TimeSpan.FromHours(7)),
                    90,
                    bookingId
                )
            );

        message.To.ShouldBe("hv@example.com");
        message.ToName.ShouldBe("Lan");
        message.Subject.ShouldBe("Nhắc lịch: buổi học Toán lúc 18:30 ngày 09/11/2026");
        message.TextBody.ShouldContain("Chào Lan,");
        message.TextBody.ShouldContain("Gia sư: <b>Minh</b>");
        message.TextBody.ShouldContain("90 phút");
        message.TextBody.ShouldContain($"http://localhost:5173/bookings/{bookingId}");
        message.HtmlBody.ShouldContain("&lt;b&gt;Minh&lt;/b&gt;");
        message.HtmlBody.ShouldNotContain("<b>Minh</b>");
    }

    [Fact]
    public void SessionReminder_ToTutor_StudentAsCounterpart_FallbackGreeting()
    {
        var message = Create()
            .SessionReminder(
                new TutorPlatform.Application.Common.Abstractions.SessionReminderEmail(
                    "gs@example.com",
                    null,
                    ToTutor: true,
                    "Lan",
                    "Toán",
                    new DateTimeOffset(2026, 11, 9, 7, 0, 0, TimeSpan.FromHours(7)),
                    60,
                    Guid.NewGuid()
                )
            );

        message.TextBody.ShouldContain("Chào bạn,");
        message.TextBody.ShouldContain("Học viên: Lan");
    }

    [Fact]
    public void SessionReminder_NameContainingPlaceholder_IsNotReplacedAgain()
    {
        var bookingId = Guid.NewGuid();
        var message = Create("https://web.test")
            .SessionReminder(
                new TutorPlatform.Application.Common.Abstractions.SessionReminderEmail(
                    "hv@example.com",
                    "{{Link}} {{Time}}",
                    ToTutor: false,
                    "GS {{Subject}}",
                    "Toán",
                    new DateTimeOffset(2026, 11, 9, 18, 0, 0, TimeSpan.FromHours(7)),
                    60,
                    bookingId
                )
            );

        message.TextBody.ShouldContain("Chào {{Link}} {{Time}}");
        message.TextBody.ShouldContain("GS {{Subject}}");
        message.HtmlBody.ShouldContain("{{Link}} {{Time}}");
        // Link thật chỉ xuất hiện ở chỗ của mẫu.
        message
            .TextBody.Split($"https://web.test/bookings/{bookingId}")
            .Length.ShouldBe(2);
    }
}
