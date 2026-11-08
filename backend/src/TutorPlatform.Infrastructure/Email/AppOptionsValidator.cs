using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace TutorPlatform.Infrastructure.Email;

/// <summary>
/// Kiểm <c>App:WebBaseUrl</c> lúc khởi động: URL tuyệt đối, chỉ gồm scheme + host (+ cổng) — không path, query,
/// fragment hay thông tin đăng nhập (link email và redirect thanh toán ghép path vào sau). Ngoài Development/Testing
/// bắt buộc <c>https</c> để link đặt lại mật khẩu/kết quả thanh toán không đi qua kênh không mã hoá.
/// </summary>
public sealed class AppOptionsValidator(IHostEnvironment environment) : IValidateOptions<AppOptions>
{
    private const string TestingEnvironment = "Testing";

    public ValidateOptionsResult Validate(string? name, AppOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (
            !Uri.TryCreate(options.WebBaseUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        )
        {
            return ValidateOptionsResult.Fail("App:WebBaseUrl phải là URL http(s) tuyệt đối.");
        }

        if (
            !string.IsNullOrEmpty(uri.UserInfo)
            || uri.AbsolutePath != "/"
            || !string.IsNullOrEmpty(uri.Query)
            || !string.IsNullOrEmpty(uri.Fragment)
        )
        {
            return ValidateOptionsResult.Fail(
                "App:WebBaseUrl chỉ gồm scheme + host (+ cổng), không có path, query hay thông tin đăng nhập "
                    + "(vd. https://tutorplatform.pages.dev)."
            );
        }

        var relaxed = environment.IsDevelopment() || environment.IsEnvironment(TestingEnvironment);
        if (!relaxed && uri.Scheme != Uri.UriSchemeHttps)
        {
            return ValidateOptionsResult.Fail(
                $"App:WebBaseUrl phải dùng https ngoài môi trường Development (đang là {environment.EnvironmentName})."
            );
        }

        return ValidateOptionsResult.Success;
    }
}
