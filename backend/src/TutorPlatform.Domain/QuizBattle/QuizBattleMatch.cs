using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.QuizBattle;

/// <summary>
/// Một trận đấu trắc nghiệm 1-1. Bản ghi chỉ giữ vòng đời và kết quả; trạng thái sống khi đang chơi (câu hiện tại, hạn,
/// đáp án chờ) nằm trong bộ nhớ của <c>QuizBattleEngine</c> (chỉ đúng cho một instance) và được ghi vào CSDL một lần khi
/// kết thúc. <see cref="Code"/> 6 ký tự để mời bạn; <see cref="IsPublic"/> là trận do ghép nhanh tạo ra (chỉ trận này
/// mới vào hàng đợi ghép, mã của phòng riêng không bị ghép ngẫu nhiên).
/// </summary>
public sealed class QuizBattleMatch : AuditableEntity
{
    public const int CodeLength = 6;

    /// <summary>Bảng chữ cái của mã phòng: bỏ ký tự dễ nhầm (I, O, 0, 1).</summary>
    public const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private QuizBattleMatch() { }

    public string Code { get; private set; } = string.Empty;

    /// <summary>Slug môn hoặc <c>null</c> = trộn mọi môn.</summary>
    public string? SubjectKey { get; private set; }

    public int QuestionCount { get; private set; }

    public QuizBattleStatus Status { get; private set; }

    public bool IsPublic { get; private set; }

    /// <summary>Người tạo phòng.</summary>
    public Guid HostUserId { get; private set; }

    public DateTimeOffset? StartedAt { get; private set; }

    public DateTimeOffset? FinishedAt { get; private set; }

    public QuizBattleEndReason? EndReason { get; private set; }

    /// <summary>Đang mở: chiếm một suất "trận đang mở" của người chơi.</summary>
    public bool IsOpen => Status is QuizBattleStatus.Waiting or QuizBattleStatus.InProgress;

    public static QuizBattleMatch Create(
        string code,
        Guid hostUserId,
        string? subjectKey,
        bool isPublic,
        int questionCount,
        DateTimeOffset now
    )
    {
        if (
            hostUserId == Guid.Empty
            || !IsValidCode(code)
            || questionCount is < 1 or > 20
            || (subjectKey is not null && !QuizBattleQuestion.IsValidKey(subjectKey))
        )
        {
            throw new DomainException(
                "quiz_battle.invalid_match",
                DomainMessages.QuizBattleInvalidMatch
            );
        }

        return new QuizBattleMatch
        {
            Code = code,
            HostUserId = hostUserId,
            SubjectKey = subjectKey,
            IsPublic = isPublic,
            QuestionCount = questionCount,
            Status = QuizBattleStatus.Waiting,
            CreatedAt = now.ToUniversalTime(),
        };
    }

    public static bool IsValidCode(string? code) =>
        code is { Length: CodeLength }
        && code.All(c => CodeAlphabet.Contains(c, StringComparison.Ordinal));

    public void Start(DateTimeOffset now)
    {
        Require(Status == QuizBattleStatus.Waiting);
        Status = QuizBattleStatus.InProgress;
        StartedAt = now.ToUniversalTime();
    }

    /// <summary>Chơi hết các câu.</summary>
    public void Finish(DateTimeOffset now)
    {
        Require(Status == QuizBattleStatus.InProgress);
        Status = QuizBattleStatus.Finished;
        FinishedAt = now.ToUniversalTime();
        EndReason = QuizBattleEndReason.Completed;
    }

    /// <summary>Bỏ dở; <paramref name="reason"/> phải khác <see cref="QuizBattleEndReason.Completed"/>.</summary>
    public void Abandon(DateTimeOffset now, QuizBattleEndReason reason)
    {
        Require(IsOpen && reason != QuizBattleEndReason.Completed);
        Status = QuizBattleStatus.Abandoned;
        FinishedAt = now.ToUniversalTime();
        EndReason = reason;
    }

    private static void Require(bool condition)
    {
        if (!condition)
        {
            throw new DomainException(
                "quiz_battle.invalid_state",
                DomainMessages.QuizBattleInvalidState
            );
        }
    }
}
