using Mediator;
using Microsoft.AspNetCore.Mvc;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Ai.Chat;
using TutorPlatform.Application.Ai.Conversations;
using TutorPlatform.Application.Ai.Documents;
using TutorPlatform.Application.Ai.Homework;
using TutorPlatform.Application.Ai.Speech;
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
public sealed record SendAiMessageRequest(
    string? Content,
    AiMode? Mode,
    IReadOnlyList<Guid>? DocumentIds = null,
    Guid? LectureSessionId = null
);

/// <summary>Body xin gợi ý bài tập: đề bài đã đọc từ ảnh (người dùng xem/sửa) hoặc tự gõ.</summary>
/// <summary>Body xin gợi ý bài tập; <c>progressId</c> (Đợt 10, tuỳ chọn) để đọc tiến trình qua GET /homework/hints/progress/{id}.</summary>
public sealed record HomeworkHintsRequest(string? Problem, Guid? ProgressId = null);

/// <summary>Body tạo ghi chú học tập.</summary>
public sealed record CreateAiNoteRequest(string? Title, string? Text, Guid? BookingId);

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
            .RequireRateLimiting(RateLimiting.WritePolicy)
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
                            request.Mode,
                            request.DocumentIds,
                            request.LectureSessionId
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

        MapDocuments(group);
        MapTranscriptions(group);
        MapHomework(group);
    }

    private static void MapTranscriptions(RouteGroupBuilder group) =>
        group
            .MapPost(
                "/transcriptions",
                async (IFormFile? file, ISender sender, CancellationToken ct) =>
                {
                    if (file is null || file.Length == 0)
                    {
                        return (
                            await sender.Send(
                                new TranscribeAudioCommand(ReadOnlyMemory<byte>.Empty),
                                ct
                            )
                        ).ToHttpResult();
                    }

                    // Âm thanh chỉ nằm trong bộ nhớ (đã bị chặn bởi giới hạn thân yêu cầu): không lưu file tạm.
                    var audio = new byte[file.Length];
                    await using (var content = file.OpenReadStream())
                    {
                        await content.ReadExactlyAsync(audio, ct);
                    }

                    return (
                        await sender.Send(new TranscribeAudioCommand(audio), ct)
                    ).ToHttpResult();
                }
            )
            // Xác thực bằng Bearer header, không cookie => không có CSRF; tắt antiforgery mặc định của form binding.
            .DisableAntiforgery()
            .WithMaxRequestBodySize(RequestBodyLimit.AiTranscriptionMaxBodyBytes)
            .RequireRateLimiting(RateLimiting.AiTranscribePolicy)
            .WithName("TranscribeAiAudio")
            .WithSummary(
                "Chuyển giọng nói thành chữ cục bộ (multipart: file WAV PCM 16-bit, 16 kHz, mono, <= 60 giây và 2,5 MB). Trả { text, durationMs };"
                    + " văn bản điền vào ô nhập để người dùng sửa rồi mới gửi. Không lưu âm thanh. Sai định dạng => 400 ai.audio_invalid_format,"
                    + " quá dài => 400 ai.audio_too_long, thiếu model/thư viện => 503 ai.speech_unavailable. Tính vào hạn mức transcribe."
            )
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<TranscriptionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static void MapHomework(RouteGroupBuilder group)
    {
        group
            .MapPost(
                "/homework/read",
                async (IFormFile? image, ISender sender, CancellationToken ct) =>
                {
                    var bytes = ReadOnlyMemory<byte>.Empty;
                    if (image is { Length: > 0 })
                    {
                        // Ảnh chỉ nằm trong bộ nhớ (đã bị chặn bởi giới hạn thân yêu cầu): không lưu file tạm.
                        var buffer = new byte[image.Length];
                        await using (var content = image.OpenReadStream())
                        {
                            await content.ReadExactlyAsync(buffer, ct);
                        }

                        bytes = buffer;
                    }

                    return (
                        await sender.Send(new ReadHomeworkPhotoCommand(bytes), ct)
                    ).ToHttpResult();
                }
            )
            // Xác thực bằng Bearer header, không cookie => không có CSRF.
            .DisableAntiforgery()
            .WithMaxRequestBodySize(RequestBodyLimit.AiHomeworkImageMaxBodyBytes)
            .RequireRateLimiting(RateLimiting.AiTranscribePolicy)
            .WithName("ReadHomeworkPhoto")
            .WithSummary(
                "Đọc đề bài từ ảnh chụp bằng model thị giác cục bộ (multipart: image JPG/PNG/WebP, <= 6 MB). Trả { problem, durationMs }"
                    + " để người dùng xem/sửa rồi mới xin gợi ý. Không lưu ảnh. Sai ảnh => 400 ai.image_invalid; ảnh không có đề =>"
                    + " 400 ai.homework_no_problem; chưa có model đọc ảnh => 503 ai.vision_unavailable (client cho gõ đề). Hạn mức transcribe."
            )
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<HomeworkPhotoDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group
            .MapPost(
                "/homework/hints",
                async (HomeworkHintsRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new GetHomeworkHintsCommand(request.Problem, request.ProgressId),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithMaxRequestBodySize(16 * 1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("GetHomeworkHints")
            .WithSummary(
                "Gợi ý giải bài tập từng bước (problem 8-2000 ký tự): { problem, steps[{ title, hint }], answer, durationMs }. Client mở"
                    + " từng bước (Gợi ý tiếp), đáp án hiện sau cùng. Không lưu. Chậm (vài chục giây). Hạn mức generate."
            )
            .Produces<HomeworkHintsDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group
            .MapGet(
                "/homework/hints/progress/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetHomeworkProgressQuery(id), ct)).ToHttpResult()
            )
            .WithName("GetHomeworkHintsProgress")
            .WithSummary(
                "Tiến trình xin gợi ý (Đợt 10): stage Queued|Planning|Verifying|Writing|Done|Failed, elapsedMs, stageElapsedMs, fastMode."
                    + " App gửi progressId trong POST /homework/hints rồi đọc ở đây. Của người khác/hết hạn => 404 ai.homework_progress_not_found."
            )
            .Produces<HomeworkProgressDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapDocuments(RouteGroupBuilder group)
    {
        var documents = group.MapGroup("/documents");

        documents
            .MapGet(
                "",
                async (
                    Guid? bookingId,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListDocumentsQuery(
                                bookingId,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListAiDocuments")
            .WithSummary(
                "Tài liệu học tôi đọc được (của tôi hoặc của buổi học tôi tham gia), mới nhất trước (?bookingId=&page=&pageSize=)."
            )
            .Produces<PagedResult<LearningDocumentDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        documents
            .MapPost(
                "",
                async (
                    IFormFile? file,
                    [FromForm] Guid? bookingId,
                    [FromForm] string? title,
                    ISender sender,
                    CancellationToken ct
                ) =>
                {
                    await using var content = file?.OpenReadStream();
                    var result = await sender.Send(
                        new UploadDocumentCommand(
                            content,
                            file?.FileName,
                            file?.Length ?? 0,
                            bookingId,
                            title
                        ),
                        ct
                    );
                    return result.ToHttpResult(dto =>
                        TypedResults.Accepted($"{GroupPath}/documents/{dto.Id}", dto)
                    );
                }
            )
            // Xác thực bằng Bearer header, không cookie => không có CSRF; tắt antiforgery mặc định của form binding.
            .DisableAntiforgery()
            .WithMaxRequestBodySize(RequestBodyLimit.AiDocumentUploadMaxBodyBytes)
            .RequireRateLimiting(RateLimiting.AiDocumentUploadPolicy)
            .WithName("UploadAiDocument")
            .WithSummary(
                "Tải tài liệu học (multipart: file, bookingId?, title?). PDF, DOCX (không macro), .md, .txt <= 10 MB, kiểm bằng nội dung và"
                    + " khớp đuôi tên; hạn mức 100 MB/người (429 ai.document_quota_exceeded). Trả 202 với trạng thái Pending; trích văn bản + embedding"
                    + " chạy nền. Cùng nội dung tải lại trả bản cũ."
            )
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<LearningDocumentDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        documents
            .MapPost(
                "/notes",
                async (CreateAiNoteRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new CreateNoteCommand(request.Title, request.Text, request.BookingId),
                            ct
                        )
                    ).ToHttpResult(dto =>
                        TypedResults.Accepted($"{GroupPath}/documents/{dto.Id}", dto)
                    )
            )
            .WithMaxRequestBodySize(96 * 1024)
            .RequireRateLimiting(RateLimiting.AiDocumentUploadPolicy)
            .WithName("CreateAiNote")
            .WithSummary(
                "Tạo ghi chú học tập (title, text <= 20 000 ký tự, bookingId?) làm nguồn RAG; xử lý nền như tệp."
            )
            .Produces<LearningDocumentDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        documents
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetDocumentQuery(id), ct)).ToHttpResult()
            )
            .WithName("GetAiDocument")
            .WithSummary("Một tài liệu tôi đọc được; người khác nhận 404 ai.document_not_found.")
            .Produces<LearningDocumentDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        documents
            .MapGet(
                "/{id:guid}/chunks/{chunkId:guid}",
                async (Guid id, Guid chunkId, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetDocumentChunkQuery(id, chunkId), ct)).ToHttpResult()
            )
            .WithName("GetAiDocumentChunk")
            .WithSummary(
                "Mở đoạn được trích dẫn [n] (kèm tên tài liệu, trang); đoạn của tài liệu tôi không đọc được => 404."
            )
            .Produces<DocumentChunkDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        documents
            .MapGet(
                "/{id:guid}/file",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetDocumentFileQuery(id), ct)).ToFileResult()
            )
            .WithName("DownloadAiDocument")
            .WithSummary("Tải tệp gốc (luôn attachment, kèm CSP sandbox + nosniff).")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        documents
            .MapDelete(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new DeleteDocumentCommand(id), ct)).ToHttpResult()
            )
            .WithName("DeleteAiDocument")
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithSummary(
                "Xoá tài liệu và mọi đoạn/embedding của nó. Chỉ người tải hoặc gia sư của buổi học gắn kèm; người khác 404."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }
}
