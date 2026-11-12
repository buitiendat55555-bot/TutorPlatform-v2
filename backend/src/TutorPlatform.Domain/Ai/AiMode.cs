namespace TutorPlatform.Domain.Ai;

/// <summary>
/// Chế độ trả lời của trợ giảng, chọn theo từng tin nhắn: <see cref="Hint"/> gợi ý từng bước, không đưa đáp án cuối;
/// <see cref="Explain"/> giải thích từng bước có ví dụ và kết luận; <see cref="Answer"/> trả lời ngắn gọn, trực tiếp.
/// </summary>
public enum AiMode
{
    Hint = 0,
    Explain = 1,
    Answer = 2,
}
