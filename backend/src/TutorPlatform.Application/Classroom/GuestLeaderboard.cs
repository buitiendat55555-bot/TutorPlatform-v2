using System.Security.Cryptography;

namespace TutorPlatform.Application.Classroom;

/// <summary>
/// Đợt 18 (rà bảo mật): bảng xếp hạng gửi cho KHÁCH (người lạ quét mã QR, không tài khoản) không lộ danh tính học viên —
/// tên rút gọn kiểu "Minh Anh N." và id người dùng thay bằng bí danh theo từng lượt kiểm tra (ổn định trong lượt để
/// web làm khoá dòng). Dòng của khách (hậu tố <see cref="GuestRules.GuestSuffix"/>) giữ nguyên để khách thấy mình.
/// Học viên và gia sư trong phòng vẫn nhận bảng đầy đủ như trước.
/// </summary>
public static class GuestLeaderboard
{
    public static LiveQuizScoresDto ForGuests(LiveQuizScoresDto scores)
    {
        ArgumentNullException.ThrowIfNull(scores);
        return scores with { Leaderboard = Mask(scores.QuizId, scores.Leaderboard) };
    }

    public static LiveQuizDto ForGuests(LiveQuizDto quiz)
    {
        ArgumentNullException.ThrowIfNull(quiz);
        return quiz with { Leaderboard = Mask(quiz.QuizId, quiz.Leaderboard) };
    }

    /// <summary>"Nguyễn Minh Anh" → "Minh Anh N."; "Lê Linh" → "Linh L."; một chữ giữ nguyên.</summary>
    public static string ShortName(string fullName)
    {
        var words = (fullName ?? string.Empty).Split(
            ' ',
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
        if (words.Length < 2)
        {
            return words.Length == 1 ? words[0] : string.Empty;
        }

        var given = words.Length >= 3 ? $"{words[^2]} {words[^1]}" : words[^1];
        return $"{given} {char.ToUpperInvariant(words[0][0])}.";
    }

    private static IReadOnlyList<LiveQuizLeaderDto> Mask(
        Guid quizId,
        IReadOnlyList<LiveQuizLeaderDto> leaders
    ) =>
        [
            .. leaders.Select(l =>
                l.Name.EndsWith(GuestRules.GuestSuffix, StringComparison.Ordinal)
                    ? l
                    : l with
                    {
                        UserId = Pseudonym(quizId, l.UserId),
                        Name = ShortName(l.Name),
                    }
            ),
        ];

    private static Guid Pseudonym(Guid quizId, Guid userId)
    {
        Span<byte> input = stackalloc byte[32];
        quizId.TryWriteBytes(input[..16]);
        userId.TryWriteBytes(input[16..]);
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(input, hash);
        return new Guid(hash[..16]);
    }
}
