using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Application.Ai.Conversations;
using TutorPlatform.Application.Ai.Status;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>Body mở cuộc trò chuyện.</summary>
public sealed record CreateAiConversationRequest(string? Title, Guid? SubjectId, Guid? BookingId);

/// <summary>Body đổi tiêu đề.</summary>
public sealed record RenameAiConversationRequest(string? Title);

/// <summary>Body gửi câu hỏi; <c>mode</c> bỏ trống = Hint (học viên) hoặc Explain (gia sư).</summary>
public sealed record SendAiMessageRequest(string? Content, AiMode? Mode);

/// <summary>
/// Trợ giảng AI cục bộ (GĐ7). Mọi endpoint chỉ cho học viên/gia sư (<see cref="Policies.AiUser"/>); cuộc trò chuyện riêng tư —
/// không phải chủ sở hữu nhận 404 (chống IDOR), kể cả Admin cũng không đọc. Luồng trả lời là SSE: lỗi kiểm trước khi mở luồng
/// trả ProblemDetails đúng mã (400/401/404/409/429/503), lỗi giữa chừng là sự kiện <c>error</c>. Hợp đồng: <c>docs/ai-contract.md</c>.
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
                "Tình trạng trợ giảng: available (chat dùng được), enabled, chat/embeddings/speech, model, local=true và hạn mức"
                    + " còn lại hôm nay (giờ Việt Nam). Máy chạy mô hình tắt không làm endpoint này lỗi — available=false."
            )
            .Produces<AiStatusDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        var conversations = group.MapGroup("/conversations");

        conversations
            .MapGet(
                "",
                async (int? page, int? pageSize, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListAiConversationsQuery(
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListAiConversations")
            .WithSummary("Cuộc trò chuyện của tôi, mới hoạt động nhất trước (?page=&pageSize=).")
            .Produces<PagedResult<AiConversationDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        conversations
            .MapPost(
                "",
                async (CreateAiConversationRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new CreateAiConversationCommand(
                                request.Title,
                                request.SubjectId,
                                request.BookingId
                            ),
                            ct
                        )
                    ).ToHttpResult(dto =>
                        TypedResults.Created($"{GroupPath}/conversations/{dto.Id}", dto)
                    )
            )
            .WithMaxRequestBodySize(8 * 1024)
            .WithName("CreateAiConversation")
            .WithSummary(
                "Mở cuộc trò chuyện (tuỳ chọn subjectId, bookingId — buổi học phải là của chính mình, ngược lại 404 booking.not_found)."
                    + " Tối đa 100 cuộc mỗi người (409 ai.conversation_limit)."
            )
            .Produces<AiConversationDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        conversations
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetAiConversationQuery(id), ct)).ToHttpResult()
            )
            .WithName("GetAiConversation")
            .WithSummary(
                "Một cuộc trò chuyện của tôi; không phải chủ sở hữu → 404 ai.conversation_not_found."
            )
            .Produces<AiConversationDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        conversations
            .MapPatch(
                "/{id:guid}",
                async (
                    Guid id,
                    RenameAiConversationRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new RenameAiConversationCommand(id, request.Title), ct)
                    ).ToHttpResult()
            )
            .WithMaxRequestBodySize(8 * 1024)
            .WithName("RenameAiConversation")
            .WithSummary("Đổi tiêu đề (1–120 ký tự).")
            .Produces<AiConversationDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        conversations
            .MapDelete(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new DeleteAiConversationCommand(id), ct)).ToHttpResult()
            )
            .WithName("DeleteAiConversation")
            .WithSummary("Xoá cứng cuộc trò chuyện và mọi tin của nó.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        conversations
            .MapGet(
                "/{id:guid}/messages",
                async (Guid id, Guid? before, int? limit, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListAiMessagesQuery(
                                id,
                                before,
                                limit ?? ListAiMessagesQuery.DefaultLimit
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListAiMessages")
            .WithSummary(
                "Lịch sử theo con trỏ, mới nhất trước: before = id tin cũ nhất đã có (trang kế = nextBefore), limit 1–100 (mặc định 30)."
            )
            .Produces<AiMessagePageDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        conversations
            .MapPost(
                "/{id:guid}/messages",
                async (
                    Guid id,
                    SendAiMessageRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                {
                    var result = await sender.Send(
                        new SendAssistantMessageCommand(
                            id,
                            request.Content ?? string.Empty,
                            request.Mode
                        ),
                        ct
                    );
                    return result.ToHttpResult(reply => new AssistantSseResult(reply));
                }
            )
            .WithMaxRequestBodySize(16 * 1024)
            .RequireRateLimiting(RateLimiting.AiChatPolicy)
            .WithName("SendAiMessage")
            .WithSummary(
                "Hỏi trợ giảng, trả luồng SSE (meta → citations → delta… → done | error | moderated). mode: Hint | Explain | Answer"
                    + " (bỏ trống: học viên Hint, gia sư Explain). Lỗi trước luồng: 400 validation_failed/ai.content_blocked,"
                    + " 404 ai.conversation_not_found, 409 ai.generation_in_progress/ai.conversation_full, 429 ai.rate_limited/"
                    + "ai.quota_exceeded, 503 ai.unavailable/ai.busy/ai.disabled. Nội dung tự hại nhận câu mẫu an toàn, không qua model."
            )
            .Produces(StatusCodes.Status200OK, contentType: "text/event-stream")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }
}
