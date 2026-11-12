using Mediator;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Speech;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Status;

/// <summary>Tình trạng trợ giảng AI cho UI (banner "đang tạm nghỉ", khoá ô nhập, nhãn "chạy trên máy", hạn mức còn lại).</summary>
/// <param name="Available">Chat dùng được ngay.</param>
/// <param name="Enabled">Tính năng bật (provider khác Disabled).</param>
/// <param name="Chat">Model chat sẵn sàng.</param>
/// <param name="Embeddings">Model embedding sẵn sàng.</param>
/// <param name="Speech">Chuyển giọng nói thành chữ dùng được.</param>
/// <param name="Model">Tên model chat đang cấu hình.</param>
/// <param name="Local">Luôn <c>true</c>: mọi xử lý chạy trên máy, không gửi dữ liệu ra ngoài.</param>
/// <param name="Quota">Hạn mức còn lại hôm nay (giờ Việt Nam) của chính người gọi.</param>
public sealed record AiStatusDto(
    bool Available,
    bool Enabled,
    bool Chat,
    bool Embeddings,
    bool Speech,
    string Model,
    bool Local,
    AiQuotaDto Quota
);

public sealed record GetAiStatusQuery : IQuery<Result<AiStatusDto>>;

public sealed class GetAiStatusQueryHandler(
    ICurrentUser currentUser,
    IAiAvailability availability,
    ISpeechToText speech,
    AiQuotaService quota
) : IQueryHandler<GetAiStatusQuery, Result<AiStatusDto>>
{
    public async ValueTask<Result<AiStatusDto>> Handle(
        GetAiStatusQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var s = await availability.GetAsync(cancellationToken);
        return new AiStatusDto(
            s.ChatAvailable,
            s.Enabled,
            s.Enabled && s.Reachable && s.ChatModelReady,
            s.Enabled && s.Reachable && s.EmbeddingModelReady,
            Speech: s.Enabled && speech.IsAvailable,
            s.ChatModel,
            Local: true,
            await quota.GetAsync(userId, cancellationToken)
        );
    }
}
