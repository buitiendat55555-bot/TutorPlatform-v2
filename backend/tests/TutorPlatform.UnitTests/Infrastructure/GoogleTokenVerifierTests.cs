using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.UnitTests.Infrastructure;

public class GoogleTokenVerifierTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static GoogleTokenVerifier Create(params string[] clientIds) =>
        new(
            Options.Create(new GoogleAuthOptions { ClientIds = clientIds }),
            TimeProvider.System,
            NullLogger<GoogleTokenVerifier>.Instance
        );

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task NoClientIds_IsDisabled_AndNeverAcceptsToken(string? clientId)
    {
        var verifier = clientId is null ? Create() : Create(clientId);

        verifier.IsEnabled.ShouldBeFalse();
        // Thư viện Google bỏ qua kiểm tra audience khi danh sách rỗng → phải chặn trước khi gọi.
        (await verifier.VerifyAsync("a.b.c", Ct)).ShouldBeNull();
    }

    [Theory]
    [InlineData("")]
    [InlineData("khong-phai-jwt")]
    [InlineData("a.b")]
    public async Task MalformedToken_ReturnsNull_WithoutThrowing(string token)
    {
        var verifier = Create("client.apps.googleusercontent.com");

        verifier.IsEnabled.ShouldBeTrue();
        (await verifier.VerifyAsync(token, Ct)).ShouldBeNull();
    }
}
