using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Ai.Matching;
using TutorPlatform.Application.Ai.Study;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Domain.Ai;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>Body sinh quiz; <c>count</c> 5 đến 10 (mặc định 5), <c>difficulty</c> mặc định Medium.</summary>
public sealed record GenerateAiQuizRequest(
    IReadOnlyList<Guid>? DocumentIds,
    Guid? BookingId,
    string? Topic,
    int? Count,
    StudyDifficulty? Difficulty
);

/// <summary>Body sinh flashcard; <c>count</c> 5 đến 20 (mặc định 10).</summary>
public sealed record GenerateAiFlashcardsRequest(
    IReadOnlyList<Guid>? DocumentIds,
    Guid? BookingId,
    string? Topic,
    int? Count
);

/// <summary>Body tóm tắt buổi học.</summary>
public sealed record SummarizeAiSessionRequest(Guid BookingId, Guid? SessionId);

/// <summary>Body "Tạo bài ôn từ buổi này": id buổi 1-1 hoặc id lớp học nhóm.</summary>
public sealed record CreateAiSessionReviewRequest(Guid SessionId);

/// <summary>Body lập kế hoạch học tập.</summary>
public sealed record CreateAiStudyPlanRequest(
    string? Goal,
    int? Weeks,
    int? HoursPerWeek,
    Guid? SubjectId
);

/// <summary>Body gợi ý gia sư: mô tả nhu cầu bằng ngôn ngữ tự nhiên, tối đa 500 ký tự.</summary>
public sealed record RecommendAiTutorsRequest(string? Need);

/// <summary>Body nộp bài quiz: <c>answers[i]</c> là lựa chọn 0 đến 3 của câu i (-1 = bỏ trống).</summary>
public sealed record SubmitAiQuizAttemptRequest(IReadOnlyList<int>? Answers);

/// <summary>Body chia sẻ; <c>shared</c> mặc định true, false để thu hồi.</summary>
public sealed record ShareAiStudyItemRequest(bool? Shared);

