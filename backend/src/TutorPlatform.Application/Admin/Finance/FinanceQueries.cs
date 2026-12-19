using System.Globalization;
using FluentValidation;
using Mediator;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Admin.Finance;

/// <summary>Khoảng ngày theo giờ Việt Nam (gồm cả hai đầu) → khoảng UTC nửa mở [đầu ngày from, đầu ngày sau to).</summary>
internal static class FinanceRange
{
    public const int MaxDays = 366;
    public const int DefaultDays = 30;
    public const int MaxTrendDays = 90;

    public static DateTimeOffset StartOfDayUtc(DateOnly day, TimeZoneInfo zone)
    {
        var local = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
    }

    public static DateOnly Today(TimeProvider time, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(time.GetUtcNow(), zone).DateTime);

    public static bool IsValid(DateOnly? from, DateOnly? to, int maxDays) =>
        from is not { } f
        || to is not { } t
        || (f <= t && t.DayNumber - f.DayNumber + 1 <= maxDays);

    public static string InvalidMessage(int maxDays) =>
        TutorValidation.Format(
            Messages.FinanceRangeInvalid,
            maxDays.ToString(CultureInfo.InvariantCulture)
        );
}

// ---------- Giao dịch cổng ----------

/// <summary>Giao dịch cổng cho admin, lọc trạng thái và ngày tạo (giờ VN, gồm cả hai đầu, khoảng ≤ 366 ngày), mới nhất trước.</summary>
public sealed record ListAdminPaymentsQuery(
    PaymentStatus? Status = null,
    DateOnly? From = null,
    DateOnly? To = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<AdminPaymentDto>>>;

public sealed class ListAdminPaymentsQueryValidator : AbstractValidator<ListAdminPaymentsQuery>
{
    public ListAdminPaymentsQueryValidator() =>
        RuleFor(x => x)
            .Must(q => FinanceRange.IsValid(q.From, q.To, FinanceRange.MaxDays))
            .OverridePropertyName("to")
            .WithMessage(FinanceRange.InvalidMessage(FinanceRange.MaxDays));
}

public sealed class ListAdminPaymentsQueryHandler(
    IFinanceReadService finance,
    BookingSettings settings
) : IQueryHandler<ListAdminPaymentsQuery, Result<PagedResult<AdminPaymentDto>>>
{
    public async ValueTask<Result<PagedResult<AdminPaymentDto>>> Handle(
        ListAdminPaymentsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var zone = settings.TimeZone;
        return await finance.ListPaymentsAsync(
            new PaymentListCriteria(
                query.Status,
                query.From is { } f ? FinanceRange.StartOfDayUtc(f, zone) : null,
                query.To is { } t ? FinanceRange.StartOfDayUtc(t.AddDays(1), zone) : null
            ),
            new PageRequest(query.Page, query.PageSize),
            cancellationToken
        );
    }
}

// ---------- Tổng hợp ----------

/// <summary>
/// Tổng hợp tài chính theo khoảng ngày giờ VN (gồm cả hai đầu, tối đa 366 ngày). Bỏ trống <c>to</c> = hôm nay, bỏ trống
/// <c>from</c> = 30 ngày tính tới <c>to</c>.
/// </summary>
public sealed record GetFinanceSummaryQuery(DateOnly? From = null, DateOnly? To = null)
    : IQuery<Result<FinanceSummaryDto>>;

public sealed class GetFinanceSummaryQueryValidator : AbstractValidator<GetFinanceSummaryQuery>
{
    public GetFinanceSummaryQueryValidator() =>
        RuleFor(x => x)
            .Must(q => FinanceRange.IsValid(q.From, q.To, FinanceRange.MaxDays))
            .OverridePropertyName("to")
            .WithMessage(FinanceRange.InvalidMessage(FinanceRange.MaxDays));
}

public sealed class GetFinanceSummaryQueryHandler(
    IFinanceReadService finance,
    BookingSettings settings,
    TimeProvider timeProvider
) : IQueryHandler<GetFinanceSummaryQuery, Result<FinanceSummaryDto>>
{
    public async ValueTask<Result<FinanceSummaryDto>> Handle(
        GetFinanceSummaryQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var zone = settings.TimeZone;
        var to = query.To ?? FinanceRange.Today(timeProvider, zone);
        var from = query.From ?? to.AddDays(1 - FinanceRange.DefaultDays);
        if (!FinanceRange.IsValid(from, to, FinanceRange.MaxDays))
        {
            return Error.Validation(
                new Dictionary<string, string[]>
                {
                    ["from"] = [FinanceRange.InvalidMessage(FinanceRange.MaxDays)],
                }
            );
        }

        var t = await finance.GetTotalsAsync(
            FinanceRange.StartOfDayUtc(from, zone),
            FinanceRange.StartOfDayUtc(to.AddDays(1), zone),
            cancellationToken
        );
        return new FinanceSummaryDto(
            from,
            to,
            t.GatewayInflow,
            t.WalletPayments,
            t.EscrowHeld,
            t.ReleasedToTutors,
            t.PlatformFees,
            t.Refunded,
            t.Withdrawn,
            t.PendingWithdrawals,
            t.PendingWithdrawalCount,
            t.PromotionsFunded
        );
    }
}

// ---------- Xu hướng theo ngày ----------

/// <summary>
/// Xu hướng tài chính theo ngày giờ VN (gồm cả hai đầu, tối đa 90 ngày) cho biểu đồ tổng quan admin. Bỏ trống
/// <c>to</c> = hôm nay, bỏ trống <c>from</c> = 30 ngày tính tới <c>to</c>. Ngày không có giao dịch trả số 0.
/// </summary>
public sealed record GetFinanceTrendQuery(DateOnly? From = null, DateOnly? To = null)
    : IQuery<Result<FinanceTrendDto>>;

public sealed class GetFinanceTrendQueryValidator : AbstractValidator<GetFinanceTrendQuery>
{
    public GetFinanceTrendQueryValidator() =>
        RuleFor(x => x)
            .Must(q => FinanceRange.IsValid(q.From, q.To, FinanceRange.MaxTrendDays))
            .OverridePropertyName("to")
            .WithMessage(FinanceRange.InvalidMessage(FinanceRange.MaxTrendDays));
}

public sealed class GetFinanceTrendQueryHandler(
    IFinanceReadService finance,
    BookingSettings settings,
    TimeProvider timeProvider
) : IQueryHandler<GetFinanceTrendQuery, Result<FinanceTrendDto>>
{
    public async ValueTask<Result<FinanceTrendDto>> Handle(
        GetFinanceTrendQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var zone = settings.TimeZone;
        var to = query.To ?? FinanceRange.Today(timeProvider, zone);
        var from = query.From ?? to.AddDays(1 - FinanceRange.DefaultDays);
        if (!FinanceRange.IsValid(from, to, FinanceRange.MaxTrendDays))
        {
            return Error.Validation(
                new Dictionary<string, string[]>
                {
                    ["from"] = [FinanceRange.InvalidMessage(FinanceRange.MaxTrendDays)],
                }
            );
        }

        var movements = await finance.ListMovementsAsync(
            FinanceRange.StartOfDayUtc(from, zone),
            FinanceRange.StartOfDayUtc(to.AddDays(1), zone),
            cancellationToken
        );
        var byDay = movements
            .GroupBy(m => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(m.At, zone).DateTime))
            .ToDictionary(g => g.Key, g => g.ToList());

        var days = new List<FinanceTrendPointDto>(to.DayNumber - from.DayNumber + 1);
        for (var d = from; d <= to; d = d.AddDays(1))
        {
            var list = byDay.GetValueOrDefault(d);
            decimal Sum(FinanceMovementKind kind) =>
                list?.Where(m => m.Kind == kind).Sum(m => m.Amount) ?? 0m;
            days.Add(
                new FinanceTrendPointDto(
                    d,
                    Sum(FinanceMovementKind.GatewayInflow),
                    Sum(FinanceMovementKind.ReleasedToTutors),
                    Sum(FinanceMovementKind.PlatformFees)
                )
            );
        }
        return new FinanceTrendDto(from, to, days);
    }
}

