using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Chat;

/// <summary>Một tin trong lịch sử gửi model.</summary>
public sealed record HistoryItem(bool FromUser, string Content);

/// <summary>Đầu vào dựng prompt.</summary>
/// <param name="Mode">Chế độ trả lời của tin hiện tại.</param>
/// <param name="UserContent">Câu hỏi hiện tại (đã chuẩn hoá và che thông tin cá nhân).</param>
/// <param name="History">Các tin trước đó, cũ trước (đã cắt theo ngân sách).</param>
/// <param name="SubjectName">Tên môn của hội thoại (tuỳ chọn).</param>
/// <param name="Rag">Ngữ cảnh tài liệu; <c>null</c> khi người hỏi không có tài liệu trong phạm vi.</param>
/// <param name="Lecture">Lời giảng gần nhất (nút "Em chưa hiểu" trong phòng học); <c>null</c> = hội thoại thường.</param>
public sealed record PromptContext(
    AiMode Mode,
    string UserContent,
    IReadOnlyList<HistoryItem> History,
    string? SubjectName = null,
    RagPromptInput? Rag = null,
    LecturePromptInput? Lecture = null
);

/// <summary>Lời giảng đã chép (cũ trước), rỗng = chưa ghi được gì gần đây.</summary>
public sealed record LecturePromptInput(string Transcript);

/// <summary>Các đoạn tài liệu đã truy xuất; rỗng = có tài liệu nhưng không đoạn nào liên quan.</summary>
public sealed record RagPromptInput(IReadOnlyList<RetrievedChunk> Chunks);

/// <summary>Kết quả dựng prompt: danh sách tin và nhãn phiên bản (<c>system-tutor@1+mode-hint@1</c>).</summary>
public sealed record BuiltPrompt(IReadOnlyList<ChatMessage> Messages, string Version);

/// <summary>
/// Dựng danh sách tin gửi model từ prompt hệ thống (<c>ai/prompts</c>) theo chế độ. Không chèn tên/email/số điện thoại
/// người dùng; môn học (nếu có) là tên danh mục, không phải dữ liệu cá nhân. Với RAG, tài liệu nằm trong thẻ ở tin NGƯỜI DÙNG
/// (dữ liệu, không phải chỉ thị); phần luật ở system.
/// </summary>
public sealed class PromptBuilder(IPromptLibrary prompts)
{
    /// <summary>Dòng ngăn giữa phần luật (vào system) và phần nhắc lại ngắn (gắn cuối tin người dùng) trong tệp prompt.</summary>
    public const string ReminderMarker = "<!-- nhac-lai -->";

    /// <summary>Thẻ bọc lời giảng trong tin người dùng.</summary>
    public const string LectureTag = "loi_giang";

    public BuiltPrompt Build(PromptContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var system = prompts.Get(PromptIds.SystemTutor);
        var mode = prompts.Get(ModePromptId(context.Mode));
        var (modeRules, modeReminder) = Split(mode.Content);
        var systemText = system.Content + "\n\n" + modeRules;
        if (!string.IsNullOrWhiteSpace(context.SubjectName))
        {
            systemText += $"\n\nMôn học của cuộc trò chuyện này: {context.SubjectName.Trim()}.";
        }

        var version = $"{system.Label}+{mode.Label}";
        var userText = context.UserContent;
        var reminders = new List<string>();
        if (modeReminder is not null)
        {
            reminders.Add(modeReminder);
        }

        if (context.Rag is { } rag)
        {
            var ragPrompt = prompts.Get(
                rag.Chunks.Count > 0 ? PromptIds.RagContext : PromptIds.RagEmpty
            );
            var (ragRules, ragReminder) = Split(ragPrompt.Content);
            systemText += "\n\n" + ragRules;
            version += "+" + ragPrompt.Label;
            if (rag.Chunks.Count > 0)
            {
                userText =
                    RagContextBuilder.Build(rag.Chunks)
                    + "\nCâu hỏi của người học: "
                    + context.UserContent;
                if (ragReminder is not null)
                {
                    reminders.Add(ragReminder);
                }
            }
        }

        if (context.Lecture is { } lecture)
        {
            var lecturePrompt = prompts.Get(PromptIds.LectureExplain);
            var (lectureRules, lectureReminder) = Split(lecturePrompt.Content);
            systemText += "\n\n" + lectureRules;
            version += "+" + lecturePrompt.Label;
            // Lời giảng là DỮ LIỆU (chép máy từ giọng nói): escape để không "đóng thẻ" giả rồi chèn chỉ dẫn.
            var transcript = RagContextBuilder.EscapeContent(lecture.Transcript.Trim());
            userText = $"<{LectureTag}>\n{transcript}\n</{LectureTag}>\n" + userText;
            if (lectureReminder is not null)
            {
                reminders.Add(lectureReminder);
            }
        }

        // Model nhỏ hay quên luật nằm xa ở system: nhắc lại ngắn ngay sau câu hỏi (không lưu vào lịch sử hội thoại).
        if (reminders.Count > 0)
        {
            userText += "\n\n" + string.Join("\n", reminders);
        }

        var messages = new List<ChatMessage>(context.History.Count + 2)
        {
            new(ChatRole.System, systemText),
        };
        foreach (var item in context.History)
        {
            messages.Add(
                new ChatMessage(item.FromUser ? ChatRole.User : ChatRole.Assistant, item.Content)
            );
        }

        messages.Add(new ChatMessage(ChatRole.User, userText));
        return new BuiltPrompt(messages, version);
    }

    private static (string Rules, string? Reminder) Split(string content)
    {
        var index = content.IndexOf(ReminderMarker, StringComparison.Ordinal);
        if (index < 0)
        {
            return (content, null);
        }

        var reminder = content[(index + ReminderMarker.Length)..].Trim();
        return (content[..index].TrimEnd(), reminder.Length == 0 ? null : reminder);
    }

    public static string ModePromptId(AiMode mode) =>
        mode switch
        {
            AiMode.Hint => PromptIds.ModeHint,
            AiMode.Explain => PromptIds.ModeExplain,
            AiMode.Answer => PromptIds.ModeAnswer,
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
}
