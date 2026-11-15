using System.Text.Json;
using System.Text.Json.Serialization;
using TutorPlatform.Domain.Notifications;

namespace TutorPlatform.Application.Notifications;

/// <summary>
/// Thông báo trả qua REST và sự kiện hub <c>NotificationReceived</c>. Thông báo gộp (vd. <c>NewMessage</c>) giữ nguyên
/// <c>id</c> và tăng <see cref="UpdatedAt"/>: client nhận cùng <c>id</c> thì THAY THẾ (upsert) khi <c>updatedAt</c> không cũ
/// hơn bản đang giữ, bỏ qua nếu cũ hơn.
/// </summary>
public sealed record NotificationDto(
    Guid Id,
    NotificationType Type,
    string Title,
    string Body,
    NotificationDataDto Data,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReadAt,
    DateTimeOffset UpdatedAt
)
{
    public bool IsRead => ReadAt is not null;

    public static NotificationDto From(Notification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        return new NotificationDto(
            notification.Id,
            notification.Type,
            notification.Title,
            notification.Body,
            NotificationDataDto.Parse(notification.Data),
            notification.CreatedAt,
            notification.ReadAt,
            notification.UpdatedAt
        );
    }
}

/// <summary>Id điều hướng kèm thông báo (cột <c>data</c> jsonb); trường không liên quan là <c>null</c>.</summary>
public sealed record NotificationDataDto(
    Guid? BookingId = null,
    Guid? SessionId = null,
    Guid? ConversationId = null,
    Guid? MessageId = null,
    Guid? WithdrawalId = null,
    Guid? DisputeId = null,
    Guid? TutorProfileId = null,
    int? Count = null,
    Guid? DocumentId = null,
    Guid? AssignmentId = null
)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static NotificationDataDto From(NotificationArgs args)
    {
        ArgumentNullException.ThrowIfNull(args);
        return new NotificationDataDto(
            args.BookingId,
            args.SessionId,
            args.ConversationId,
            args.MessageId,
            args.WithdrawalId,
            args.DisputeId,
            args.TutorProfileId,
            args.Count,
            args.DocumentId,
            args.AssignmentId
        );
    }

    /// <summary>JSON lưu DB (bỏ trường null); không có id nào ⇒ <c>null</c>.</summary>
    public string? ToJson()
    {
        var json = JsonSerializer.Serialize(this, Options);
        return json == "{}" ? null : json;
    }

    /// <summary>Đọc lại từ cột <c>data</c>; rỗng/hỏng ⇒ đối tượng rỗng (không làm hỏng danh sách).</summary>
    public static NotificationDataDto Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new NotificationDataDto();
        }

        try
        {
            return JsonSerializer.Deserialize<NotificationDataDto>(json, Options)
                ?? new NotificationDataDto();
        }
        catch (JsonException)
        {
            return new NotificationDataDto();
        }
    }
}

/// <summary>Số thông báo chưa đọc.</summary>
public sealed record UnreadCountDto(int Count);
