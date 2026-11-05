using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Chat 1-1 qua REST (GD4 — R1–R4): danh sách hội thoại, mở hội thoại, lịch sử theo con trỏ, gửi tin (cùng Command với hub
/// <c>SendMessage</c>), đánh dấu đã đọc, tải lên/tải về đính kèm. Chỉ học viên/gia sư; không phải thành viên → 404 (kiểm
/// ở handler). Sự kiện realtime xem <c>/hubs/chat</c>.
/// </summary>
public sealed class ConversationEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/conversations";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath)
            .WithTags("Chat")
            .RequireAuthorization(Policies.ChatUser);

        group
            .MapGet(
                "",
                async (int? page, int? pageSize, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListConversationsQuery(
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListConversations")
            .WithSummary(
                "Hội thoại của tôi, tin mới nhất trước: đối phương (id tài khoản, họ tên, vai trò, id hồ sơ gia sư), tin cuối"
                    + " (rút gọn 100 ký tự), số tin chưa đọc."
            )
            .Produces<PagedResult<ConversationDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group
            .MapPost(
                "",
                async (StartConversationRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new StartConversationCommand(request.TutorId, request.StudentId),
                            ct
                        )
                    ).ToHttpResult(result =>
                        result.Created
                            ? TypedResults.Created(
                                $"{GroupPath}/{result.Conversation.Id}/messages",
                                result.Conversation
                            )
                            : TypedResults.Ok(result.Conversation)
                    )
            )
            .RequireRateLimiting(RateLimiting.ChatConversationCreatePolicy)
            .WithName("StartConversation")
            .WithSummary(
                "Mở hội thoại (idempotent: đã có → 200, mới → 201). Học viên gửi tutorId (id hồ sơ gia sư đã duyệt, không bị"
                    + " khoá; ngược lại 404 chat.tutor_not_found). Gia sư gửi studentId (học viên đã có lịch ĐÃ THANH TOÁN với mình;"
                    + " ngược lại 404 chat.student_not_found). Sai trường theo vai trò → 400 chat.invalid_target."
            )
            .Produces<ConversationDto>()
            .Produces<ConversationDto>(StatusCodes.Status201Created)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}/messages",
                async (Guid id, Guid? before, int? limit, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new ListMessagesQuery(
                                id,
                                before,
                                limit ?? ListMessagesQuery.DefaultLimit
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListConversationMessages")
            .WithSummary(
                "Lịch sử theo con trỏ, mới nhất trước: before = id tin cũ nhất đã có (trang kế = nextBefore), limit 1–100 (mặc"
                    + " định 30). Ổn định theo (sentAt, id) khi có tin mới chen vào."
            )
            .Produces<MessagePageDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapPost(
                "/{id:guid}/messages",
                async (Guid id, SendMessageRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new SendMessageCommand(
                                id,
                                request.Type,
                                request.Content,
                                request.AttachmentId,
                                request.ClientMessageId
                            ),
                            ct
                        )
                    ).ToHttpResult(dto => TypedResults.Created((string?)null, dto))
            )
            .WithName("SendConversationMessage")
            .WithSummary(
                "Gửi tin (cùng logic với hub SendMessage): type Text (content ≤ 4000) | Image | File (attachmentId của chính"
                    + " mình trong hội thoại, ảnh phải là tệp ảnh). Đẩy MessageReceived tới cả hai người. Vượt giới hạn"
                    + " Chat:MessagePermitLimit/Chat:MessageWindowSeconds → 429 chat.rate_limited."
            )
            .Produces<MessageDto>(StatusCodes.Status201Created)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/{id:guid}/read",
                async (Guid id, MarkReadRequest? request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new MarkConversationReadCommand(id, request?.UpToMessageId),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("MarkConversationRead")
            .WithSummary(
                "Đánh dấu đã đọc tới upToMessageId (bỏ trống = tin mới nhất); mốc không lùi. Đẩy ConversationRead tới đối phương."
                    + " Tối đa 20 lần/10 giây mỗi người (429 chat.rate_limited)."
            )
            .Produces<ConversationReadDto>()
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/{id:guid}/attachments",
                async (Guid id, IFormFile? file, ISender sender, CancellationToken ct) =>
                {
                    await using var content = file?.OpenReadStream();
                    var result = await sender.Send(
                        new UploadChatAttachmentCommand(
                            id,
                            content,
                            file?.FileName,
                            file?.Length ?? 0
                        ),
                        ct
                    );
                    return result.ToHttpResult(attachment =>
                        TypedResults.Created(AttachmentPath(id, attachment.Id), attachment)
                    );
                }
            )
            // Xác thực bằng Bearer header, không cookie → không có CSRF; tắt antiforgery mặc định của form binding.
            .DisableAntiforgery()
            .WithMaxRequestBodySize(RequestBodyLimit.ChatAttachmentUploadMaxBodyBytes)
            .RequireRateLimiting(RateLimiting.ChatAttachmentUploadPolicy)
            .WithName("UploadConversationAttachment")
            .WithSummary(
                "Tải tệp lên trước khi gửi tin Image/File (multipart: file). ≤ 10 MB; JPEG/PNG/WebP/GIF/PDF/DOCX/XLSX/PPTX/TXT"
                    + " kiểm bằng nội dung và khớp đuôi tên. Hạn mức mỗi người: 50 MB tệp chưa gắn tin, 200 MB/24 giờ"
                    + " (429 chat.attachment_quota_exceeded). Tệp không gắn tin sau 1 giờ bị dọn."
            )
            .Produces<ChatAttachmentDto>(StatusCodes.Status201Created)
            .ProducesActionErrors()
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/{id:guid}/attachments/{attachmentId:guid}",
                async (Guid id, Guid attachmentId, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new GetChatAttachmentFileQuery(id, attachmentId), ct)
                    ).ToFileResult()
            )
            .WithName("DownloadConversationAttachment")
            .WithSummary(
                "Tải đính kèm (thành viên hội thoại; tệp chưa gắn tin chỉ người tải lên). Ảnh inline, tệp khác attachment;"
                    + " luôn kèm CSP sandbox + nosniff."
            )
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    public static string AttachmentPath(Guid conversationId, Guid attachmentId) =>
        $"{GroupPath}/{conversationId}/attachments/{attachmentId}";
}
