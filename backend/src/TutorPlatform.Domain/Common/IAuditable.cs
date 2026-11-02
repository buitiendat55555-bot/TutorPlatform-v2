namespace TutorPlatform.Domain.Common;

/// <summary>Đánh dấu entity được ghi vết thời gian. Giá trị luôn là UTC.</summary>
public interface IAuditable
{
    DateTimeOffset CreatedAt { get; }

    DateTimeOffset? UpdatedAt { get; }
}
