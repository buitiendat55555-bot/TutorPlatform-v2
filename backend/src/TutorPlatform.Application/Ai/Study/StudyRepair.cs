using System.Text.RegularExpressions;
using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.Application.Ai.Study;

/// <summary>
/// Sửa nhẹ đầu ra của model TRƯỚC khi kiểm (Đợt 8): model 3B (chế độ demo nhanh) hay lặp — thẻ trùng mặt trước, câu hỏi có
/// lựa chọn trùng — khiến cả bộ bị loại sau mọi lần thử. Bỏ phần lặp/hỏng; còn đủ số tối thiểu thì bộ được nhận, thiếu thì
/// validator vẫn báo lỗi và model được yêu cầu soạn lại như cũ. Không bịa thêm nội dung. Chịu được trường null (validator báo).
/// </summary>
public static partial class StudyRepair
{
    /// <summary>"{A} 0, {B} a, {C} -a, {D} không xác định" (cũng nhận A. / A) / (A) / [A]) — 3B hay gộp 4 lựa chọn vào một chuỗi.</summary>
    [GeneratedRegex(
        @"^\s*[{(\[]?A[})\].:]\s*(?<a>.+?)[\s,;]+[{(\[]?B[})\].:]\s*(?<b>.+?)[\s,;]+[{(\[]?C[})\].:]\s*(?<c>.+?)[\s,;]+[{(\[]?D[})\].:]\s*(?<d>.+?)\s*$",
        RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 200
    )]
    private static partial Regex PackedOptions();

    /// <summary>Mọi lựa chọn là cùng một chuỗi gộp 4 đáp án ⇒ tách ra; không khớp mẫu thì giữ nguyên.</summary>
    private static QuizQuestionDto Unpack(QuizQuestionDto q)
    {
        if (
            q?.Options is not { Count: > 0 } options
            || options.Any(o => o is null)
            || options.Distinct().Count() != 1
        )
        {
            return q!;
        }

        var m = PackedOptions().Match(options[0]);
        return m.Success
            ? q with
            {
                Options =
                [
                    m.Groups["a"].Value,
                    m.Groups["b"].Value,
                    m.Groups["c"].Value,
                    m.Groups["d"].Value,
                ],
            }
            : q;
    }

    /// <summary>"{A} Một nghiệm", "B. Hai nghiệm"… (Đợt 20, 3B): bỏ nhãn khi CẢ 4 lựa chọn có nhãn A, B, C, D đúng thứ tự.</summary>
    private static readonly string[] LabelSequences = ["ABCD", "0123", "1234"];

    /// <summary>Bỏ nhãn thừa "{A} …", "B. …", "{0} …", "(1) …" khi CẢ 4 lựa chọn có nhãn đúng thứ tự (A–D, 0–3 hoặc 1–4).</summary>
    public static QuizQuestionDto StripLabels(QuizQuestionDto q) =>
        LabelLengths(q) is { } lengths
            ? q with
            {
                Options = [.. q.Options.Select((o, i) => o[lengths[i]..].Trim())],
            }
            : q;

    /// <summary>Cả 4 lựa chọn mở đầu bằng nhãn đúng thứ tự (ứng dụng đã tự đánh nhãn nên nhãn này là thừa).</summary>
    public static bool HasOptionLabels(QuizQuestionDto q) => LabelLengths(q) is not null;

    private static int[]? LabelLengths(QuizQuestionDto q)
    {
        if (q?.Options is not { Count: 4 } options || options.Any(o => o is null))
        {
            return null;
        }

        var matches = options.Select(o => OptionLabel().Match(o)).ToList();
        if (matches.Any(m => !m.Success))
        {
            return null;
        }

        var labels = matches.Select(m => char.ToUpperInvariant(m.Groups["l"].Value[0])).ToArray();
        var ordered = LabelSequences.Any(seq => seq.SequenceEqual(labels));
        return ordered ? [.. matches.Select(m => m.Length)] : null;
    }

    /// <summary>Chữ cái: "{A}", "(A)", "A.", "A)", "A:"; chữ số chỉ khi có ngoặc ("{0}", "(1)", "2)") để không cắt nhầm số "1.5".</summary>
    [GeneratedRegex(
        @"^\s*(?:[{(\[]?(?<l>[A-Da-d])[})\].:]|\{(?<l>[0-4])\}|\((?<l>[0-4])\)|(?<l>[0-4])\))\s*(?=\S)",
        RegexOptions.CultureInvariant,
        200
    )]
    private static partial Regex OptionLabel();

    private static string Key(string? text) => (text ?? string.Empty).Trim().ToLowerInvariant();

    /// <summary>Bỏ thẻ trùng mặt trước (giữ thẻ đầu).</summary>
    public static FlashcardDeckDto Flashcards(FlashcardDeckDto deck)
    {
        if (deck.Cards is null)
        {
            return deck;
        }

        var seen = new HashSet<string>();
        return deck with
        {
            Cards = [.. deck.Cards.Where(c => c?.Front is null || seen.Add(Key(c.Front)))],
        };
    }

    /// <summary>Tách lựa chọn bị gộp; bỏ câu hỏi trùng nội dung và câu có lựa chọn trùng nhau (không đoán được lựa chọn nào đúng ý model).</summary>
    public static QuizDto Quiz(QuizDto quiz)
    {
        if (quiz.Questions is null)
        {
            return quiz;
        }

        var seen = new HashSet<string>();
        return quiz with
        {
            Questions =
            [
                .. quiz
                    .Questions.Select(Unpack)
                    .Select(StripLabels)
                    .Select(QuizQuality.FixDanglingComparison)
                    .Select(QuizQuality.FixAnswer)
                    .Where(q =>
                        q?.Question is null
                        || q.Options is null
                        || (
                            q.Options.Select(Key).Distinct().Count() == q.Options.Count
                            && seen.Add(Key(q.Question))
                        )
                    ),
            ],
        };
    }
}
