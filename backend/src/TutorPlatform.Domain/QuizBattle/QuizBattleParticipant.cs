using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.QuizBattle;

/// <summary>
/// Người chơi trong một trận. <see cref="Seat"/> 1 là chủ phòng, 2 là người vào sau: unique <c>(match_id, seat)</c> chặn hai
/// người cùng chiếm một suất khi vào phòng song song. Kết quả được điền khi trận kết thúc.
/// </summary>
public sealed class QuizBattleParticipant : AuditableEntity
{
    public const int HostSeat = 1;
    public const int GuestSeat = 2;

    private QuizBattleParticipant() { }

    public Guid MatchId { get; private set; }

    public Guid UserId { get; private set; }

    public int Seat { get; private set; }

    public int Score { get; private set; }

    public int CorrectCount { get; private set; }

    /// <summary>Hạng 1-based (cùng điểm cùng hạng); <c>null</c> khi trận chưa kết thúc.</summary>
    public int? Rank { get; private set; }

    public bool IsWinner { get; private set; }

    public static QuizBattleParticipant Create(
        Guid matchId,
        Guid userId,
        int seat,
        DateTimeOffset now
    )
    {
        if (matchId == Guid.Empty || userId == Guid.Empty || seat is not (HostSeat or GuestSeat))
        {
            throw new DomainException(
                "quiz_battle.invalid_match",
                DomainMessages.QuizBattleInvalidMatch
            );
        }

        return new QuizBattleParticipant
        {
            MatchId = matchId,
            UserId = userId,
            Seat = seat,
            CreatedAt = now.ToUniversalTime(),
        };
    }

    public void SetResult(int score, int correctCount, int rank, bool isWinner)
    {
        if (score < 0 || correctCount < 0 || rank < 1)
        {
            throw new DomainException(
                "quiz_battle.invalid_result",
                DomainMessages.QuizBattleInvalidResult
            );
        }

        Score = score;
        CorrectCount = correctCount;
        Rank = rank;
        IsWinner = isWinner;
    }
}