/// <summary>
/// Sinh nội dung học tập bằng AI (quiz, flashcard, tóm tắt buổi học, kế hoạch). Không stream: trả JSON sau khi đã kiểm schema
/// (thử lại tối đa 2 lần, vẫn sai ⇒ 502 <c>ai.invalid_output</c>). Quiz do gia sư chia sẻ giấu đáp án tới khi người xem nộp bài.
/// Hợp đồng: <c>docs/ai-contract.md</c>.
/// </summary>
public sealed class AiStudyEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/ai";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath).WithTags("AI").RequireAuthorization(Policies.AiUser);

        MapGenerate(group);
        MapTutorRecommendations(group);
        MapItems(group);
    }

    private static void MapGenerate(RouteGroupBuilder group)
    {
        group
            .MapPost(
                "/quizzes",
                async (GenerateAiQuizRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new GenerateQuizCommand(
                                request.DocumentIds,
                                request.BookingId,
                                request.Topic,
                                request.Count ?? StudyLimits.QuizMin,
                                request.Difficulty ?? StudyDifficulty.Medium
                            ),
                            ct
                        )
                    ).ToHttpResult(Created)
            )
            .WithMaxRequestBodySize(8 * 1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("GenerateAiQuiz")
            .WithSummary(
                "Sinh quiz trắc nghiệm 4 lựa chọn (count 5-10, difficulty Easy|Medium|Hard) từ documentIds / tài liệu của bookingId / topic."
                    + " Cần ít nhất một nguồn hoặc topic (400 ai.study_no_source). Chậm (vài chục giây): client nên hiện tiến trình."
            )
            .WithGenerateResponses();

        group
            .MapPost(
                "/flashcards",
                async (GenerateAiFlashcardsRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new GenerateFlashcardsCommand(
                                request.DocumentIds,
                                request.BookingId,
                                request.Topic,
                                request.Count ?? 10
                            ),
                            ct
                        )
                    ).ToHttpResult(Created)
            )
            .WithMaxRequestBodySize(8 * 1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("GenerateAiFlashcards")
            .WithSummary("Sinh bộ flashcard (count 5-20); nguồn như quiz.")
            .WithGenerateResponses();

        group
            .MapPost(
                "/summaries",
                async (SummarizeAiSessionRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new SummarizeSessionCommand(request.BookingId, request.SessionId),
                            ct
                        )
                    ).ToHttpResult(Created)
            )
            .WithMaxRequestBodySize(4 * 1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("SummarizeAiSession")
            .WithSummary(
                "Tóm tắt buổi học của booking tôi tham gia từ tài liệu + ghi chú của booking và chữ trên bảng trắng mới nhất (không dùng chat)."
                    + " Booking không phải của tôi => 404; không có nguồn => 400 ai.study_no_source."
            )
            .WithGenerateResponses();

        group
            .MapPost(
                "/study-plans",
                async (CreateAiStudyPlanRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new CreateStudyPlanCommand(
                                request.Goal ?? string.Empty,
                                request.Weeks ?? 4,
                                request.HoursPerWeek ?? 5,
                                request.SubjectId
                            ),
                            ct
                        )
                    ).ToHttpResult(Created)
            )
            .WithMaxRequestBodySize(8 * 1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("CreateAiStudyPlan")
            .WithSummary(
                "Lập kế hoạch học tập (goal <= 500 ký tự, weeks 1-12, hoursPerWeek 1-20, subjectId?) kèm mục tiêu hồ sơ và giờ học sắp tới (chỉ môn + giờ)."
            )
            .WithGenerateResponses();

        group
            .MapPost(
                "/session-reviews",
                async (
                    CreateAiSessionReviewRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new GenerateSessionReviewCommand(request.SessionId), ct)
                    ).ToHttpResult(dto =>
                        TypedResults.Created($"{GroupPath}/study-items/{dto.Flashcards.Id}", dto)
                    )
            )
            .RequireAuthorization(Policies.Student)
            .WithMaxRequestBodySize(1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("CreateAiSessionReview")
            .WithSummary(
                "Bài ôn sau buổi học (học viên): từ lời giảng đã chép + tóm tắt tự động, AI soạn 8 thẻ ghi nhớ rồi 4 câu trắc nghiệm (quiz null nếu không soạn đạt)."
                    + " Không phải học viên của buổi => 404; buổi chưa hết giờ => 409 ai.review_not_ended; chưa có lời giảng/tóm tắt => 400 ai.review_no_lecture. Chậm (1-3 phút)."
            )
            .WithGenerateResponses<SessionReviewDto>();

        // Đợt 8: bài ôn chạy nền — trả 202 ngay, app hỏi trạng thái từng bước; xong/lỗi có thông báo.
        group
            .MapPost(
                "/session-reviews/jobs",
                async (
                    CreateAiSessionReviewRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new StartSessionReviewJobCommand(request.SessionId), ct)
                    ).ToHttpResult(dto =>
                        TypedResults.Accepted($"{GroupPath}/session-reviews/jobs/{dto.Id}", dto)
                    )
            )
            .RequireAuthorization(Policies.Student)
            .WithMaxRequestBodySize(1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("StartAiSessionReviewJob")
            .WithSummary(
                "Bắt đầu soạn bài ôn sau buổi học CHẠY NỀN (học viên): kiểm quyền + gom lời giảng/tóm tắt ngay rồi xếp hàng, trả 202 kèm trạng thái"
                    + " (step Queued/Reading/Flashcards/Quiz/Done/Failed). Đang có việc cho buổi này => trả lại việc đó."
                    + " Lỗi như POST /session-reviews (404/409/400); máy AI không sẵn sàng => 503; quá 2 việc/người => 409; hàng đợi đầy => 503 ai.busy."
                    + " Trạng thái giữ trong bộ nhớ 6 giờ, mất khi API khởi động lại."
            )
            .Produces<SessionReviewJobDto>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group
            .MapGet(
                "/session-reviews/jobs/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetSessionReviewJobQuery(id), ct)).ToHttpResult()
            )
            .RequireAuthorization(Policies.Student)
            .WithName("GetAiSessionReviewJob")
            .WithSummary(
                "Trạng thái một việc soạn bài ôn của tôi (review có khi step = Done). Của người khác/hết hạn => 404 ai.review_job_not_found."
            )
            .Produces<SessionReviewJobDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group
            .MapGet(
                "/session-reviews/jobs/latest",
                async (Guid sessionId, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new GetLatestSessionReviewJobQuery(sessionId), ct)
                    ).ToHttpResult()
            )
            .RequireAuthorization(Policies.Student)
            .WithName("GetLatestAiSessionReviewJob")
            .WithSummary(
                "Việc soạn bài ôn mới nhất của tôi cho buổi ?sessionId= (mở lại màn thì nối tiếp tiến trình/kết quả). Chưa có => 404."
            )
            .Produces<SessionReviewJobDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static void MapTutorRecommendations(RouteGroupBuilder group) =>
        group
            .MapPost(
                "/tutor-recommendations",
                async (RecommendAiTutorsRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new RecommendTutorsQuery(request.Need ?? string.Empty),
                            ct
                        )
                    ).ToHttpResult()
            )
            .RequireAuthorization(Policies.Student)
            .WithMaxRequestBodySize(4 * 1024)
            .RequireRateLimiting(RateLimiting.AiGeneratePolicy)
            .WithName("RecommendAiTutors")
            .WithSummary(
                "Gợi ý 5 gia sư từ mô tả nhu cầu (need <= 500 ký tự): model trích bộ lọc (môn, cấp, hình thức, ngân sách, khu vực) kiểm theo danh mục thật,"
                    + " SQL lọc hồ sơ Approved, xếp theo độ gần embedding; matchReasons dựng từ dữ liệu. Chỉ Student (Tutor => 403). Tính vào hạn mức sinh."
                    + " Ollama tắt => 503 (UI dùng bộ lọc thường)."
            )
            .Produces<TutorRecommendationsDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

    private static void MapItems(RouteGroupBuilder group)
    {
        var items = group.MapGroup("/study-items");

        items
            .MapGet(
                "",
                async (
                    StudyItemKind? kind,
                    Guid? bookingId,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListStudyItemsQuery(
                                kind,
                                bookingId,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListAiStudyItems")
            .WithSummary(
                "Nội dung học tập tôi xem được (của tôi và được gia sư chia sẻ), mới nhất trước (?kind=Quiz|Flashcards|Summary|StudyPlan&bookingId=&page=&pageSize=)."
            )
            .Produces<PagedResult<StudyItemSummaryDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        items
            .MapGet(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new GetStudyItemQuery(id), ct)).ToHttpResult()
            )
            .WithName("GetAiStudyItem")
            .WithSummary(
                "Một nội dung học tập tôi xem được. Quiz do người khác chia sẻ: correctIndex/explanation = null cho tới khi tôi nộp bài."
                    + " Không có quyền => 404 ai.study_item_not_found."
            )
            .Produces<StudyItemDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        items
            .MapDelete(
                "/{id:guid}",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new DeleteStudyItemCommand(id), ct)).ToHttpResult()
            )
            .WithName("DeleteAiStudyItem")
            .WithSummary(
                "Xoá nội dung của chính tôi (kèm các lần làm quiz); của người khác => 404."
            )
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        items
            .MapPost(
                "/{id:guid}/share",
                async (
                    Guid id,
                    ShareAiStudyItemRequest? request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ShareStudyItemCommand(id, request?.Shared ?? true),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithMaxRequestBodySize(1024)
            .RequireRateLimiting(RateLimiting.AiStudyWritePolicy)
            .WithName("ShareAiStudyItem")
            .WithSummary(
                "Chia sẻ (shared=true, mặc định) hoặc thu hồi nội dung gắn buổi học cho học viên của buổi. Chỉ gia sư của buổi, là người tạo"
                    + " (403 ai.study_share_not_allowed); không phải người tạo => 404."
            )
            .Produces<StudyItemDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        items
            .MapPost(
                "/{id:guid}/quiz-attempts",
                async (
                    Guid id,
                    SubmitAiQuizAttemptRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new SubmitQuizAttemptCommand(id, request.Answers), ct)
                    ).ToHttpResult()
            )
            .WithMaxRequestBodySize(2 * 1024)
            .RequireRateLimiting(RateLimiting.AiStudyWritePolicy)
            .WithName("SubmitAiQuizAttempt")
            .WithSummary(
                "Nộp bài quiz, chấm ở server: answers có đúng một phần tử mỗi câu (0-3, -1 bỏ trống). Trả điểm, đáp án đúng và giải thích."
            )
            .Produces<QuizAttemptDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static IResult Created(StudyItemDto dto) =>
        TypedResults.Created($"{GroupPath}/study-items/{dto.Id}", dto);
}

internal static class AiStudyEndpointDocs
{
    public static RouteHandlerBuilder WithGenerateResponses(this RouteHandlerBuilder builder) =>
        builder.WithGenerateResponses<StudyItemDto>();

    public static RouteHandlerBuilder WithGenerateResponses<T>(this RouteHandlerBuilder builder) =>
        builder
            .Produces<T>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
}
