using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Ai.Chat;

/// <summary>Một tin trong lịch sử gửi model.</summary>
public sealed record HistoryItem(bool FromUser, string Content);

/// <summary>Đầu vào dựng prompt.</summary>
/// <param name="Mode">Chế độ trả lời của tin hiện tại.</param>
/// <param name="UserContent">Câu hỏi hiện tại (đã chuẩn hoá và che thông tin cá nhân).</param>
/// <param name="History">Các tin trước đó, cũ trước (đã cắt theo ngân sách).</param>
/// <param name="SubjectName">Tên môn của hội thoại (tuỳ chọn).</param>
public sealed record PromptContext(
    AiMode Mode,
    string UserContent,
    IReadOnlyList<HistoryItem> History,
    string? SubjectName = null
);

/// <summary>Kết quả dựng prompt: danh sách tin và nhãn phiên bản (<c>system-tutor@1+mode-hint@1</c>).</summary>
public sealed record BuiltPrompt(IReadOnlyList<ChatMessage> Messages, string Version);

/// <summary>
/// Dựng danh sách tin gửi model từ prompt hệ thống (<c>ai/prompts</c>) theo chế độ. Không chèn tên/email/số điện thoại
/// người dùng; môn học (nếu có) là tên danh mục, không phải dữ liệu cá nhân.
/// </summary>
public sealed class PromptBuilder(IPromptLibrary prompts)
{
    public BuiltPrompt Build(PromptContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var system = prompts.Get(PromptIds.SystemTutor);
        var mode = prompts.Get(ModePromptId(context.Mode));
        var systemText = system.Content + "\n\n" + mode.Content;
        if (!string.IsNullOrWhiteSpace(context.SubjectName))
        {
            systemText += $"\n\nMôn học của cuộc trò chuyện này: {context.SubjectName.Trim()}.";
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

        messages.Add(new ChatMessage(ChatRole.User, context.UserContent));
        return new BuiltPrompt(messages, $"{system.Label}+{mode.Label}");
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
