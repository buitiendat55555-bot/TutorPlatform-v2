using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;

namespace TutorPlatform.Application.QuizBattle;

/// <summary>
/// Lỗi Quiz Battle (<c>quiz_battle.*</c>). Không phải người chơi của trận ⇒ cùng <see cref="MatchNotFound"/> với trận không
/// tồn tại (chống IDOR). Hub chỉ trả mã lỗi qua <c>HubException</c>.
/// </summary>
public static class QuizBattleErrors
{
    public static Error MatchNotFound { get; } =
        Error.NotFound("quiz_battle.match_not_found", Messages.QuizBattleMatchNotFound);

    /// <summary>Phòng đã bắt đầu/kết thúc/hết hạn, không còn nhận người.</summary>
    public static Error MatchUnavailable { get; } =
        Error.Conflict("quiz_battle.match_unavailable", Messages.QuizBattleMatchUnavailable);

    public static Error MatchFull { get; } =
        Error.Conflict("quiz_battle.match_full", Messages.QuizBattleMatchFull);

    public static Error CannotJoinOwn { get; } =
        Error.Validation("quiz_battle.cannot_join_own", Messages.QuizBattleCannotJoinOwn);

    public static Error TooManyOpenMatches { get; } =
        Error.TooManyRequests(
            "quiz_battle.too_many_open_matches",
            Messages.QuizBattleTooManyOpenMatches
        );

    public static Error NotEnoughQuestions { get; } =
        Error.Conflict("quiz_battle.not_enough_questions", Messages.QuizBattleNotEnoughQuestions);

    public static Error CodeCollision { get; } =
        Error.Conflict("quiz_battle.code_collision", Messages.QuizBattleCodeCollision);

    public static Error QuestionNotFound { get; } =
        Error.NotFound("quiz_battle.question_not_found", Messages.QuizBattleQuestionNotFound);

    public static Error QuestionDuplicate { get; } =
        Error.Conflict("quiz_battle.question_duplicate", Messages.QuizBattleQuestionDuplicate);

    // Lỗi của hub (phòng đang chạy).

    public static Error NotJoined { get; } =
        Error.Validation("quiz_battle.not_joined", Messages.QuizBattleNotJoined);

    public static Error AlreadyInMatch { get; } =
        Error.Conflict("quiz_battle.already_in_match", Messages.QuizBattleAlreadyInMatch);

    public static Error AlreadyStarted { get; } =
        Error.Conflict("quiz_battle.already_started", Messages.QuizBattleAlreadyStarted);

    public static Error NotInProgress { get; } =
        Error.Validation("quiz_battle.not_in_progress", Messages.QuizBattleNotInProgress);

    public static Error QuestionClosed { get; } =
        Error.Validation("quiz_battle.question_closed", Messages.QuizBattleQuestionClosed);

    public static Error AlreadyAnswered { get; } =
        Error.Conflict("quiz_battle.already_answered", Messages.QuizBattleAlreadyAnswered);

    public static Error RateLimited { get; } =
        Error.TooManyRequests("quiz_battle.rate_limited", Messages.QuizBattleRateLimited);

    public static Error InvalidChoice { get; } =
        Error.Validation(Error.ValidationCode, Messages.QuizBattleChoiceInvalid);

    /// <summary>Vi phạm bất biến miền (<c>quiz_battle.invalid_*</c>) → 400 giữ mã và thông điệp của miền.</summary>
    public static Error FromDomain(DomainException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        return Error.Validation(exception.Code, exception.Message);
    }
}
