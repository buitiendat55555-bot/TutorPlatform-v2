using Microsoft.EntityFrameworkCore;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Bộ đếm sử dụng AI theo (người dùng, ngày). Mọi thay đổi là một câu lệnh upsert nguyên tử
/// (<c>INSERT … ON CONFLICT DO UPDATE</c>) nên request đồng thời không thể cùng vượt hạn mức. Đây là DML, không đổi schema.
/// </summary>
public sealed class AiUsageStore(AppDbContext db) : IAiUsageStore
{
    public async Task<AiUsage> GetAsync(
        Guid userId,
        DateOnly day,
        CancellationToken cancellationToken
    )
    {
        var row = await db
            .AiUsageDaily.AsNoTracking()
            .Where(u => u.UserId == userId && u.Day == day)
            .Select(u => new AiUsage(u.Chat, u.Generate, u.Transcribe, u.OutputTokens))
            .FirstOrDefaultAsync(cancellationToken);
        return row ?? AiUsage.None;
    }

    public async Task<bool> TryReserveChatAsync(
        Guid userId,
        DateOnly day,
        int chatLimit,
        int outputTokenLimit,
        CancellationToken cancellationToken
    )
    {
        var affected = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO ai_usage_daily (user_id, day, chat, generate, transcribe, output_tokens)
            VALUES ({userId}, {day}, 1, 0, 0, 0)
            ON CONFLICT (user_id, day) DO UPDATE SET chat = ai_usage_daily.chat + 1
            WHERE ai_usage_daily.chat < {chatLimit} AND ai_usage_daily.output_tokens < {outputTokenLimit}
            """,
            cancellationToken
        );
        return affected > 0;
    }

    public async Task<bool> TryReserveGenerateAsync(
        Guid userId,
        DateOnly day,
        int generateLimit,
        int outputTokenLimit,
        CancellationToken cancellationToken
    )
    {
        var affected = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO ai_usage_daily (user_id, day, chat, generate, transcribe, output_tokens)
            VALUES ({userId}, {day}, 0, 1, 0, 0)
            ON CONFLICT (user_id, day) DO UPDATE SET generate = ai_usage_daily.generate + 1
            WHERE ai_usage_daily.generate < {generateLimit} AND ai_usage_daily.output_tokens < {outputTokenLimit}
            """,
            cancellationToken
        );
        return affected > 0;
    }

    public async Task<bool> TryReserveTranscribeAsync(
        Guid userId,
        DateOnly day,
        int transcribeLimit,
        CancellationToken cancellationToken
    )
    {
        var affected = await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO ai_usage_daily (user_id, day, chat, generate, transcribe, output_tokens)
            VALUES ({userId}, {day}, 0, 0, 1, 0)
            ON CONFLICT (user_id, day) DO UPDATE SET transcribe = ai_usage_daily.transcribe + 1
            WHERE ai_usage_daily.transcribe < {transcribeLimit}
            """,
            cancellationToken
        );
        return affected > 0;
    }

    public async Task RefundTranscribeAsync(
        Guid userId,
        DateOnly day,
        CancellationToken cancellationToken
    ) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE ai_usage_daily SET transcribe = GREATEST(transcribe - 1, 0)
            WHERE user_id = {userId} AND day = {day}
            """,
            cancellationToken
        );

    public async Task RefundGenerateAsync(
        Guid userId,
        DateOnly day,
        CancellationToken cancellationToken
    ) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE ai_usage_daily SET generate = GREATEST(generate - 1, 0)
            WHERE user_id = {userId} AND day = {day}
            """,
            cancellationToken
        );

    public async Task RefundChatAsync(
        Guid userId,
        DateOnly day,
        CancellationToken cancellationToken
    ) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            UPDATE ai_usage_daily SET chat = GREATEST(chat - 1, 0)
            WHERE user_id = {userId} AND day = {day}
            """,
            cancellationToken
        );

    public async Task AddOutputTokensAsync(
        Guid userId,
        DateOnly day,
        int tokens,
        CancellationToken cancellationToken
    ) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO ai_usage_daily (user_id, day, chat, generate, transcribe, output_tokens)
            VALUES ({userId}, {day}, 0, 0, 0, {tokens})
            ON CONFLICT (user_id, day) DO UPDATE SET output_tokens = ai_usage_daily.output_tokens + {tokens}
            """,
            cancellationToken
        );
}