// ---------- Toàn vẹn ----------

/// <summary>Kiểm tra các bất biến sổ cái trên dữ liệu thật (P13).</summary>
public sealed record CheckLedgerIntegrityQuery : IQuery<Result<IntegrityReportDto>>;

public sealed class CheckLedgerIntegrityQueryHandler(
    IFinanceReadService finance,
    TimeProvider timeProvider
) : IQueryHandler<CheckLedgerIntegrityQuery, Result<IntegrityReportDto>>
{
    public async ValueTask<Result<IntegrityReportDto>> Handle(
        CheckLedgerIntegrityQuery query,
        CancellationToken cancellationToken
    ) =>
        IntegrityReport.Build(
            await finance.GetIntegrityFactsAsync(cancellationToken),
            timeProvider.GetUtcNow()
        );
}

/// <summary>Dựng báo cáo toàn vẹn (tên kiểm tra ổn định + mô tả tiếng Việt) từ dữ kiện thô.</summary>
public static class IntegrityReport
{
    public const string TotalBalanceZero = "total_balance_zero";
    public const string AccountBalancesMatchEntries = "account_balances_match_entries";
    public const string JournalsBalanced = "journals_balanced";
    public const string SucceededPaymentsHaveDeposit = "succeeded_payments_have_deposit";
    public const string NoNegativeUserAccounts = "no_negative_user_accounts";
    public const string EscrowMatchesHeldSessions = "escrow_matches_held_sessions";

