using System.Text;

namespace TutorPlatform.Application.Ai.Speech;

/// <summary>
/// Câu mồi (<c>initial_prompt</c>) cho Whisper (Đợt 15): Whisper đoán từ tiếp theo dựa trên văn bản đứng trước, nên đưa trước
/// một câu có đúng chính tả các thuật ngữ của môn giúp nó viết "phương trình bậc hai", "nghiệm kép", "đạo hàm" thay vì chuỗi
/// đồng âm sai dấu. Câu mồi chỉ là ngữ cảnh chính tả cho mô hình nhận dạng (không phải chỉ dẫn cho LLM) và được cắt ngắn:
/// whisper.cpp chỉ giữ khoảng 224 token mồi, phần thừa bị bỏ từ đầu.
/// </summary>
public static class WhisperPrompts
{
    /// <summary>Độ dài tối đa của câu mồi (ký tự). Tiếng Việt ~3–4 ký tự/token ⇒ ~150 token, dưới trần 224 của Whisper.</summary>
    public const int MaxChars = 480;

    /// <summary>Độ dài tối đa phần chủ đề (tên lớp nhóm) đưa vào câu mồi.</summary>
    public const int MaxTopicChars = 80;

    // Thuật ngữ theo môn, viết đúng chính tả như khi nói (Whisper chép lời nói, ký hiệu do MathTerms đổi sau).
    private static readonly (string[] Keys, string Terms)[] SubjectTerms =
    [
        (
            ["toan", "dai so", "hinh hoc", "giai tich", "math"],
            "phương trình bậc hai, hệ số a, b, c, delta, đen ta, nghiệm kép, hai nghiệm phân biệt, vô nghiệm, "
                + "hệ thức Vi-ét, bình phương, căn bậc hai, phân số, đạo hàm, nguyên hàm, tích phân, hàm số, "
                + "đồng biến, nghịch biến, đồ thị, bất phương trình, hệ phương trình, tam giác, Py-ta-go"
        ),
        (
            ["vat ly", "vat li", "ly", "li", "physics"],
            "vận tốc, gia tốc, quãng đường, lực, khối lượng, trọng lực, định luật Niu-tơn, động năng, thế năng, "
                + "công suất, điện trở, hiệu điện thế, cường độ dòng điện, định luật Ôm, dao động, bước sóng, tần số"
        ),
        (
            ["hoa", "hoa hoc", "chemistry"],
            "nguyên tử, phân tử, mol, khối lượng mol, nồng độ, dung dịch, phản ứng, oxi hoá, khử, axit, bazơ, "
                + "muối, cân bằng phương trình hoá học, hoá trị, chất xúc tác"
        ),
        (
            ["sinh", "sinh hoc", "biology"],
            "tế bào, nhiễm sắc thể, gen, ADN, quang hợp, hô hấp, di truyền, đột biến, sinh vật, hệ sinh thái"
        ),
        (
            ["van", "ngu van", "tieng viet"],
            "tác phẩm, tác giả, nhân vật, chủ đề, nghệ thuật, biện pháp tu từ, so sánh, ẩn dụ, hoán dụ, đoạn văn, nghị luận"
        ),
        (
            ["anh", "tieng anh", "english"],
            "thì hiện tại đơn, quá khứ đơn, động từ, danh từ, tính từ, câu bị động, câu điều kiện, từ vựng, phát âm"
        ),
    ];

    private const string GeneralTerms =
        "bài học, ví dụ, bài tập, công thức, định nghĩa, tính chất, ghi nhớ, các em chú ý";

    /// <summary>
    /// Câu mồi cho lời giảng của một buổi học: môn (tên môn của booking/lớp nhóm) và chủ đề (tên lớp nhóm, nếu có).
    /// Môn không nhận ra thì dùng từ chung của lớp học.
    /// </summary>
    public static string ForLecture(string? subjectName, string? topic = null)
    {
        var subject = Clean(subjectName, 60);
        var terms = TermsFor(subjectName);
        var builder = new StringBuilder("Bài giảng");
        if (subject.Length > 0)
        {
            builder.Append(" môn ").Append(subject);
        }

        var cleanTopic = Clean(topic, MaxTopicChars);
        if (cleanTopic.Length > 0)
        {
            builder.Append(": ").Append(cleanTopic);
        }

        builder.Append(". Thuật ngữ: ").Append(terms).Append('.');
        return Cap(builder.ToString());
    }

    /// <summary>Câu mồi cho câu hỏi bằng giọng nói của học viên (không biết môn): ưu tiên thuật ngữ Toán, môn hỏi nhiều nhất.</summary>
    public static string ForQuestion() =>
        Cap("Câu hỏi của học sinh về bài học. Thuật ngữ: " + SubjectTerms[0].Terms + ".");

    /// <summary>Thuật ngữ của môn (so khớp tên môn đã bỏ dấu, chữ thường, theo từng từ).</summary>
    public static string TermsFor(string? subjectName)
    {
        if (string.IsNullOrWhiteSpace(subjectName))
        {
            return GeneralTerms;
        }

        var folded = " " + SpeechGuards.Fold(subjectName) + " ";
        foreach (var (keys, terms) in SubjectTerms)
        {
            foreach (var key in keys)
            {
                if (folded.Contains(" " + key + " ", StringComparison.Ordinal))
                {
                    return terms;
                }
            }
        }

        return GeneralTerms;
    }

    /// <summary>Bỏ ký tự điều khiển, gộp khoảng trắng, cắt tới <paramref name="max"/> ký tự.</summary>
    private static string Clean(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);
        var space = false;
        foreach (var c in text.Trim())
        {
            if (char.IsControl(c) || char.IsWhiteSpace(c))
            {
                if (!space)
                {
                    builder.Append(' ');
                }

                space = true;
                continue;
            }

            space = false;
            builder.Append(c);
        }

        var result = builder.ToString().Trim();
        return result.Length > max ? result[..max].TrimEnd() : result;
    }

    private static string Cap(string prompt) =>
        prompt.Length > MaxChars ? prompt[..MaxChars].TrimEnd(' ', ',') + "." : prompt;
}
