using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Withdrawals;

namespace TutorPlatform.Application.Withdrawals;

/// <summary>Yêu cầu rút của chính người gọi, mới nhất trước (số tài khoản che).</summary>
public sealed record ListMyWithdrawalsQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<WithdrawalDto>>>;

public sealed class ListMyWithdrawalsQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<ListMyWithdrawalsQuery, Result<PagedResult<WithdrawalDto>>>
{
    public async ValueTask<Result<PagedResult<WithdrawalDto>>> Handle(
        ListMyWithdrawalsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var page = await WithdrawalQueries
            .OwnRows(db.Withdrawals.Where(w => w.UserId == userId))
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        return new PagedResult<WithdrawalDto>(
            page.Items.Select(WithdrawalReader.ToDto).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

/// <summary>Danh sách yêu cầu rút cho admin, mới nhất trước, lọc trạng thái; kèm họ tên/email; số tài khoản che.</summary>
public sealed record ListAdminWithdrawalsQuery(
    WithdrawalStatus? Status = null,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<AdminWithdrawalDto>>>;

public sealed class ListAdminWithdrawalsQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<ListAdminWithdrawalsQuery, Result<PagedResult<AdminWithdrawalDto>>>
{
    public async ValueTask<Result<PagedResult<AdminWithdrawalDto>>> Handle(
        ListAdminWithdrawalsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var withdrawals = query.Status is { } status
            ? db.Withdrawals.Where(w => w.Status == status)
            : db.Withdrawals;
        var page = await WithdrawalReader
            .Rows(withdrawals, users)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        return new PagedResult<AdminWithdrawalDto>(
            page.Items.Select(WithdrawalReader.ToAdminDto).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

/// <summary>
/// Chi tiết một yêu cầu rút cho admin — nơi DUY NHẤT trả số tài khoản đầy đủ (để chuyển khoản thủ công). Không có → 404.
/// </summary>
public sealed record GetAdminWithdrawalQuery(Guid WithdrawalId)
    : IQuery<Result<AdminWithdrawalDetailDto>>;

public sealed class GetAdminWithdrawalQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<GetAdminWithdrawalQuery, Result<AdminWithdrawalDetailDto>>
{
    public async ValueTask<Result<AdminWithdrawalDetailDto>> Handle(
        GetAdminWithdrawalQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var row = await executor.FirstOrDefaultAsync(
            WithdrawalReader.Rows(db.Withdrawals.Where(w => w.Id == query.WithdrawalId), users),
            cancellationToken
        );
        return row is null
            ? WithdrawalErrors.NotFound
            : new AdminWithdrawalDetailDto(WithdrawalReader.ToAdminDto(row), row.BankAccount);
    }
}

internal static class WithdrawalQueries
{
    /// <summary>Hàng của <paramref name="withdrawals"/> (đã lọc theo chủ; không cần họ tên/email), mới nhất trước.</summary>
    public static IQueryable<WithdrawalReader.Row> OwnRows(IQueryable<Withdrawal> withdrawals) =>
        from w in withdrawals
        orderby w.CreatedAt descending, w.Id descending
        select new WithdrawalReader.Row(
            w.Id,
            w.UserId,
            string.Empty,
            string.Empty,
            w.Amount,
            w.BankName,
            w.BankAccount,
            w.AccountHolder,
            w.Status,
            w.RejectionReason,
            w.PayoutReference,
            w.ProcessedBy,
            w.CreatedAt,
            w.ProcessedAt
        );

    public static async Task<Result<WithdrawalDto>> LoadOwnAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        Guid withdrawalId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        var row = await executor.FirstOrDefaultAsync(
            OwnRows(db.Withdrawals.Where(w => w.Id == withdrawalId && w.UserId == userId)),
            cancellationToken
        );
        return row is null ? WithdrawalErrors.NotFound : WithdrawalReader.ToDto(row);
    }

    public static async Task<Result<AdminWithdrawalDto>> LoadAdminAsync(
        IAppDbContext db,
        IUserDirectory users,
        IQueryExecutor executor,
        Guid withdrawalId,
        CancellationToken cancellationToken
    )
    {
        var row = await executor.FirstOrDefaultAsync(
            WithdrawalReader.Rows(db.Withdrawals.Where(w => w.Id == withdrawalId), users),
            cancellationToken
        );
        return row is null ? WithdrawalErrors.NotFound : WithdrawalReader.ToAdminDto(row);
    }
}
