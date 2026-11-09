using TutorPlatform.Application.Ai.Chat;

namespace TutorPlatform.Application.Ai.Safety;

/// <summary>Chọn phần lịch sử gửi model: tối đa N tin gần nhất và vừa ngân sách token ước lượng (khoảng 3 ký tự mỗi token).</summary>
public static class HistoryWindow
{
    public static IReadOnlyList<HistoryItem> Select(
        IReadOnlyList<HistoryItem> chronological,
        int maxMessages,
        int tokenBudget
    )
    {
        ArgumentNullException.ThrowIfNull(chronological);
        var picked = new List<HistoryItem>();
        var used = 0;
        for (var i = chronological.Count - 1; i >= 0 && picked.Count < maxMessages; i--)
        {
            var cost = AssistantGenerator.EstimateTokens(chronological[i].Content);
            if (used + cost > tokenBudget)
            {
                break;
            }

            used += cost;
            picked.Add(chronological[i]);
        }

        picked.Reverse();
        return picked;
    }
}
