using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai;

/// <summary>Kiểm tra dùng chung trước khi nhận việc AI: tính năng bật và máy chạy mô hình sẵn sàng.</summary>
public sealed class AiPreconditions(IAiAvailability availability)
{
    /// <summary>Lỗi 503 nếu chat không dùng được; <c>null</c> nếu sẵn sàng.</summary>
    public async Task<Error?> CheckChatAsync(CancellationToken cancellationToken)
    {
        var snapshot = await availability.GetAsync(cancellationToken);
        if (!snapshot.Enabled)
        {
            return AiErrors.Disabled;
        }

        return snapshot.ChatAvailable ? null : AiErrors.Unavailable;
    }

    /// <summary>Như <see cref="CheckChatAsync"/> nhưng cho embedding (RAG, gợi ý gia sư).</summary>
    public async Task<Error?> CheckEmbeddingsAsync(CancellationToken cancellationToken)
    {
        var snapshot = await availability.GetAsync(cancellationToken);
        if (!snapshot.Enabled)
        {
            return AiErrors.Disabled;
        }

        return snapshot.EmbeddingsAvailable ? null : AiErrors.Unavailable;
    }
}
