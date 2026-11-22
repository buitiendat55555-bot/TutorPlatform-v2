using Microsoft.Extensions.DependencyInjection;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.IntegrationTests.Infrastructure;

/// <summary>Bọc <see cref="EfSecurityStampLookup"/> và đếm số lần thật sự chạm CSDL.</summary>
public sealed class CountingSecurityStampLookup(IServiceScopeFactory scopeFactory)
    : ISecurityStampLookup
{
    private readonly EfSecurityStampLookup _inner = new(scopeFactory);
    private int _calls;

    public int Calls => Volatile.Read(ref _calls);

    public Task<SecurityStampSnapshot?> FindAsync(Guid userId, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        return _inner.FindAsync(userId, cancellationToken);
    }
}
