using FluentValidation;
using Mediator;
using Microsoft.Extensions.AI;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Application.Ai.Rag;
using TutorPlatform.Application.Ai.Safety;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Tutors.Search;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Ai.Matching;

/// <summary>Giới hạn của gợi ý gia sư.</summary>
public static class TutorMatchLimits
{
    public const int NeedMaxLength = 500;

    /// <summary>Số gia sư trả về.</summary>
    public const int Results = 5;
}

/// <summary>Bộ lọc đã áp dụng, trả cho UI hiển thị ("Môn Toán, cấp THPT, dưới 200.000đ") và cho phép chỉnh.</summary>
public sealed record TutorNeedFiltersDto(
    Guid? SubjectId,
    string? Subject,
    Guid? GradeLevelId,
    string? GradeLevel,
    TeachingMode? Mode,
    decimal? MaxHourlyRate,
    string? Area
);

/// <summary>Một gia sư được gợi ý kèm các lý do dựng từ dữ liệu.</summary>
public sealed record TutorRecommendationDto(
    TutorSummaryDto Tutor,
    IReadOnlyList<string> MatchReasons
);

public sealed record TutorRecommendationsDto(
    TutorNeedFiltersDto Filters,
    IReadOnlyList<TutorRecommendationDto> Items
);

/// <summary>
/// Gợi ý gia sư từ mô tả nhu cầu bằng ngôn ngữ tự nhiên (A15): (1) model trích bộ lọc có kiểm theo danh mục thật; (2) SQL lọc
/// cứng hồ sơ <c>Approved</c> + bộ lọc; (3) xếp theo khoảng cách embedding <c>search_query:</c> (điểm đánh giá làm tie-break);
/// (4) trả 5 gia sư kèm lý do dựng từ dữ liệu. Cần model chat và embedding sẵn sàng (503 nếu không); tính vào hạn mức sinh.
/// </summary>
public sealed record RecommendTutorsQuery(string Need) : IQuery<Result<TutorRecommendationsDto>>;

public sealed class RecommendTutorsQueryValidator : AbstractValidator<RecommendTutorsQuery>
{
    public RecommendTutorsQueryValidator()
    {
        RuleFor(x => x.Need)
            .NotEmpty()
            .WithMessage(
                AiText.Format(Messages.AiTutorNeedRequired, TutorMatchLimits.NeedMaxLength)
            )
            .Must(n => n is null || n.Trim().Length <= TutorMatchLimits.NeedMaxLength)
            .WithMessage(
                AiText.Format(Messages.AiTutorNeedTooLong, TutorMatchLimits.NeedMaxLength)
            );
    }
}

