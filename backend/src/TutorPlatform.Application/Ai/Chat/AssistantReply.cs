using TutorPlatform.Application.Ai.Abstractions;

namespace TutorPlatform.Application.Ai.Chat;

/// <summary>
/// Luồng trả lời đã qua mọi kiểm tra (quyền, hạn mức, kiểm duyệt, Ollama) và đang giữ quyền sinh. Lớp Api đọc
/// <see cref="ReadAsync"/> để ghi SSE và <see cref="Dispose"/> khi response kết thúc (idempotent) để nhả quyền sinh kể cả khi
/// luồng không bao giờ được đọc.
/// </summary>
public sealed class AssistantReply(
    Func<CancellationToken, IAsyncEnumerable<AiStreamEvent>> source,
    IAiLease lease
) : IDisposable
{
    public IAsyncEnumerable<AiStreamEvent> ReadAsync(CancellationToken cancellationToken) =>
        source(cancellationToken);

    public void Dispose() => lease.Dispose();
}
