using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using TutorPlatform.Application.Chat;
using TutorPlatform.Application.Common.Realtime;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.Api.Hubs;

/// <summary>
/// Chat 1-1 (<c>/hubs/chat</c>, R3). Hub chỉ là cổng vào: gắn người gọi vào scope rồi gửi cùng Command với REST — mọi kiểm
/// quyền, giới hạn tần suất nằm ở handler. Lỗi nghiệp vụ ⇒ <see cref="HubException"/> chỉ mang mã lỗi (vd.
/// <c>chat.conversation_not_found</c> cho cả hội thoại không tồn tại lẫn không phải thành viên, <c>chat.rate_limited</c>,
/// <c>validation_failed</c>) — không lộ chi tiết.
/// </summary>
[Authorize]
public sealed class ChatHub(IPresenceTracker presence, ISender sender, CurrentUser currentUser)
    : PresenceHub<IChatHubClient>(presence, RealtimeHub.Chat)
{
    public const string Path = RealtimeHubPaths.Chat;

    /// <summary>Gửi tin; sự kiện <c>MessageReceived</c> tới mọi kết nối của cả hai thành viên sau khi lưu.</summary>
    public async Task<MessageDto> SendMessage(Guid conversationId, SendMessageRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        BindCaller();
        var result = await sender.Send(
            new SendMessageCommand(
                conversationId,
                request.Type,
                request.Content,
                request.AttachmentId,
                request.ClientMessageId
            ),
            Context.ConnectionAborted
        );
        return Unwrap(result);
    }

    /// <summary>
    /// Đang gõ / ngừng gõ: <c>TypingChanged</c> tới đối phương (không lưu). Tối đa 1 sự kiện/2 giây mỗi hội thoại — vượt thì
    /// bỏ qua im lặng (không lỗi).
    /// </summary>
    public async Task Typing(Guid conversationId, bool isTyping)
    {
        BindCaller();
        var notice = Unwrap(
            await sender.Send(
                new NotifyTypingCommand(conversationId, isTyping),
                Context.ConnectionAborted
            )
        );
        if (notice is null)
        {
            return;
        }

        await Clients
            .User(
                notice.RecipientId.ToString("D", System.Globalization.CultureInfo.InvariantCulture)
            )
            .TypingChanged(notice.Payload);
    }

    /// <summary>Đánh dấu đã đọc tới <paramref name="upToMessageId"/> (hoặc tin mới nhất); <c>ConversationRead</c> tới đối phương.</summary>
    public async Task<ConversationReadDto> MarkRead(Guid conversationId, Guid? upToMessageId)
    {
        BindCaller();
        return Unwrap(
            await sender.Send(
                new MarkConversationReadCommand(conversationId, upToMessageId),
                Context.ConnectionAborted
            )
        );
    }

    private void BindCaller() =>
        currentUser.UsePrincipal(Context.User ?? throw new HubException("unauthorized"));

    private static T Unwrap<T>(Result<T> result) =>
        result.IsSuccess ? result.Value : throw new HubException(result.Error.Code);
}
