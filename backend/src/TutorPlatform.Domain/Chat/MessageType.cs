namespace TutorPlatform.Domain.Chat;

/// <summary>Loại tin nhắn chat: văn bản thuần, ảnh hoặc tệp đính kèm (tham chiếu <see cref="ChatAttachment"/>).</summary>
public enum MessageType
{
    Text = 0,
    Image = 1,
    File = 2,
}
