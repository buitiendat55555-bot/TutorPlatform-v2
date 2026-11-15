using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Gamification;

/// <summary>Huy hiệu người dùng đã nhận (mỗi mã một lần: unique <c>(user_id, code)</c>).</summary>
public sealed class UserBadge : Entity
{
    public const int CodeMaxLength = 64;

    private UserBadge() { }

    private UserBadge(Guid userId, string code, DateTimeOffset awardedAt)
    {
        UserId = userId;
        Code = code;
        AwardedAt = awardedAt;
    }

    public Guid UserId { get; private set; }

    public string Code { get; private set; } = string.Empty;

    public DateTimeOffset AwardedAt { get; private set; }

    public static UserBadge Create(Guid userId, string code, DateTimeOffset now)
    {
        DomainGuard.NotEmpty(userId, "badge.invalid_user", DomainMessages.BadgeInvalidUser);
        if (!BadgeCatalog.IsKnown(code))
        {
            throw new DomainException("badge.unknown_code", DomainMessages.BadgeUnknownCode);
        }

        return new UserBadge(userId, code, now.ToUniversalTime());
    }
}
