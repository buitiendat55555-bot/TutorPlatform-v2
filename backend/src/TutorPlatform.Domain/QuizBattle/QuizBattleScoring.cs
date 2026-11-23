namespace TutorPlatform.Domain.QuizBattle;

/// <summary>Luật chơi cố định của Quiz Battle: điểm mỗi câu, thưởng tốc độ, người thắng.</summary>
public static class QuizBattleScoring
{
    public const int OptionCount = 4;
    public const int DefaultQuestionCount = 5;
    public const int CorrectPoints = 100;
    public const int MaxSpeedBonus = 50;

    /// <summary>
    /// Điểm một câu: đúng thì 100 cộng thưởng tốc độ (tuyến tính theo thời gian còn lại, tối đa 50, làm tròn xuống);
    /// sai, bỏ trống hoặc hết giờ thì 0. <paramref name="remaining"/> được kẹp vào [0, <paramref name="total"/>].
    /// </summary>
    public static int Points(bool correct, TimeSpan remaining, TimeSpan total)
    {
        if (!correct)
        {
            return 0;
        }

        if (total <= TimeSpan.Zero)
        {
            return CorrectPoints;
        }

        var ms = Math.Clamp(remaining.TotalMilliseconds, 0, total.TotalMilliseconds);
        var bonus = (int)Math.Floor(MaxSpeedBonus * ms / total.TotalMilliseconds);
        return CorrectPoints + bonus;
    }

    /// <summary>0 nếu A thắng, 1 nếu B thắng, <c>null</c> nếu hoà (điểm bằng nhau).</summary>
    public static int? WinnerIndex(int scoreA, int scoreB) =>
        scoreA == scoreB ? null
        : scoreA > scoreB ? 0
        : 1;

    /// <summary>Hạng 1-based theo điểm giảm dần; điểm bằng nhau cùng hạng.</summary>
    public static int Rank(int score, IEnumerable<int> allScores)
    {
        ArgumentNullException.ThrowIfNull(allScores);
        return 1 + allScores.Count(s => s > score);
    }
}
