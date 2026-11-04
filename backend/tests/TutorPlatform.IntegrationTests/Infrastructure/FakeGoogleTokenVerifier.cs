using System.Collections.Concurrent;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>ID token Google giả mà test đăng ký trước: token → thông tin người dùng Google.</summary>
public sealed class FakeGoogleTokens
{
    private readonly ConcurrentDictionary<string, GoogleUserInfo> _tokens = new(
        StringComparer.Ordinal
    );

    /// <summary>Đăng ký một ID token giả hợp lệ; trả lại chính token để dùng trong request.</summary>
    public string Issue(GoogleUserInfo user)
    {
        var token = $"google-id-token-{Guid.NewGuid():N}";
        _tokens[token] = user;
        return token;
    }

    public GoogleUserInfo? Find(string idToken) => _tokens.GetValueOrDefault(idToken);

    public void Clear() => _tokens.Clear();
}

/// <summary>
/// Thay <c>GoogleTokenVerifier</c> trong test (không gọi Google). Bật/tắt theo cùng cấu hình
/// <c>Auth:Google:ClientIds</c> như bản thật.
/// </summary>
public sealed class FakeGoogleTokenVerifier(
    FakeGoogleTokens tokens,
    IOptions<GoogleAuthOptions> options
) : IGoogleTokenVerifier
{
    public bool IsEnabled => options.Value.IsConfigured;

    public Task<GoogleUserInfo?> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default
    ) => Task.FromResult(IsEnabled ? tokens.Find(idToken) : null);
}