    public static IntegrityReportDto Build(IntegrityFacts facts, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(facts);
        IntegrityCheckDto[] checks =
        [
            Check(
                TotalBalanceZero,
                facts.TotalBalance == 0,
                () =>
                    TutorValidation.Format(
                        Messages.IntegrityTotalBalanceNonZero,
                        TutorValidation.Vnd(facts.TotalBalance)
                    )
            ),
            Check(
                AccountBalancesMatchEntries,
                facts.MismatchedAccountCount == 0,
                () =>
                    TutorValidation.Format(
                        Messages.IntegrityAccountMismatch,
                        facts.MismatchedAccountCount,
                        string.Join(
                            "; ",
                            facts.MismatchedAccounts.Select(a =>
                                TutorValidation.Format(
                                    Messages.IntegrityAccountMismatchItem,
                                    a.AccountId,
                                    a.Type
                                )
                                + ": "
                                + TutorValidation.Format(
                                    Messages.IntegrityAccountAmounts,
                                    TutorValidation.Vnd(a.Balance),
                                    TutorValidation.Vnd(a.EntriesTotal)
                                )
                            )
                        )
                    )
            ),
            Check(
                JournalsBalanced,
                facts.UnbalancedJournalCount == 0,
                () =>
                    TutorValidation.Format(
                        Messages.IntegrityUnbalancedJournals,
                        facts.UnbalancedJournalCount,
                        string.Join(", ", facts.UnbalancedJournals)
                    )
            ),
            Check(
                SucceededPaymentsHaveDeposit,
                facts.PaymentsWithoutDepositCount == 0,
                () =>
                    TutorValidation.Format(
                        Messages.IntegrityPaymentsWithoutDeposit,
                        facts.PaymentsWithoutDepositCount,
                        string.Join(", ", facts.PaymentsWithoutDeposit)
                    )
            ),
            Check(
                NoNegativeUserAccounts,
                facts.NegativeUserAccountCount == 0,
                () =>
                    TutorValidation.Format(
                        Messages.IntegrityNegativeUserAccounts,
                        facts.NegativeUserAccountCount,
                        string.Join(", ", facts.NegativeUserAccounts)
                    )
            ),
            Check(
                EscrowMatchesHeldSessions,
                facts.EscrowBalance == facts.HeldSessionAmount,
                () =>
                    TutorValidation.Format(
                        Messages.IntegrityEscrowMismatch,
                        TutorValidation.Vnd(facts.EscrowBalance),
                        TutorValidation.Vnd(facts.HeldSessionAmount)
                    )
            ),
        ];
        return new IntegrityReportDto(checks.All(c => c.Ok), checks, now);
    }

    private static IntegrityCheckDto Check(string name, bool ok, Func<string> failureDetail) =>
        new(name, ok, ok ? Messages.IntegrityOk : failureDetail());
}
