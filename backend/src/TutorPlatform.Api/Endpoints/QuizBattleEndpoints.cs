using Mediator;
using TutorPlatform.Api.Infrastructure;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.QuizBattle;
using TutorPlatform.Infrastructure.Authorization;

namespace TutorPlatform.Api.Endpoints;

/// <summary>
/// Quiz Battle (đấu trắc nghiệm realtime 1-1). REST chỉ lo phòng: tạo phòng, vào bằng mã, ghép nhanh, lịch sử, bảng xếp
/// hạng, môn chơi được — chỉ học viên (<c>Student</c>). Trận chạy qua hub <c>/hubs/quiz-battle</c> (xem
/// <c>docs/realtime-contract.md</c> mục 4). Admin quản lý ngân hàng câu hỏi ở <c>/api/admin/quiz-battle/questions</c>.
/// </summary>
public sealed class QuizBattleEndpoints : IEndpointGroup
{
    public const string GroupPath = "/api/quiz-battle";
    public const string AdminGroupPath = "/api/admin/quiz-battle/questions";

    public void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(GroupPath)
            .WithTags("QuizBattle")
            .RequireAuthorization(Policies.Student)
            .RequireRateLimiting(RateLimiting.WritePolicy);

        group
            .MapGet(
                "/subjects",
                async (ISender sender, CancellationToken ct) =>
                    (await sender.Send(new ListQuizBattleSubjectsQuery(), ct)).ToHttpResult()
            )
            .WithName("ListQuizBattleSubjects")
            .WithSummary(
                "Môn chơi được (đủ câu hỏi cho một trận) kèm số câu sẵn có; subjectKey dùng khi tạo phòng/ghép nhanh."
            )
            .Produces<IReadOnlyList<QuizBattleSubjectDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/matches",
                async (CreateMatchRequest request, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new CreateMatchCommand(request), ct)).ToHttpResult()
            )
            .WithName("CreateQuizBattleMatch")
            .WithSummary(
                "Tạo phòng đấu riêng (status Waiting) và nhận mã 6 ký tự để mời bạn. subjectKey bỏ trống = trộn mọi môn. "
                    + "Quá số trận đang mở → 429 quiz_battle.too_many_open_matches; môn thiếu câu hỏi → 409 quiz_battle.not_enough_questions."
            )
            .Produces<MatchTicketDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/matches/join",
                async (JoinMatchRequest request, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new JoinMatchCommand(request), ct)).ToHttpResult()
            )
            .WithName("JoinQuizBattleMatch")
            .WithSummary(
                "Vào phòng bằng mã (không phân biệt hoa/thường). Chủ phòng nhận sự kiện OpponentJoined. Mã không có → 404 "
                    + "quiz_battle.match_not_found; tự vào phòng của mình → 400 quiz_battle.cannot_join_own; phòng đã bắt đầu/hết hạn → "
                    + "409 quiz_battle.match_unavailable; đủ người → 409 quiz_battle.match_full. Đã ở trong phòng thì trả lại vé hiện tại."
            )
            .Produces<MatchTicketDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapPost(
                "/matches/quick",
                async (QuickMatchRequest request, ISender sender, CancellationToken ct) =>
                    (await sender.Send(new QuickMatchCommand(request), ct)).ToHttpResult()
            )
            .WithName("QuickQuizBattleMatch")
            .WithSummary(
                "Ghép nhanh: vào phòng chờ công khai cùng môn (cũ nhất trước) hoặc tạo phòng công khai mới và chờ. "
                    + "opponent null nghĩa là đang chờ; khi có người ghép vào, chủ phòng nhận OpponentJoined."
            )
            .Produces<MatchTicketDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/matches/mine",
                async (int? page, int? pageSize, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(
                            new GetMyMatchesQuery(
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("ListMyQuizBattleMatches")
            .WithSummary(
                "Lịch sử trận của tôi (cả đang chờ/đang chơi), mới nhất trước: đối thủ, điểm hai bên, kết cục Win/Loss/Draw."
            )
            .Produces<PagedResult<MyMatchDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group
            .MapGet(
                "/leaderboard",
                async (
                    string? period,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new GetLeaderboardQuery(
                                period ?? "all",
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("GetQuizBattleLeaderboard")
            .WithSummary(
                "Bảng xếp hạng theo số trận thắng rồi tổng điểm; period=week (7 ngày gần nhất) hoặc all (mặc định). Chỉ tính trận "
                    + "chơi hết các câu. Chỉ có tên hiển thị (không email); isMe đánh dấu dòng của tôi."
            )
            .Produces<PagedResult<LeaderboardEntryDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        MapAdmin(app);
    }

    private static void MapAdmin(IEndpointRouteBuilder app)
    {
        var admin = app.MapGroup(AdminGroupPath)
            .WithTags("Admin")
            .RequireAuthorization(Policies.Admin);

        admin
            .MapGet(
                "",
                async (
                    string? subjectKey,
                    bool? isActive,
                    int? page,
                    int? pageSize,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(
                            new ListAdminQuizBattleQuestionsQuery(
                                subjectKey,
                                isActive,
                                page ?? 1,
                                pageSize ?? PageRequest.DefaultPageSize
                            ),
                            ct
                        )
                    ).ToHttpResult()
            )
            .WithName("AdminListQuizBattleQuestions")
            .WithSummary(
                "Ngân hàng câu hỏi (kèm đáp án đúng), lọc theo subjectKey và isActive; phân trang."
            )
            .Produces<PagedResult<AdminQuizBattleQuestionDto>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        admin
            .MapPost(
                "",
                async (QuizBattleQuestionRequest request, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new CreateQuizBattleQuestionCommand(request), ct)
                    ).ToHttpResult(dto => TypedResults.Created($"{AdminGroupPath}/{dto.Id}", dto))
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminCreateQuizBattleQuestion")
            .WithSummary(
                "Thêm câu hỏi: đúng 4 lựa chọn khác nhau, correctIndex 0-3, có giải thích. Nội dung trùng → 409 quiz_battle.question_duplicate."
            )
            .Produces<AdminQuizBattleQuestionDto>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin
            .MapPut(
                "/{id:guid}",
                async (
                    Guid id,
                    QuizBattleQuestionRequest request,
                    ISender sender,
                    CancellationToken ct
                ) =>
                    (
                        await sender.Send(new UpdateQuizBattleQuestionCommand(id, request), ct)
                    ).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminUpdateQuizBattleQuestion")
            .WithSummary(
                "Thay nội dung câu hỏi; isActive bỏ trống thì giữ nguyên. Trận đang chơi đã chụp câu cũ trong bộ nhớ nên không bị ảnh hưởng."
            )
            .Produces<AdminQuizBattleQuestionDto>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        admin
            .MapPost(
                "/{id:guid}/deactivate",
                async (Guid id, ISender sender, CancellationToken ct) =>
                    (
                        await sender.Send(new DeactivateQuizBattleQuestionCommand(id), ct)
                    ).ToHttpResult()
            )
            .RequireRateLimiting(RateLimiting.WritePolicy)
            .WithName("AdminDeactivateQuizBattleQuestion")
            .WithSummary(
                "Ngừng dùng câu hỏi (không xoá vì đáp án các trận cũ trỏ về nó); không còn được chọn cho trận mới."
            )
            .Produces<AdminQuizBattleQuestionDto>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
    }
}
