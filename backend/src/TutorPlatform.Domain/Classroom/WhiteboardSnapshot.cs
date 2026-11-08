using System.Text.Json;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Classroom;

/// <summary>Lý do chụp bảng trắng (R10).</summary>
public enum WhiteboardSnapshotReason
{
    /// <summary>Người dùng bấm lưu.</summary>
    Manual = 0,

    /// <summary>Trước khi xoá bảng.</summary>
    Cleared = 1,

    /// <summary>Phòng học đóng (người cuối rời phòng).</summary>
    RoomClosed = 2,
}

/// <summary>
/// Ảnh chụp trạng thái bảng trắng của một buổi học (R10) dạng JSON (danh sách nét vẽ, toạ độ chuẩn hoá 0..1) — lưu khi
/// xoá bảng, lưu thủ công hoặc hết phòng, để tóm tắt/RAG ở GD7 dùng. Bất biến sau khi tạo.
/// </summary>
public sealed class WhiteboardSnapshot : Entity
{
    /// <summary>Số nét tối đa mỗi phòng (giới hạn trạng thái trong bộ nhớ).</summary>
    public const int MaxStrokes = 5000;

    /// <summary>Độ dài JSON tối đa (ký tự).</summary>
    public const int DataMaxLength = 16 * 1024 * 1024;

    private WhiteboardSnapshot() { }

    private WhiteboardSnapshot(
        Guid bookingSessionId,
        Guid createdBy,
        WhiteboardSnapshotReason reason,
        string data,
        int strokeCount,
        DateTimeOffset createdAt
    )
    {
        BookingSessionId = bookingSessionId;
        CreatedBy = createdBy;
        Reason = reason;
        Data = data;
        StrokeCount = strokeCount;
        CreatedAt = createdAt;
    }

    public Guid BookingSessionId { get; private set; }

    /// <summary>Id tài khoản kích hoạt việc chụp (<c>users.id</c>).</summary>
    public Guid CreatedBy { get; private set; }

    public WhiteboardSnapshotReason Reason { get; private set; }

    /// <summary>JSON (cột <c>jsonb</c>).</summary>
    public string Data { get; private set; } = string.Empty;

    public int StrokeCount { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static WhiteboardSnapshot Create(
        Guid bookingSessionId,
        Guid createdBy,
        WhiteboardSnapshotReason reason,
        string? data,
        int strokeCount,
        DateTimeOffset now
    )
    {
        DomainGuard.NotEmpty(
            bookingSessionId,
            "classroom.invalid_snapshot",
            DomainMessages.ClassroomInvalidSnapshot
        );
        DomainGuard.NotEmpty(
            createdBy,
            "classroom.invalid_snapshot",
            DomainMessages.ClassroomInvalidSnapshot
        );
        if (
            !Enum.IsDefined(reason)
            || strokeCount is < 0 or > MaxStrokes
            || string.IsNullOrWhiteSpace(data)
            || data.Length > DataMaxLength
            || !IsJson(data)
        )
        {
            throw new DomainException(
                "classroom.invalid_snapshot",
                DomainMessages.ClassroomInvalidSnapshot
            );
        }

        return new WhiteboardSnapshot(
            bookingSessionId,
            createdBy,
            reason,
            data,
            strokeCount,
            now.ToUniversalTime()
        );
    }

    private static bool IsJson(string data)
    {
        try
        {
            using var document = JsonDocument.Parse(data);
            return document.RootElement.ValueKind is JsonValueKind.Object or JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
