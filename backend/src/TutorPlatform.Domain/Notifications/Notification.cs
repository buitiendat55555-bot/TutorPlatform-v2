using System.Text.Json;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Notifications;

/// <summary>
/// Thông báo của một người dùng (R5): lưu DB trong cùng giao dịch nghiệp vụ rồi đẩy realtime sau commit — offline vẫn
/// không mất. <see cref="Data"/> là đối tượng JSON nhỏ (id liên quan) để client điều hướng.
/// </summary>
public sealed class Notification : Entity
{
    public const int TitleMaxLength = 200;
    public const int BodyMaxLength = 1000;
    public const int DataMaxLength = 4000;

    private Notification() { }

    private Notification(
        Guid userId,
        NotificationType type,
        string title,
        string body,
        string? data,
        DateTimeOffset createdAt
    )
    {
        UserId = userId;
        Type = type;
        Title = title;
        Body = body;
        Data = data;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    /// <summary>Id tài khoản người nhận (<c>users.id</c>).</summary>
    public Guid UserId { get; private set; }

    public NotificationType Type { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Body { get; private set; } = string.Empty;

    /// <summary>Đối tượng JSON (cột <c>jsonb</c>) hoặc <c>null</c>.</summary>
    public string? Data { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Lần đổi nội dung gần nhất (UTC): bằng <see cref="CreatedAt"/> lúc tạo, tiến lên mỗi lần <see cref="Refresh"/> (gộp).
    /// Client nhận cùng <c>id</c> thì thay thế khi <c>updatedAt</c> mới hơn.
    /// </summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Thời điểm đã đọc (UTC); <c>null</c> = chưa đọc.</summary>
    public DateTimeOffset? ReadAt { get; private set; }

    public bool IsRead => ReadAt is not null;

    public static Notification Create(
        Guid userId,
        NotificationType type,
        string? title,
        string? body,
        string? data,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(
            userId,
            "notification.invalid_user",
            DomainMessages.NotificationInvalidUser
        );
        if (!Enum.IsDefined(type))
        {
            throw new DomainException(
                "notification.invalid_type",
                DomainMessages.NotificationInvalidType
            );
        }

        var validTitle = DomainGuard.RequiredText(
            title,
            TitleMaxLength,
            "notification.invalid_title",
            MessageFormat.Format(DomainMessages.NotificationInvalidTitle, TitleMaxLength)
        );
        var validBody = DomainGuard.RequiredText(
            body,
            BodyMaxLength,
            "notification.invalid_body",
            MessageFormat.Format(DomainMessages.NotificationInvalidBody, BodyMaxLength)
        );

        return new Notification(
            userId,
            type,
            validTitle,
            validBody,
            ValidateData(data),
            now.ToUniversalTime()
        );
    }

    /// <summary>
    /// Gộp thông báo chưa đọc (vd. nhiều tin nhắn mới cùng hội thoại): thay tiêu đề/nội dung/dữ liệu và đưa lên đầu danh
    /// sách (<see cref="CreatedAt"/> = <paramref name="now"/>, không lùi). Thông báo đã đọc thì không gộp (ném lỗi).
    /// </summary>
    public void Refresh(string? title, string? body, string? data, DateTimeOffset now)
    {
        if (ReadAt is not null)
        {
            throw new DomainException(
                "notification.already_read",
                DomainMessages.NotificationAlreadyRead
            );
        }

        Title = DomainGuard.RequiredText(
            title,
            TitleMaxLength,
            "notification.invalid_title",
            MessageFormat.Format(DomainMessages.NotificationInvalidTitle, TitleMaxLength)
        );
        Body = DomainGuard.RequiredText(
            body,
            BodyMaxLength,
            "notification.invalid_body",
            MessageFormat.Format(DomainMessages.NotificationInvalidBody, BodyMaxLength)
        );
        Data = ValidateData(data);
        var utc = now.ToUniversalTime();
        if (utc > CreatedAt)
        {
            CreatedAt = utc;
        }

        if (utc > UpdatedAt)
        {
            UpdatedAt = utc;
        }
    }

    /// <summary>Đánh dấu đã đọc; lần sau không đổi mốc (idempotent). Trả <c>true</c> khi vừa chuyển sang đã đọc.</summary>
    public bool MarkRead(DateTimeOffset now)
    {
        if (ReadAt is not null)
        {
            return false;
        }

        ReadAt = now.ToUniversalTime();
        return true;
    }

    private static string? ValidateData(string? data)
    {
        if (string.IsNullOrWhiteSpace(data))
        {
            return null;
        }

        if (data.Length > DataMaxLength)
        {
            throw InvalidData();
        }

        try
        {
            using var document = JsonDocument.Parse(data);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw InvalidData();
            }
        }
        catch (JsonException)
        {
            throw InvalidData();
        }

        return data;
    }

    private static DomainException InvalidData() =>
        new(
            "notification.invalid_data",
            MessageFormat.Format(DomainMessages.NotificationInvalidData, DataMaxLength)
        );
}
