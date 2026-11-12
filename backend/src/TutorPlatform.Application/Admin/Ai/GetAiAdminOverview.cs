using FluentValidation;
using Mediator;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Ai;

namespace TutorPlatform.Application.Admin.Ai;

/// <summary>Máy chạy mô hình: trạng thái và model cấu hình (không có địa chỉ máy chủ).</summary>
public sealed record AiAdminHealthDto(
    string Provider,
    bool Enabled,
    bool Reachable,
    bool ChatModelReady,
    bool EmbeddingModelReady,
    bool CircuitOpen,
    string ChatModel,
    string EmbeddingModel,
    DateTimeOffset CheckedAt
);

/// <summary>Số liệu một ngày (giờ Việt Nam) của lượt trả lời trợ giảng.</summary>
public sealed record AiAdminDayDto(
    DateOnly Day,
    int Requests,
    int Completed,
    int Moderated,
    int Failed,
    int Cancelled,
    int TimedOut,
    long OutputTokens
);

/// <summary>Độ trễ token đầu (ms) của các lượt có đo; <c>null</c> khi chưa có mẫu.</summary>
public sealed record AiAdminTtftDto(int Samples, long? P50Ms, long? P95Ms);

/// <summary>Số tài liệu theo trạng thái xử lý (toàn hệ thống, không có tiêu đề/nội dung).</summary>
public sealed record AiAdminDocumentsDto(int Pending, int Processing, int Ready, int Failed);

/// <summary>Tổng quan trợ giảng AI cho quản trị. Chỉ có số liệu tổng hợp — không bao giờ có nội dung hội thoại/tài liệu.</summary>
public sealed record AiAdminOverviewDto(
    int Days,
    DateTimeOffset From,
    DateTimeOffset To,
    AiAdminHealthDto Health,
    int Requests,
    int Completed,
    int Moderated,
    int Failed,
    int Cancelled,
    int TimedOut,
    AiAdminTtftDto Ttft,
    IReadOnlyList<AiAdminDayDto> PerDay,
    AiAdminDocumentsDto Documents
);

public sealed record GetAiAdminOverviewQuery(int Days = GetAiAdminOverviewQuery.DefaultDays)
    : IQuery<Result<AiAdminOverviewDto>>
{
    public const int DefaultDays = 7;
    public const int MaxDays = 30;
}

public sealed class GetAiAdminOverviewQueryValidator : AbstractValidator<GetAiAdminOverviewQuery>
{
    public GetAiAdminOverviewQueryValidator()
    {
        RuleFor(x => x.Days)
            .InclusiveBetween(1, GetAiAdminOverviewQuery.MaxDays)
            .WithName("days")
            .WithMessage(AiText.Format(Messages.AdminAiDaysRange, GetAiAdminOverviewQuery.MaxDays));
    }
}

public sealed class GetAiAdminOverviewQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    IAiAvailability availability,
    TimeProvider time
) : IQueryHandler<GetAiAdminOverviewQuery, Result<AiAdminOverviewDto>>
{
    private sealed record Row(
        DateTimeOffset CreatedAt,
        AiMessageStatus Status,
        long? TtftMs,
        int OutputTokens
    );

    public async ValueTask<Result<AiAdminOverviewDto>> Handle(
        GetAiAdminOverviewQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);

        var now = time.GetUtcNow();
        var today = AiQuotaService.DayOf(now);
        var firstDay = today.AddDays(-(query.Days - 1));
        var from = new DateTimeOffset(
            firstDay.ToDateTime(TimeOnly.MinValue),
            AiQuotaService.VietnamOffset
        );

        var fromUtc = from.ToUniversalTime();
        // Một lượt trả lời = một tin trợ giảng; chỉ lấy cột số liệu, không đụng tới nội dung.
        var rows = await executor.ToListAsync(
            db.AiMessages.Where(m => m.Role == AiMessageRole.Assistant && m.CreatedAt >= fromUtc)
                .Select(m => new Row(m.CreatedAt, m.Status, m.TtftMs, m.OutputTokens)),
            cancellationToken
        );

        var perDay = new List<AiAdminDayDto>(query.Days);
        for (var i = 0; i < query.Days; i++)
        {
            var day = firstDay.AddDays(i);
            var dayRows = rows.Where(r => AiQuotaService.DayOf(r.CreatedAt) == day).ToList();
            perDay.Add(
                new AiAdminDayDto(
                    day,
                    dayRows.Count,
                    Count(dayRows, AiMessageStatus.Completed),
                    Count(dayRows, AiMessageStatus.Moderated),
                    Count(dayRows, AiMessageStatus.Failed),
                    Count(dayRows, AiMessageStatus.Cancelled),
                    Count(dayRows, AiMessageStatus.TimedOut),
                    dayRows.Sum(r => (long)r.OutputTokens)
                )
            );
        }

        var ttfts = rows.Where(r => r.TtftMs is > 0).Select(r => r.TtftMs!.Value).Order().ToList();

        var docGroups = await executor.ToListAsync(
            db.LearningDocuments.GroupBy(d => d.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() }),
            cancellationToken
        );
        int Docs(DocumentStatus s) => docGroups.FirstOrDefault(g => g.Status == s)?.Count ?? 0;

        var snap = await availability.GetAsync(cancellationToken);
        return new AiAdminOverviewDto(
            query.Days,
            from,
            now,
            new AiAdminHealthDto(
                snap.Provider,
                snap.Enabled,
                snap.Reachable,
                snap.ChatModelReady,
                snap.EmbeddingModelReady,
                snap.CircuitOpen,
                snap.ChatModel,
                snap.EmbeddingModel,
                snap.CheckedAt
            ),
            rows.Count,
            Count(rows, AiMessageStatus.Completed),
            Count(rows, AiMessageStatus.Moderated),
            Count(rows, AiMessageStatus.Failed),
            Count(rows, AiMessageStatus.Cancelled),
            Count(rows, AiMessageStatus.TimedOut),
            new AiAdminTtftDto(ttfts.Count, Percentile(ttfts, 0.50), Percentile(ttfts, 0.95)),
            perDay,
            new AiAdminDocumentsDto(
                Docs(DocumentStatus.Pending),
                Docs(DocumentStatus.Processing),
                Docs(DocumentStatus.Ready),
                Docs(DocumentStatus.Failed)
            )
        );
    }

    private static int Count(List<Row> rows, AiMessageStatus status) =>
        rows.Count(r => r.Status == status);

    /// <summary>Nearest-rank trên danh sách đã sắp tăng dần; rỗng ⇒ <c>null</c>.</summary>
    public static long? Percentile(IReadOnlyList<long> sorted, double p)
    {
        if (sorted.Count == 0)
        {
            return null;
        }

        var rank = (int)Math.Ceiling(p * sorted.Count);
        return sorted[Math.Clamp(rank, 1, sorted.Count) - 1];
    }
}
