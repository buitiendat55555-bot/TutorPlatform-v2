#pragma warning disable CA1861 // Bản giả lập cho test/CI: mảng hằng nhỏ, không cần tối ưu.
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.AI;

namespace TutorPlatform.Infrastructure.Ai.Fake;

/// <summary>
/// JSON mẫu hợp lệ cho provider <c>Fake</c> khi yêu cầu có <c>ResponseFormat</c> theo schema (quiz, flashcard, tóm tắt, kế hoạch).
/// Số câu/thẻ/tuần lấy từ chính tin nhắn người dùng ("đúng N câu hỏi/thẻ/tuần") nên luôn qua được validator.
/// </summary>
internal static partial class FakeStructuredReplies
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static string? For(ChatOptions? options, IReadOnlyList<ChatMessage> messages)
    {
        if (options?.ResponseFormat is not ChatResponseFormatJson { SchemaName: { } name })
        {
            return null;
        }

        var user = string.Join(
            '\n',
            messages.Where(m => m.Role == ChatRole.User).Select(m => m.Text)
        );
        return name switch
        {
            "quiz" => Serialize(
                new
                {
                    questions = Enumerable
                        .Range(1, Count(QuestionCount(), user, 5))
                        .Select(i => new
                        {
                            question = $"Câu hỏi mẫu số {i}?",
                            options = new[]
                            {
                                "Lựa chọn A",
                                "Lựa chọn B",
                                "Lựa chọn C",
                                "Lựa chọn D",
                            },
                            correctIndex = i % 4,
                            explanation = $"Giải thích mẫu cho câu {i}.",
                        }),
                }
            ),
            "flashcards" => Serialize(
                new
                {
                    cards = Enumerable
                        .Range(1, Count(CardCount(), user, 8))
                        .Select(i => new
                        {
                            front = $"Khái niệm mẫu {i}",
                            back = $"Định nghĩa mẫu {i}.",
                        }),
                }
            ),
            "summary" => Serialize(
                new
                {
                    keyPoints = new[]
                    {
                        "Ý chính thứ nhất.",
                        "Ý chính thứ hai.",
                        "Ý chính thứ ba.",
                    },
                    terms = new[] { new { term = "Thuật ngữ", meaning = "Giải nghĩa ngắn." } },
                    homework = new[] { "Làm lại các ví dụ trong buổi học." },
                    citations = Array.Empty<int>(),
                }
            ),
            // Lượt lập mô hình (Đợt 6): khớp đề mẫu $2x^2 - 7x + 3 = 0$ của "homework_hints" (nghiệm 3 và 1/2) để máy giải được.
            "homework_plan" => Serialize(
                new
                {
                    kind = "equations",
                    unknowns = new[]
                    {
                        new
                        {
                            name = "x",
                            meaning = "nghiệm của phương trình",
                            condition = "any",
                        },
                    },
                    equations = new[] { "2*x^2 - 7*x + 3 = 0" },
                    results = new[]
                    {
                        new
                        {
                            label = "Nghiệm của phương trình",
                            expression = "x",
                            unit = "",
                        },
                    },
                }
            ),
            // Lượt đối chiếu đề (Đợt 7): thế hai nghiệm của đề mẫu vào phương trình (máy chấm đúng).
            "homework_verify" => Serialize(
                new
                {
                    checks = new[]
                    {
                        new { fact = "2x^2 - 7x + 3 = 0 với x = 3", check = "2*3^2 - 7*3 + 3 = 0" },
                        new
                        {
                            fact = "2x^2 - 7x + 3 = 0 với x = 1/2",
                            check = "2*(1/2)^2 - 7*(1/2) + 3 = 0",
                        },
                    },
                    asked_matches = true,
                }
            ),
            "homework_hints" => Serialize(
                new
                {
                    requirements = new[] { "Giải phương trình", "Tính tổng hai nghiệm" },
                    steps = new[]
                    {
                        new
                        {
                            title = "Xác định hệ số",
                            hint = @"Phương trình có dạng $ax^2 + bx + c = 0$. Bạn thử chỉ ra $a$, $b$, $c$ nhé?",
                        },
                        new
                        {
                            title = "Tính biệt thức",
                            hint = @"Dùng $\Delta = b^2 - 4ac$. Bạn được $\Delta$ bằng bao nhiêu?",
                        },
                        new
                        {
                            title = "Tìm nghiệm",
                            hint = @"Áp dụng $x = \frac{-b \pm \sqrt{\Delta}}{2a}$ cho từng dấu.",
                        },
                    },
                    answer = @"$x_1 = 3$, $x_2 = \frac{1}{2}$. Thay lại: $2 \cdot 9 - 21 + 3 = 0$.",
                }
            ),
            "study_plan" => Serialize(
                new
                {
                    weeks = Enumerable
                        .Range(1, Count(WeekCount(), user, 4))
                        .Select(w => new
                        {
                            week = w,
                            focus = $"Trọng tâm tuần {w}",
                            tasks = new[]
                            {
                                new
                                {
                                    title = "Học lý thuyết",
                                    minutes = 60,
                                    kind = "study",
                                },
                                new
                                {
                                    title = "Làm bài tập",
                                    minutes = 90,
                                    kind = "practice",
                                },
                            },
                        }),
                    tips = new[] { "Học đều mỗi ngày, nghỉ ngắn giữa các buổi." },
                }
            ),
            "assignment_grade" => Serialize(
                new
                {
                    score = 7.5,
                    feedback = "Bài làm đúng hướng, trình bày rõ ràng; cần bổ sung thêm bước kiểm tra kết quả.",
                }
            ),
            "tutor_need" => "{}",
            _ => null,
        };
    }

    private static int Count(Regex pattern, string text, int fallback) =>
        pattern.Match(text) is { Success: true } m
        && int.TryParse(m.Groups[1].Value, CultureInfo.InvariantCulture, out var n)
            ? Math.Clamp(n, 1, 30)
            : fallback;

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Json);

    [GeneratedRegex(@"đúng (\d+) câu hỏi")]
    private static partial Regex QuestionCount();

    [GeneratedRegex(@"đúng (\d+) thẻ")]
    private static partial Regex CardCount();

    [GeneratedRegex(@"đúng (\d+) tuần")]
    private static partial Regex WeekCount();
}
