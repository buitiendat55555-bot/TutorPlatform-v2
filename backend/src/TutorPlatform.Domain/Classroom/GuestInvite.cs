using TutorPlatform.Domain.Common;

namespace TutorPlatform.Domain.Classroom;

/// <summary>
/// Lời mời khách vào lớp bằng mã QR (Đợt 16, ADR 0028), lưu bền từ Đợt 17 để API khởi động lại không làm mất lời mời
/// và khách đang xem. <see cref="SessionId"/> là phòng học (buổi 1-1 hoặc lớp nhóm), không có khoá ngoại vì có hai
/// loại phòng; lời mời tự hết sau <see cref="ExpiresAt"/> (không quá giờ đóng phòng). Chỉ giữ băm token khách.
/// </summary>
public sealed class GuestInvite : Entity
{
    public const int CodeLength = 6;
    public const int TitleMaxLength = 200;
    public const int NameMaxLength = 200;

    private readonly List<GuestInviteGuest> _guests = [];

    private GuestInvite() { }

    public GuestInvite(
        Guid sessionId,
        string code,
        string title,
        string subjectName,
        string tutorName,
        DateTimeOffset expiresAt,
        int maxGuests,
        DateTimeOffset createdAt
    )
    {
        SessionId = sessionId;
        Code = code;
        Title = title;
        SubjectName = subjectName;
        TutorName = tutorName;
        ExpiresAt = expiresAt;
        MaxGuests = maxGuests;
        CreatedAt = createdAt;
    }

    public Guid SessionId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string SubjectName { get; private set; } = string.Empty;
    public string TutorName { get; private set; } = string.Empty;
    public DateTimeOffset ExpiresAt { get; private set; }
    public int MaxGuests { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Gia sư thu hồi hoặc tạo mã mới (mã cũ hết hiệu lực).</summary>
    public DateTimeOffset? RevokedAt { get; private set; }

    public IReadOnlyList<GuestInviteGuest> Guests => _guests;

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;

    public GuestInviteGuest AddGuest(
        Guid guestId,
        string name,
        string tokenHash,
        DateTimeOffset now
    )
    {
        var guest = new GuestInviteGuest(guestId, Id, name, tokenHash, now);
        _guests.Add(guest);
        return guest;
    }
}

/// <summary>Một khách đã vào bằng lời mời; <see cref="Entity.Id"/> = GuestId; token chỉ lưu băm SHA-256 (hex).</summary>
public sealed class GuestInviteGuest : Entity
{
    public const int NameMaxLength = 60;
    public const int TokenHashLength = 64;

    private GuestInviteGuest() { }

    internal GuestInviteGuest(
        Guid id,
        Guid guestInviteId,
        string name,
        string tokenHash,
        DateTimeOffset joinedAt
    )
        : base(id)
    {
        GuestInviteId = guestInviteId;
        Name = name;
        TokenHash = tokenHash;
        JoinedAt = joinedAt;
    }

    public Guid GuestInviteId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string TokenHash { get; private set; } = string.Empty;
    public DateTimeOffset JoinedAt { get; private set; }
}
