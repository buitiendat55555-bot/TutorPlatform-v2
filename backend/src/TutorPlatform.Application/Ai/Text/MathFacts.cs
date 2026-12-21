using System.Text.RegularExpressions;
using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.Application.Ai.Text;

/// <summary>
/// Luật kiến thức toán CHẮC CHẮN dùng để chặn lỗi hay gặp của model cục bộ trong nội dung ôn tập (Đợt 8). Chạy trong hàm kiểm
/// của <c>StructuredSpec</c>: vi phạm ⇒ lỗi được gửi lại model để sửa (như mọi lỗi schema), sau số lần thử tối đa thì cả bài bị
/// loại thay vì lưu kiến thức sai.
/// <para>
/// Luật hiện có (phát hiện ở Đợt 7 trên máy ảo: model ghi "có nghiệm khi Δ &gt; 0"):
/// phương trình bậc hai <b>có nghiệm ⇔ Δ ≥ 0</b>; <b>có hai nghiệm phân biệt ⇔ Δ &gt; 0</b>. Một "đơn vị" là chữ đi cùng nhau
/// (câu hỏi + đáp án đúng, mặt trước + mặt sau thẻ, một ý tóm tắt), đã qua <see cref="MathTerms.Normalize"/>.
/// </para>
/// </summary>
public static class MathFacts
{
    private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(200);

    /// <summary>"có nghiệm" (không kèm "phân biệt"/"kép", không phải "không có nghiệm").</summary>
    private static readonly Regex HasRoots = new(
        @"(?<!không\s)có\s+nghiệm(?!\s+(?:phân\s+biệt|kép))",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        Timeout
    );

    /// <summary>"hai nghiệm phân biệt".</summary>
    private static readonly Regex TwoDistinct = new(
        @"hai\s+nghiệm\s+phân\s+biệt",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        Timeout
    );

    private static readonly Regex Positive = new(@"Δ\s*>\s*0", RegexOptions.None, Timeout);
    private static readonly Regex Zero = new(@"Δ\s*=\s*0", RegexOptions.None, Timeout);
    private static readonly Regex NonNegative = new(
        @"Δ\s*(?:≥|>=)\s*0",
        RegexOptions.None,
        Timeout
    );

    /// <summary>Thông điệp gửi lại model (nói rõ kiến thức đúng, không chỉ "sai").</summary>
    public const string RootsMessage =
        "sai kiến thức: phương trình bậc hai CÓ NGHIỆM khi Δ ≥ 0; Δ > 0 là có HAI NGHIỆM PHÂN BIỆT. "
        + "Sửa đáp án/mặt sau cho đúng, hoặc đổi câu hỏi thành \"có hai nghiệm phân biệt\".";

    /// <summary>Lỗi kiến thức của một đơn vị chữ (rỗng nếu không vi phạm luật nào).</summary>
    public static string? Check(string unit)
    {
        var text = MathTerms.Normalize(unit);
        var hasRoots = HasRoots.IsMatch(text);
        var twoDistinct = TwoDistinct.IsMatch(text);
        var positive = Positive.IsMatch(text);
        // "Δ > 0 hoặc Δ = 0" cũng là Δ ≥ 0.
        var nonNegative = NonNegative.IsMatch(text) || (positive && Zero.IsMatch(text));

        // "có nghiệm ... Δ > 0" mà không có "Δ ≥ 0" và không nói gì về hai nghiệm phân biệt.
        if (hasRoots && positive && !nonNegative && !twoDistinct)
        {
            return RootsMessage;
        }

        // "hai nghiệm phân biệt ... Δ ≥ 0" mà không có "Δ > 0".
        return twoDistinct && nonNegative && !positive && !hasRoots ? RootsMessage : null;
    }

    public static IReadOnlyList<string> Quiz(QuizDto quiz) =>
        [
            .. quiz
                .Questions.Select(
                    (q, i) =>
                        q.CorrectIndex is >= 0 and < 4 && q.CorrectIndex < q.Options.Count
                            ? Check($"{q.Question} {q.Options[q.CorrectIndex]}") is { } error
                                ? $"questions[{i}]: {error}"
                                : null
                            : null
                )
                .OfType<string>(),
        ];

    public static IReadOnlyList<string> Flashcards(FlashcardDeckDto deck) =>
        [
            .. deck
                .Cards.Select(
                    (c, i) =>
                        Check($"{c.Front} {c.Back}") is { } error ? $"cards[{i}]: {error}" : null
                )
                .OfType<string>(),
        ];

    public static IReadOnlyList<string> Summary(SummaryDto summary) =>
        [
            .. summary
                .KeyPoints.Select(
                    (p, i) => Check(p) is { } error ? $"keyPoints[{i}]: {error}" : null
                )
                .Concat(
                    summary.Terms.Select(
                        (t, i) =>
                            Check($"{t.Term} {t.Meaning}") is { } error
                                ? $"terms[{i}]: {error}"
                                : null
                    )
                )
                .OfType<string>(),
        ];

    /// <summary>Ghép hàm kiểm schema sẵn có với luật kiến thức (chỉ chạy luật khi schema đã hợp lệ).</summary>
    public static Func<T, IReadOnlyList<string>> With<T>(
        Func<T, IReadOnlyList<string>> schema,
        Func<T, IReadOnlyList<string>> facts
    ) =>
        value =>
        {
            var errors = schema(value);
            return errors.Count > 0 ? errors : facts(value);
        };
}
