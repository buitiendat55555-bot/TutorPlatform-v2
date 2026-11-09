using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Usage;

/// <summary>Mức đã dùng trong một ngày (giờ Việt Nam).</summary>
public sealed record AiUsage(int Chat, int Generate, int Transcribe, int OutputTokens)
{
    public static AiUsage None { get; } = new(0, 0, 0, 0);
}

/// <summary>Kho bộ đếm sử dụng; mọi cập nhật là nguyên tử (upsert) nên nhiều request đồng thời không vượt hạn mức.</summary>
public interface IAiUsageStore
{
    Task<AiUsage> GetAsync(Guid userId, DateOnly day, CancellationToken cancellationToken);

    /// <summary>Tăng đếm chat nếu chưa chạm hạn mức chat và hạn mức token; <c>false</c> nếu đã chạm.</summary>
    Task<bool> TryReserveChatAsync(
        Guid userId,
        DateOnly day,
        int chatLimit,
        int outputTokenLimit,
        CancellationToken cancellationToken
    );

    /// <summary>Tăng đếm sinh nội dung (quiz, flashcard, tóm tắt, kế hoạch) nếu chưa chạm hạn mức sinh và hạn mức token; <c>false</c> nếu đã chạm.</summary>
    Task<bool> TryReserveGenerateAsync(
        Guid userId,
        DateOnly day,
        int generateLimit,
        int outputTokenLimit,
        CancellationToken cancellationToken
    );

    /// <summary>Tăng đếm chuyển giọng nói nếu chưa chạm hạn mức; <c>false</c> nếu đã chạm.</summary>
    Task<bool> TryReserveTranscribeAsync(
        Guid userId,
        DateOnly day,
        int transcribeLimit,
        CancellationToken cancellationToken
    );

    /// <summary>Trả lại một lượt chuyển giọng nói (lỗi do máy, người dùng không bị trừ).</summary>
    Task RefundTranscribeAsync(Guid userId, DateOnly day, CancellationToken cancellationToken);

    /// <summary>Trả lại một lượt sinh (lỗi do máy chạy mô hình, người dùng không bị trừ).</summary>
    Task RefundGenerateAsync(Guid userId, DateOnly day, CancellationToken cancellationToken);

    /// <summary>Trả lại một lượt chat (lượt lỗi do máy chạy mô hình, người dùng không bị trừ).</summary>
    Task RefundChatAsync(Guid userId, DateOnly day, CancellationToken cancellationToken);

    Task AddOutputTokensAsync(
        Guid userId,
        DateOnly day,
        int tokens,
        CancellationToken cancellationToken
    );
}

/// <summary>Hạn mức còn lại cho UI ("Còn 72/80 câu hỏi hôm nay").</summary>
public sealed record AiQuotaDto(
    int ChatLimit,
    int ChatRemaining,
    int GenerateLimit,
    int GenerateRemaining,
    int TranscribeLimit,
    int TranscribeRemaining,
    int OutputTokenLimit,
    int OutputTokensRemaining,
    DateTimeOffset ResetsAt
);

/// <summary>Hạn mức ngày theo giờ Việt Nam (UTC+7, không có giờ mùa hè).</summary>
public sealed class AiQuotaService(IAiUsageStore store, AiSettings settings, TimeProvider time)
{
    public static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    /// <summary>Ngày Việt Nam chứa thời điểm <paramref name="utc"/>.</summary>
    public static DateOnly DayOf(DateTimeOffset utc) =>
        DateOnly.FromDateTime(utc.ToOffset(VietnamOffset).DateTime);

    /// <summary>00:00 giờ Việt Nam của ngày kế tiếp.</summary>
    public static DateTimeOffset NextReset(DateTimeOffset utc)
    {
        var next = DayOf(utc).AddDays(1);
        return new DateTimeOffset(next.ToDateTime(TimeOnly.MinValue), VietnamOffset);
    }

    /// <summary>Giữ chỗ một lượt chat; lỗi 429 <c>ai.quota_exceeded</c> (kèm Retry-After tới 00:00) nếu hết.</summary>
    public async Task<Error?> TryReserveChatAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var ok = await store.TryReserveChatAsync(
            userId,
            DayOf(now),
            settings.Quota.ChatPerDay,
            settings.Quota.OutputTokensPerDay,
            cancellationToken
        );
        if (ok)
        {
            return null;
        }

        var seconds = (int)Math.Ceiling((NextReset(now) - now).TotalSeconds);
        return Error.TooManyRequests(
            AiErrors.QuotaExceeded.Code,
            AiErrors.QuotaExceeded.Description,
            seconds
        );
    }

    /// <summary>Giữ chỗ một lượt sinh nội dung học tập; 429 <c>ai.quota_exceeded</c> nếu hết.</summary>
    public async Task<Error?> TryReserveGenerateAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var now = time.GetUtcNow();
        var ok = await store.TryReserveGenerateAsync(
            userId,
            DayOf(now),
            settings.Quota.GeneratePerDay,
            settings.Quota.OutputTokensPerDay,
            cancellationToken
        );
        if (ok)
        {
            return null;
        }

        var seconds = (int)Math.Ceiling((NextReset(now) - now).TotalSeconds);
        return Error.TooManyRequests(
            AiErrors.QuotaExceeded.Code,
            AiErrors.QuotaExceeded.Description,
            seconds
        );
    }

    /// <summary>Giữ chỗ một lượt chuyển giọng nói; 429 <c>ai.quota_exceeded</c> nếu hết.</summary>
    public async Task<Error?> TryReserveTranscribeAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var now = time.GetUtcNow();
        var ok = await store.TryReserveTranscribeAsync(
            userId,
            DayOf(now),
            settings.Quota.TranscribePerDay,
            cancellationToken
        );
        if (ok)
        {
            return null;
        }

        var seconds = (int)Math.Ceiling((NextReset(now) - now).TotalSeconds);
        return Error.TooManyRequests(
            AiErrors.QuotaExceeded.Code,
            AiErrors.QuotaExceeded.Description,
            seconds
        );
    }

    public Task RefundTranscribeAsync(Guid userId, CancellationToken cancellationToken) =>
        store.RefundTranscribeAsync(userId, DayOf(time.GetUtcNow()), cancellationToken);

    public Task RefundGenerateAsync(Guid userId, CancellationToken cancellationToken) =>
        store.RefundGenerateAsync(userId, DayOf(time.GetUtcNow()), cancellationToken);

    public Task RefundChatAsync(Guid userId, CancellationToken cancellationToken) =>
        store.RefundChatAsync(userId, DayOf(time.GetUtcNow()), cancellationToken);

    public Task AddOutputTokensAsync(
        Guid userId,
        int tokens,
        CancellationToken cancellationToken
    ) =>
        tokens <= 0
            ? Task.CompletedTask
            : store.AddOutputTokensAsync(
                userId,
                DayOf(time.GetUtcNow()),
                tokens,
                cancellationToken
            );

    public async Task<AiQuotaDto> GetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var used = await store.GetAsync(userId, DayOf(now), cancellationToken);
        var q = settings.Quota;
        return new AiQuotaDto(
            q.ChatPerDay,
            Math.Max(0, q.ChatPerDay - used.Chat),
            q.GeneratePerDay,
            Math.Max(0, q.GeneratePerDay - used.Generate),
            q.TranscribePerDay,
            Math.Max(0, q.TranscribePerDay - used.Transcribe),
            q.OutputTokensPerDay,
            Math.Max(0, q.OutputTokensPerDay - used.OutputTokens),
            NextReset(now)
        );
    }
}
