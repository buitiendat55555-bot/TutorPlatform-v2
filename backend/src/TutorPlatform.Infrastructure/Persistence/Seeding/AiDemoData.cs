using TutorPlatform.Application.Ai.Study.Schemas;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

public sealed record AiDemoNote(string Title, string Text);

public sealed record AiDemoStudent(
    string StudentEmail,
    IReadOnlyList<AiDemoNote> Notes,
    string QuizTitle,
    QuizDto Quiz,
    string FlashcardsTitle,
    FlashcardDeckDto Flashcards
);

/// <summary>Nội dung trợ giảng mẫu (tiếng Việt) cho học viên demo: ghi chú, quiz, flashcard.</summary>
public static class AiDemoData
{
    private static string Demo(string localPart) => $"{localPart}@{SeedData.DemoEmailDomain}";

    public static IReadOnlyList<AiDemoStudent> PerStudent { get; } =
    [
        new(
            Demo("minhanh.nguyen"),
            [
                new(
                    "Dao động điều hoà - công thức cần nhớ",
                    "# Dao động điều hoà\n\nPhương trình li độ: x = A cos(ωt + φ). Trong đó A là biên độ, ω là tần số góc (rad/s), φ là pha ban đầu.\n\n- Chu kỳ T = 2π/ω, tần số f = 1/T.\n- Vận tốc cực đại v_max = ωA khi vật qua vị trí cân bằng.\n- Gia tốc a = -ω²x, luôn hướng về vị trí cân bằng; a_max = ω²A ở biên.\n- Con lắc lò xo: ω = √(k/m), T = 2π√(m/k).\n- Con lắc đơn (góc nhỏ): T = 2π√(l/g).\n- Cơ năng W = ½kA² = ½mω²A², không đổi theo thời gian khi bỏ qua ma sát."
                ),
                new(
                    "Khảo sát hàm số bậc ba",
                    "# Khảo sát hàm số y = ax³ + bx² + cx + d\n\n1. Tập xác định: R.\n2. Tính đạo hàm bậc nhất y' = 3ax² + 2bx + c và giải y' = 0 để tìm điểm cực trị.\n3. Nếu y' = 0 có hai nghiệm phân biệt thì hàm có hai cực trị; ngược lại hàm đơn điệu trên R.\n4. Lập bảng biến thiên, xét giới hạn tại ±∞ (phụ thuộc dấu của a).\n5. Điểm uốn là nghiệm của y'' = 0, đồ thị nhận điểm uốn làm tâm đối xứng.\n6. Vẽ đồ thị: giao với trục Oy tại (0; d), thêm vài điểm đặc biệt."
                ),
            ],
            "Quiz: Dao động điều hoà",
            new QuizDto([
                new(
                    "Một vật dao động điều hoà với biên độ 5 cm và tần số góc 4 rad/s. Vận tốc cực đại là bao nhiêu?",
                    ["10 cm/s", "20 cm/s", "40 cm/s", "80 cm/s"],
                    1,
                    "v_max = ωA = 4 × 5 = 20 cm/s."
                ),
                new(
                    "Độ lớn gia tốc của vật dao động điều hoà đạt cực đại khi vật ở đâu?",
                    ["Vị trí cân bằng", "Vị trí biên", "Vị trí li độ A/2", "Mọi vị trí như nhau"],
                    1,
                    "a = -ω²x nên |a| lớn nhất khi |x| = A, tức ở biên."
                ),
                new(
                    "Chu kỳ con lắc lò xo có khối lượng m và độ cứng k được tính bằng công thức nào?",
                    ["T = 2π√(k/m)", "T = 2π√(m/k)", "T = 2π√(l/g)", "T = (1/2π)√(m/k)"],
                    1,
                    "Con lắc lò xo có ω = √(k/m) nên T = 2π/ω = 2π√(m/k)."
                ),
            ]),
            "Flashcard: Hàm số bậc ba",
            new FlashcardDeckDto([
                new("Tập xác định của hàm số bậc ba?", "R (mọi số thực)."),
                new(
                    "Khi nào hàm bậc ba có hai cực trị?",
                    "Khi phương trình đạo hàm bằng 0 có hai nghiệm phân biệt."
                ),
                new(
                    "Điểm uốn của đồ thị hàm bậc ba tìm bằng cách nào?",
                    "Giải y'' = 0; điểm uốn là tâm đối xứng của đồ thị."
                ),
                new("Đồ thị hàm bậc ba cắt trục Oy tại đâu?", "Tại điểm (0; d)."),
                new("Nếu a > 0 thì y tiến tới đâu khi x → +∞?", "y → +∞."),
            ])
        ),
        new(
            Demo("giabao.tran"),
            [
                new(
                    "IELTS Writing Task 2 - cấu trúc bài luận",
                    "# Cấu trúc bài Task 2 (khoảng 270 từ)\n\n- Mở bài (2 câu): diễn đạt lại đề bài và nêu quan điểm rõ ràng.\n- Thân bài 1: một ý chính, giải thích, ví dụ cụ thể.\n- Thân bài 2: ý chính thứ hai (hoặc ý phản biện nếu đề yêu cầu hai quan điểm), giải thích, ví dụ.\n- Kết bài (1-2 câu): tóm tắt lại quan điểm, không đưa ý mới.\n\nTiêu chí chấm: Task Response, Coherence and Cohesion, Lexical Resource, Grammatical Range and Accuracy. Tránh lặp từ nối máy móc; dùng câu chủ đề rõ ràng cho từng đoạn."
                ),
                new(
                    "Từ vựng chủ đề Environment",
                    "# Từ vựng chủ đề môi trường\n\n- Renewable energy: năng lượng tái tạo.\n- Carbon footprint: lượng khí thải carbon của một cá nhân hoặc tổ chức.\n- Deforestation: nạn phá rừng.\n- Biodiversity: đa dạng sinh học.\n- Sustainable development: phát triển bền vững.\n- Greenhouse gas emissions: lượng phát thải khí nhà kính.\n\nVí dụ: Governments should invest more in renewable energy to reduce greenhouse gas emissions."
                ),
            ],
            "Quiz: IELTS Writing Task 2",
            new QuizDto([
                new(
                    "Phần kết bài của Task 2 nên làm gì?",
                    [
                        "Đưa thêm ý mới",
                        "Tóm tắt lại quan điểm",
                        "Đặt câu hỏi cho người đọc",
                        "Lặp lại nguyên văn mở bài",
                    ],
                    1,
                    "Kết bài tóm tắt lại quan điểm, không đưa thêm ý mới."
                ),
                new(
                    "Tiêu chí nào KHÔNG nằm trong thang điểm Writing của IELTS?",
                    [
                        "Task Response",
                        "Lexical Resource",
                        "Handwriting Quality",
                        "Coherence and Cohesion",
                    ],
                    2,
                    "Bốn tiêu chí là Task Response, Coherence and Cohesion, Lexical Resource, Grammatical Range and Accuracy."
                ),
                new(
                    "Số từ tối thiểu của bài Task 2 là bao nhiêu?",
                    ["150", "200", "250", "300"],
                    2,
                    "Task 2 yêu cầu tối thiểu 250 từ."
                ),
            ]),
            "Flashcard: Từ vựng Environment",
            new FlashcardDeckDto([
                new("Renewable energy", "Năng lượng tái tạo (gió, mặt trời, thuỷ điện...)."),
                new(
                    "Carbon footprint",
                    "Lượng khí thải carbon do một cá nhân hoặc tổ chức tạo ra."
                ),
                new("Deforestation", "Nạn phá rừng."),
                new("Biodiversity", "Đa dạng sinh học."),
                new(
                    "Sustainable development",
                    "Phát triển bền vững: đáp ứng nhu cầu hiện tại mà không làm tổn hại thế hệ sau."
                ),
            ])
        ),
        new(
            Demo("khanhlinh.le"),
            [
                new(
                    "Nguyên hàm và tích phân - bảng công thức",
                    "# Nguyên hàm cơ bản\n\n- ∫ xⁿ dx = xⁿ⁺¹/(n+1) + C (n ≠ -1).\n- ∫ 1/x dx = ln|x| + C.\n- ∫ eˣ dx = eˣ + C.\n- ∫ sin x dx = -cos x + C; ∫ cos x dx = sin x + C.\n\nTích phân xác định: ∫ₐᵇ f(x) dx = F(b) - F(a) với F là một nguyên hàm của f (công thức Newton-Leibniz).\nĐổi biến: đặt u = g(x), đổi cận tương ứng. Từng phần: ∫ u dv = uv - ∫ v du."
                ),
                new(
                    "Kế hoạch ôn thi 8 tuần",
                    "# Kế hoạch ôn thi 8 tuần\n\n- Tuần 1-2: hệ thống lại kiến thức nền (hàm số, mũ - logarit), làm bài tập cơ bản.\n- Tuần 3-4: nguyên hàm - tích phân, số phức, mỗi ngày 10 câu trắc nghiệm.\n- Tuần 5-6: hình học không gian và toạ độ Oxyz.\n- Tuần 7: luyện đề tổng hợp, bấm giờ 90 phút.\n- Tuần 8: xem lại lỗi sai, ôn công thức, giữ ngủ đủ giấc.\n\nMỗi cuối tuần ghi lại 5 lỗi sai thường gặp để xem lại."
                ),
            ],
            "Quiz: Nguyên hàm và tích phân",
            new QuizDto([
                new(
                    "Nguyên hàm của f(x) = x² là hàm nào sau đây?",
                    ["x³ + C", "x³/3 + C", "2x + C", "x²/2 + C"],
                    1,
                    "∫ xⁿ dx = xⁿ⁺¹/(n+1) + C nên ∫ x² dx = x³/3 + C."
                ),
                new(
                    "Giá trị của ∫₀¹ 2x dx bằng bao nhiêu?",
                    ["0", "1", "2", "4"],
                    1,
                    "F(x) = x² nên F(1) - F(0) = 1."
                ),
                new(
                    "Nguyên hàm của f(x) = 1/x trên khoảng (0; +∞) là gì?",
                    ["1/x² + C", "ln x + C", "eˣ + C", "-ln x + C"],
                    1,
                    "(ln x)' = 1/x với x > 0."
                ),
            ]),
            "Flashcard: Công thức tích phân",
            new FlashcardDeckDto([
                new("Công thức Newton-Leibniz?", "∫ₐᵇ f(x) dx = F(b) - F(a), với F' = f."),
                new("∫ cos x dx = ?", "sin x + C."),
                new("∫ eˣ dx = ?", "eˣ + C."),
                new("Công thức tích phân từng phần?", "∫ u dv = uv - ∫ v du."),
                new("∫ 1/x dx = ?", "ln|x| + C."),
            ])
        ),
    ];
}
