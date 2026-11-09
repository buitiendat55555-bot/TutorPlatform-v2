using System.Collections.Concurrent;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Cổng sinh đồng thời: <c>SemaphoreSlim(MaxConcurrentGenerations)</c> + hàng đợi tối đa <c>QueueLimit</c> người chờ, chờ
/// tối đa <c>GateWaitTimeout</c>; mỗi người một lượt đang chạy. Singleton (trạng thái toàn tiến trình).
/// </summary>
public sealed class AiConcurrencyGate(AiSettings settings) : IAiConcurrencyGate, IDisposable
{
    private readonly SemaphoreSlim _slots = new(
        settings.MaxConcurrentGenerations,
        settings.MaxConcurrentGenerations
    );
    private readonly ConcurrentDictionary<Guid, byte> _active = new();
    private int _waiting;

    public async Task<Result<IAiLease>> AcquireAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        if (!_active.TryAdd(userId, 0))
        {
            return AiErrors.GenerationInProgress;
        }

        var acquired = false;
        try
        {
            // Còn chỗ trống ngay thì không tính vào hàng đợi.
            if (!_slots.Wait(0, CancellationToken.None))
            {
                if (Interlocked.Increment(ref _waiting) > settings.QueueLimit)
                {
                    Interlocked.Decrement(ref _waiting);
                    return AiErrors.Busy;
                }

                try
                {
                    acquired = await _slots.WaitAsync(settings.GateWaitTimeout, cancellationToken);
                }
                finally
                {
                    Interlocked.Decrement(ref _waiting);
                }

                if (!acquired)
                {
                    return AiErrors.Busy;
                }
            }
            else
            {
                acquired = true;
            }

            return Result<IAiLease>.Success(new Lease(this, userId));
        }
        finally
        {
            if (!acquired)
            {
                _active.TryRemove(userId, out _);
            }
        }
    }

    public void Dispose() => _slots.Dispose();

    private void Release(Guid userId)
    {
        _active.TryRemove(userId, out _);
        _slots.Release();
    }

    private sealed class Lease(AiConcurrencyGate gate, Guid userId) : IAiLease
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                gate.Release(userId);
            }
        }
    }
}
