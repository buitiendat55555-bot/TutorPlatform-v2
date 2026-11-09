using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Application.Ai.Status;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>Body hỏi nhanh trợ giảng (không lưu).</summary>
public sealed record AskAssistantRequest(string? Content, AiMode? Mode);

/// <summary>
/// Trợ giảng AI cục bộ (GĐ7). Mọi endpoint chỉ cho học viên/gia sư (<see cref="Policies.AiUser"/>). Luồng trả lời là SSE —
/// lỗi kiểm trước khi mở luồng trả ProblemDetails đúng mã (400/401/409/429/503), lỗi giữa chừng là sự kiện <c>error</c>.
/// Hợp đồng chi tiết: <c>docs/ai-contract.md</c>.
/// </summary>
public sealed class AiEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/ai";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("AI").RequireAuthorization(Policies.AiUser);

        group
            .MapGet(
                "/status",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetAiStatusQuery(), ct)).ToHttpResult()
            )
            .WithName("GetAiStatus")
            .WithSummary(
                "Tình trạng trợ giảng: available (chat dùng được), enabled, chat/embeddings/speech, model, local=true."
                    + " Máy chạy mô hình tắt không làm endpoint này lỗi — available=false."
            )
            .Produces<AiStatusDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group
            .MapPost(
                "/chat",
                async (AskAssistantRequest request, ISender sender, CancellationToken ct) =>
                {
                    var result = await sender.Send(
                        new StreamChatCommand(
                            request.Content ?? string.Empty,
                            request.Mode ?? AiMode.Hint
                        ),
                        ct
                    );
                    return result.ToHttpResult(stream => new AssistantSseResult(stream));
                }
            )
            .WithMaxRequestBodySize(16 * 1024)
            .WithName("AskAssistant")
            .WithSummary(
                "Hỏi nhanh trợ giảng, trả luồng SSE (meta → citations → delta… → done | error). Không lưu. Tạm thời — hội thoại"
                    + " có lưu ở POST /api/ai/conversations/{id}/messages."
            )
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }
}
