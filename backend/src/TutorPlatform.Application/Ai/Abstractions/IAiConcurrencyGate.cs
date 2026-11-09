using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Abstractions;

/// <summary>Quyền sinh đang giữ; <see cref="IDisposable.Dispose"/> nhả (idempotent).</summary>
public interface IAiLease : IDisposable;

/// <summary>
/// Cổng giới hạn số lượt sinh đồng thời của cả máy (CPU/GPU chỉ chạy được ít lượt) + mỗi người một lượt.
/// Hàng đợi đầy hoặc chờ quá lâu ⇒ <c>ai.busy</c> (503); người đã có lượt đang chạy ⇒ <c>ai.generation_in_progress</c> (409).
/// </summary>
public interface IAiConcurrencyGate
{
    Task<Result<IAiLease>> AcquireAsync(Guid userId, CancellationToken cancellationToken);
}
