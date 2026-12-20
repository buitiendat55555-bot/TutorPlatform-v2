using System.Text.RegularExpressions;
using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.Application.Ai.Text;

/// <summary>
/// Chuẩn hoá thuật ngữ toán mà Whisper chép theo âm đọc (Đợt 8): "đen ta" → Δ, "x bình phương" → x², "căn đen ta" → √Δ,
/// "lớn hơn hoặc bằng" → ≥, "vi ét" → Vi-ét... Dùng chung cho lời giảng (lúc lưu và lúc đọc đoạn cũ), tóm tắt và bài ôn.
/// <para>
/// Bảng <see cref="Rules"/> là "từ điển": mỗi dòng một mẫu (không phân biệt hoa thường, có cả dạng mất dấu vì Whisper đôi khi
/// bỏ dấu) và chuỗi thay. Quy tắc chỉ đổi khi CHẮC là ngữ cảnh toán (ví dụ "căn" chỉ đổi khi theo sau là biến/số/Δ — "căn nhà"
/// giữ nguyên; "bình phương" chỉ đổi khi đứng sau một biến, số hoặc dấu đóng ngoặc). Chạy lại trên kết quả không đổi gì
/// (idempotent), nên áp nhiều lớp không sao.
/// </para>
/// </summary>
public static class MathTerms
{
    /// <summary>Biến một chữ cái, số, Δ hoặc dấu đóng ngoặc đứng ngay trước "bình phương"/"lập phương"/"mũ".</summary>
    private const string Base = @"(?<b>(?<![\p{L}\d])[a-zA-Z](?![\p{L}\d])|\d+|Δ|\))";

    /// <summary>Thứ tự có nghĩa: cụm dài trước cụm ngắn ("đen ta phẩy" trước "đen ta", "căn bậc hai của" trước "căn").</summary>
    public static readonly IReadOnlyList<(string Pattern, string Replacement)> Rules =
    [
        // Biệt thức: Whisper chép "delta" theo âm Việt.
        (@"(?<![\p{L}])(?:đen|den)[\s-]?ta\s+(?:phẩy|phay)(?![\p{L}])", "Δ'"),
        (@"(?<![\p{L}])(?:đen|den)[\s-]?ta(?![\p{L}])", "Δ"),
        (
            @"(?<![\p{L}])delta(?=\s*(?:=|>|<|≥|≤|bằng|bang|lớn|lon|nhỏ|nho|bé|âm|am|dương|duong|phẩy|phay)(?![\p{L}]))",
            "Δ"
        ),
        // Luỹ thừa.
        (Base + @"\s+(?:bình|binh)\s+(?:phương|phuong)(?![\p{L}])", "${b}²"),
        (Base + @"\s+(?:lập|lap)\s+(?:phương|phuong)(?![\p{L}])", "${b}³"),
        (Base + @"\s+(?:mũ|mu)\s+hai(?![\p{L}])", "${b}²"),
        (Base + @"\s+(?:mũ|mu)\s+ba(?![\p{L}])", "${b}³"),
        (Base + @"\s+(?:mũ|mu)\s+(?<n>\d+|n)(?![\p{L}\d])", "${b}^${n}"),
        // Căn.
        (
            @"(?<![\p{L}])căn\s+(?:bậc|bac)\s+(?:hai|2)\s+(?:của|cua)\s+(?=Δ|[a-zA-Z](?![\p{L}])|\d|\()",
            "√"
        ),
        (@"(?<![\p{L}])căn\s+(?:bậc|bac)\s+(?:hai|2)\s+(?=Δ|[a-zA-Z](?![\p{L}])|\d)", "√"),
        (@"(?<![\p{L}])căn\s+(?:của|cua)\s+(?=Δ|[a-zA-Z](?![\p{L}])|\d)", "√"),
        (@"(?<![\p{L}])căn\s+(?=Δ|[a-zA-Z](?![\p{L}\d])|\d)", "√"),
        // So sánh.
        (@"(?<![\p{L}])(?:lớn|lon)\s+(?:hơn|hon)\s+(?:hoặc|hoac)\s+(?:bằng|bang)(?![\p{L}])", "≥"),
        (
            @"(?<![\p{L}])(?:nhỏ|nho|bé|be)\s+(?:hơn|hon)\s+(?:hoặc|hoac)\s+(?:bằng|bang)(?![\p{L}])",
            "≤"
        ),
        // Đợt 21: "không" đọc thay số 0 ngay sau dấu so sánh ("đen ta lớn hơn hoặc bằng không" → "Δ ≥ không" → "Δ ≥ 0").
        // Không đổi thì câu hỏi quiz sinh từ lời giảng thành "…có nghiệm khi Δ ≥ không?" (lỗi thật khi quay video).
        (@"(?<op>[≥≤<>=])\s*(?:không|khong)(?![\p{L}])", "${op} 0"),
        // Tên riêng hay bị chép rời.
        (@"(?<![\p{L}])vi[\s-]?(?:ét|et|ếch)(?![\p{L}])", "Vi-ét"),
        (@"(?<![\p{L}])(?:py|pi)[\s-]?ta[\s-]?(?:go|gô)(?![\p{L}])", "Py-ta-go"),
        (@"(?<![\p{L}])niu[\s-]?(?:tơn|ton)(?![\p{L}])", "Niu-tơn"),
        // Đạo hàm: "y phẩy" → y' (chỉ sau một chữ cái đơn lẻ, tránh "ba phẩy năm" = 3,5).
        (@"(?<![\p{L}\d])(?<v>[a-zA-Z])\s+(?:phẩy|phay)(?![\p{L}])", "${v}'"),
    ];

    private static readonly IReadOnlyList<(Regex Regex, string Replacement)> Compiled =
    [
        .. Rules.Select(r =>
            (
                new Regex(
                    r.Pattern,
                    RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
                    TimeSpan.FromMilliseconds(200)
                ),
                r.Replacement
            )
        ),
    ];

    /// <summary>Chuẩn hoá một đoạn chữ; <c>null</c>/rỗng trả nguyên.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text ?? string.Empty;
        }

        var result = text;
        foreach (var (regex, replacement) in Compiled)
        {
            result = regex.Replace(result, replacement);
        }

        return result;
    }

    /// <summary>Chuẩn hoá mọi chữ của bộ câu hỏi (câu, lựa chọn, giải thích).</summary>
    public static QuizDto Normalize(QuizDto quiz) =>
        new([
            .. quiz.Questions.Select(q =>
                q with
                {
                    Question = Normalize(q.Question),
                    Options = [.. q.Options.Select(Normalize)],
                    Explanation = Normalize(q.Explanation),
                }
            ),
        ]);

    public static FlashcardDeckDto Normalize(FlashcardDeckDto deck) =>
        new([
            .. deck.Cards.Select(c =>
                c with
                {
                    Front = Normalize(c.Front),
                    Back = Normalize(c.Back),
                }
            ),
        ]);

    public static SummaryDto Normalize(SummaryDto summary) =>
        summary with
        {
            KeyPoints = [.. summary.KeyPoints.Select(Normalize)],
            Terms =
            [
                .. summary.Terms.Select(t =>
                    t with
                    {
                        Term = Normalize(t.Term),
                        Meaning = Normalize(t.Meaning),
                    }
                ),
            ],
            Homework = [.. summary.Homework.Select(Normalize)],
        };
}
