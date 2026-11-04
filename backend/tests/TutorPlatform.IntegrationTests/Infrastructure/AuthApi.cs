using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Users.GetMe;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>Gọi các endpoint xác thực qua HTTP thật; dùng chung cho mọi test cần người dùng đã đăng nhập.</summary>
public sealed class AuthApi(ApiFactory factory, HttpClient client)
{
    public const string DefaultPassword = "matkhau123";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public HttpClient Client => client;

    public Task<HttpResponseMessage> RegisterAsync(
        string email,
        string password = DefaultPassword,
        string fullName = "Nguyễn Văn A",
        string role = "Student"
    ) =>
        client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                email,
                password,
                fullName,
                role,
            },
            Ct
        );

    public Task<HttpResponseMessage> ConfirmAsync(
        Guid userId,
        string token,
        string password = DefaultPassword
    ) =>
        client.PostAsJsonAsync(
            "/api/auth/confirm-email",
            new
            {
                userId,
                token,
                password,
            },
            Ct
        );

    public Task<HttpResponseMessage> LoginAsync(string email, string password = DefaultPassword) =>
        client.PostAsJsonAsync("/api/auth/login", new { email, password }, Ct);

    public Task<HttpResponseMessage> RefreshAsync(string refreshToken) =>
        client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken }, Ct);

    public Task<HttpResponseMessage> ForgotPasswordAsync(string email) =>
        client.PostAsJsonAsync("/api/auth/forgot-password", new { email }, Ct);

    public Task<HttpResponseMessage> ResetPasswordAsync(
        Guid userId,
        string token,
        string newPassword
    ) =>
        client.PostAsJsonAsync(
            "/api/auth/reset-password",
            new
            {
                userId,
                token,
                newPassword,
            },
            Ct
        );

    public Task<HttpResponseMessage> GoogleLoginAsync(string idToken, string? role = null) =>
        client.PostAsJsonAsync("/api/auth/google", new { idToken, role }, Ct);

    public async Task<HttpResponseMessage> LogoutAsync(string accessToken, string refreshToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout")
        {
            Content = JsonContent.Create(new { refreshToken }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return await client.SendAsync(request, Ct);
    }

    public async Task<HttpResponseMessage> GetMeAsync(string? accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        return await client.SendAsync(request, Ct);
    }

    /// <summary>Đăng ký + xác nhận email qua link trong mail; trả id người dùng.</summary>
    public async Task<Guid> RegisterConfirmedAsync(
        string email,
        string role = "Student",
        string password = DefaultPassword
    )
    {
        using var register = await RegisterAsync(email, password, role: role);
        register.StatusCode.ShouldBe(HttpStatusCode.Created);

        var (userId, token) = FakeEmailSender.ParseConfirmationLink(
            factory.Emails.SentTo(email)[^1]
        );
        using var confirm = await ConfirmAsync(userId, token, password);
        confirm.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        return userId;
    }

    /// <summary>Đăng ký, xác nhận rồi đăng nhập; trả <see cref="AuthResponse"/>.</summary>
    public async Task<AuthResponse> SignUpAndLoginAsync(string email, string role = "Student")
    {
        await RegisterConfirmedAsync(email, role);
        using var login = await LoginAsync(email);
        login.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await login.Content.ReadFromJsonAsync<AuthResponse>(Ct))!;
    }

    public static async Task<CurrentUserDto> ReadMeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<CurrentUserDto>(Ct))!;

    public static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));

    /// <summary>Đọc <c>code</c> của ProblemDetails.</summary>
    public static async Task<string?> ReadProblemCodeAsync(HttpResponseMessage response)
    {
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        using var json = await ReadJsonAsync(response);
        return json.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
    }
}
