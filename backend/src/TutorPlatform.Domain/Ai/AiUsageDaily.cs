namespace TutorPlatform.Domain.Ai;

/// <summary>
/// Bộ đếm sử dụng AI theo (người dùng, ngày Việt Nam). Chỉ cập nhật bằng upsert nguyên tử ở Infrastructure
/// (<c>IAiUsageStore</c>), entity này để truy vấn/ánh xạ.
/// </summary>
public sealed class AiUsageDaily
{
    private AiUsageDaily() { }

    public Guid UserId { get; private set; }

    public DateOnly Day { get; private set; }

    public int Chat { get; private set; }

    public int Generate { get; private set; }

    public int Transcribe { get; private set; }

    public int OutputTokens { get; private set; }
}