public sealed class RecommendTutorsQueryHandler(
    ICurrentUser currentUser,
    AiPreconditions preconditions,
    AiInputGuard inputGuard,
    AiQuotaService quota,
    IAiConcurrencyGate gate,
    NeedFilterExtractor extractor,
    IEmbeddingGenerator<string, Embedding<float>> embeddings,
    ITutorVectorSearch vectorSearch,
    IAiAvailability availability,
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor,
    AiSettings settings,
    TimeProvider time,
    Bookings.Common.BookingSettings booking
) : IQueryHandler<RecommendTutorsQuery, Result<TutorRecommendationsDto>>
{
    public async ValueTask<Result<TutorRecommendationsDto>> Handle(
        RecommendTutorsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (await preconditions.CheckChatAsync(cancellationToken) is { } chatDown)
        {
            return chatDown;
        }

        if (await preconditions.CheckEmbeddingsAsync(cancellationToken) is { } embedDown)
        {
            return embedDown;
        }

        var check = inputGuard.Check(query.Need.Trim());
        if (check.Verdict != InputVerdict.Allowed)
        {
            return AiErrors.ContentBlocked;
        }

        if (await quota.TryReserveGenerateAsync(userId, cancellationToken) is { } exceeded)
        {
            return exceeded;
        }

        var lease = await gate.AcquireAsync(userId, cancellationToken);
        if (lease.IsFailure)
        {
            await quota.RefundGenerateAsync(userId, CancellationToken.None);
            return lease.Error;
        }

        using var held = lease.Value;
        // Client huỷ (OperationCanceledException) không được hoàn lượt; chỉ lỗi do máy chạy mô hình mới hoàn.
        var result = await RecommendAsync(check.Masked, cancellationToken);
        if (result.IsFailure)
        {
            if (AiErrors.IsMachineFault(result.Error))
            {
                await quota.RefundGenerateAsync(userId, CancellationToken.None);
            }

            return result.Error;
        }

        return await Finish(userId, result.Value);
    }

    private async Task<Result<TutorRecommendationsDto>> Finish(Guid userId, Recommended r)
    {
        await quota.AddOutputTokensAsync(userId, r.OutputTokens, CancellationToken.None);
        return r.Dto;
    }

    private async Task<Result<Recommended>> RecommendAsync(
        string need,
        CancellationToken cancellationToken
    )
    {
        var catalog = new NeedCatalog(
            await executor.ToListAsync(
                db.Subjects.OrderBy(s => s.Name).Select(s => new CatalogEntry(s.Id, s.Name)),
                cancellationToken
            ),
            await executor.ToListAsync(
                db.GradeLevels.OrderBy(g => g.SortOrder)
                    .Select(g => new CatalogEntry(g.Id, g.Name)),
                cancellationToken
            )
        );
        var extracted = await extractor.ExtractAsync(need, catalog, cancellationToken);
        if (extracted.IsFailure)
        {
            return extracted.Error;
        }

        var filters = extracted.Value.Filters;
        float[] vector;
        try
        {
            var generated = await embeddings.GenerateAsync(
                [EmbeddingPrefixes.ForQuery(need)],
                cancellationToken: cancellationToken
            );
            vector = generated[0].Vector.ToArray();
        }
        catch (Exception ex)
            when (ex
                    is HttpRequestException
                        or IOException
                        or TimeoutException
                        or TaskCanceledException
                && !cancellationToken.IsCancellationRequested
            )
        {
            availability.ReportConnectionFailure();
            return AiErrors.Unavailable;
        }

        if (vector.Length != settings.EmbeddingDimensions)
        {
            return AiErrors.Unavailable;
        }

        var candidates =
            from p in TutorProfileFilters.Apply(
                db,
                filters.SubjectId,
                filters.GradeLevelId,
                null,
                filters.MaxHourlyRate,
                null,
                filters.Mode,
                filters.Area
            )
            join u in users.Users on p.UserId equals u.Id
            where !u.IsDisabled
            select p.Id;

        var hits = await vectorSearch.SearchAsync(
            candidates,
            vector,
            TutorMatchLimits.Results,
            cancellationToken
        );
        var ids = hits.Select(h => h.TutorProfileId).ToList();
        if (ids.Count < TutorMatchLimits.Results)
        {
            // Hồ sơ chưa kịp có embedding (vừa được duyệt, worker chưa chạy) vẫn lọt bộ lọc cứng: điền theo điểm đánh giá.
            var taken = ids.ToList();
            var fill = await executor.ToListAsync(
                db.TutorProfiles.Where(p => candidates.Contains(p.Id) && !taken.Contains(p.Id))
                    .OrderByDescending(p => p.RatingAverage)
                    .ThenByDescending(p => p.ReviewCount)
                    .ThenBy(p => p.Id)
                    .Select(p => p.Id)
                    .Take(TutorMatchLimits.Results - ids.Count),
                cancellationToken
            );
            ids.AddRange(fill);
        }

        var summaries = await TutorSummaryLoader.LoadAsync(
            db,
            users,
            executor,
            ids,
            time.GetUtcNow(),
            booking,
            cancellationToken
        );
        var distances = hits.ToDictionary(h => h.TutorProfileId, h => h.Distance);
        var items = ids.Where(summaries.ContainsKey)
            .Select(id => new TutorRecommendationDto(
                summaries[id],
                MatchReasonBuilder.Build(
                    summaries[id],
                    filters,
                    distances.TryGetValue(id, out var d) ? d : null,
                    settings.Rag.MaxDistance
                )
            ))
            .ToList();

        return new Recommended(
            new TutorRecommendationsDto(
                new TutorNeedFiltersDto(
                    filters.SubjectId,
                    filters.SubjectName,
                    filters.GradeLevelId,
                    filters.GradeLevelName,
                    filters.Mode,
                    filters.MaxHourlyRate,
                    filters.Area
                ),
                items
            ),
            extracted.Value.OutputTokens
        );
    }

    private sealed record Recommended(TutorRecommendationsDto Dto, int OutputTokens);
}
