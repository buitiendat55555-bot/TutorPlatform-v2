using FluentValidation;
using Mediator;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Paging;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Coupons;

namespace TutorPlatform.Application.Coupons;

// ---------- Danh sách ----------

/// <summary>Danh sách mã cho admin, mới nhất trước; tìm theo mã, lọc bật/tắt.</summary>
public sealed record ListCouponsQuery(
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize,
    string? Search = null,
    bool? IsActive = null
) : IQuery<Result<PagedResult<CouponDto>>>;

public sealed class ListCouponsQueryHandler(IAppDbContext db, IQueryExecutor executor)
    : IQueryHandler<ListCouponsQuery, Result<PagedResult<CouponDto>>>
{
    public async ValueTask<Result<PagedResult<CouponDto>>> Handle(
        ListCouponsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var coupons = db.Coupons;
        if (Coupon.NormalizeCode(query.Search) is { Length: > 0 } search)
        {
            coupons = coupons.Where(c => c.Code.Contains(search));
        }

        if (query.IsActive is { } active)
        {
            coupons = coupons.Where(c => c.IsActive == active);
        }

        var page = await coupons
            .OrderByDescending(c => c.CreatedAt)
            .ThenByDescending(c => c.Id)
            .ToPagedResultAsync(
                new PageRequest(query.Page, query.PageSize),
                executor,
                cancellationToken
            );
        return new PagedResult<CouponDto>(
            page.Items.Select(CouponMapping.ToDto).ToList(),
            page.Page,
            page.PageSize,
            page.TotalCount
        );
    }
}

// ---------- Tạo ----------

public sealed record CreateCouponCommand(CouponRequest Body) : ICommand<Result<CouponDto>>;

public sealed class CouponRequestValidator : AbstractValidator<CouponRequest>
{
    public CouponRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage(Messages.CouponCodeRequired);
        RuleFor(x => x.Kind).IsInEnum().WithMessage(Messages.CouponKindInvalid);
    }
}

public sealed class CreateCouponCommandValidator : AbstractValidator<CreateCouponCommand>
{
    public CreateCouponCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new CouponRequestValidator());
}

public sealed class CreateCouponCommandHandler(IAppDbContext db, IQueryExecutor executor)
    : ICommandHandler<CreateCouponCommand, Result<CouponDto>>
{
    public async ValueTask<Result<CouponDto>> Handle(
        CreateCouponCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        var body = command.Body;
        Coupon coupon;
        try
        {
            coupon = Coupon.Create(
                body.Code,
                body.Kind,
                body.Value,
                body.ValidFrom,
                body.ValidUntil,
                body.MaxDiscount,
                body.MinOrderAmount,
                body.MaxRedemptions,
                body.PerUserLimit ?? 1,
                body.IsActive ?? true
            );
        }
        catch (DomainException ex)
        {
            return CouponErrors.FromDomain(ex);
        }

        if (
            await executor.AnyAsync(db.Coupons.Where(c => c.Code == coupon.Code), cancellationToken)
        )
        {
            return CouponErrors.CodeTaken;
        }

        db.Add(coupon);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (UniqueConstraintViolationException)
        {
            return CouponErrors.CodeTaken;
        }

        return CouponMapping.ToDto(coupon);
    }
}

// ---------- Sửa ----------

/// <summary>
/// Thay các trường của mã. Mã đã có lượt dùng (kể cả lượt đã trả lại) không đổi được Code/Kind/Value/MaxDiscount
/// (409 <c>coupon.immutable_after_use</c>); hạn, giới hạn, bật/tắt đổi tự do (tổng lượt không thấp hơn số lượt đang giữ).
/// </summary>
public sealed record UpdateCouponCommand(Guid Id, CouponRequest Body) : ICommand<Result<CouponDto>>;

public sealed class UpdateCouponCommandValidator : AbstractValidator<UpdateCouponCommand>
{
    public UpdateCouponCommandValidator() =>
        RuleFor(x => x.Body).NotNull().SetValidator(new CouponRequestValidator());
}

public sealed class UpdateCouponCommandHandler(
    ICouponRepository coupons,
    IAppDbContext db,
    IQueryExecutor executor,
    IUnitOfWork unitOfWork
) : ICommandHandler<UpdateCouponCommand, Result<CouponDto>>
{
    public async ValueTask<Result<CouponDto>> Handle(
        UpdateCouponCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(
                ct => UpdateAsync(command, ct),
                cancellationToken
            );
        }
        catch (UniqueConstraintViolationException)
        {
            return CouponErrors.CodeTaken;
        }
        catch (ConcurrencyConflictException)
        {
            return CouponErrors.ConcurrencyConflict;
        }
    }

    private async Task<Result<CouponDto>> UpdateAsync(
        UpdateCouponCommand command,
        CancellationToken cancellationToken
    )
    {
        var coupon = await coupons.GetByIdForUpdateAsync(command.Id, cancellationToken);
        if (coupon is null)
        {
            return CouponErrors.NotFound;
        }

        var body = command.Body;
        var everRedeemed = await executor.AnyAsync(
            db.CouponRedemptions.Where(r => r.CouponId == coupon.Id),
            cancellationToken
        );
        try
        {
            coupon.ChangeDiscount(body.Code, body.Kind, body.Value, body.MaxDiscount, everRedeemed);
            coupon.ChangeTerms(
                body.ValidFrom,
                body.ValidUntil,
                body.MinOrderAmount,
                body.MaxRedemptions,
                body.PerUserLimit ?? 1
            );
            coupon.SetActive(body.IsActive ?? coupon.IsActive);
        }
        catch (DomainException ex)
        {
            return CouponErrors.FromDomain(ex);
        }

        await db.SaveChangesAsync(cancellationToken);
        return CouponMapping.ToDto(coupon);
    }
}

// ---------- Lượt dùng ----------

/// <summary>Các lượt dùng của một mã (admin), mới nhất trước.</summary>
public sealed record ListCouponRedemptionsQuery(
    Guid CouponId,
    int Page = 1,
    int PageSize = PageRequest.DefaultPageSize
) : IQuery<Result<PagedResult<CouponRedemptionDto>>>;

public sealed class ListCouponRedemptionsQueryHandler(
    IAppDbContext db,
    IUserDirectory users,
    IQueryExecutor executor
) : IQueryHandler<ListCouponRedemptionsQuery, Result<PagedResult<CouponRedemptionDto>>>
{
    public async ValueTask<Result<PagedResult<CouponRedemptionDto>>> Handle(
        ListCouponRedemptionsQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (
            !await executor.AnyAsync(
                db.Coupons.Where(c => c.Id == query.CouponId),
                cancellationToken
            )
        )
        {
            return CouponErrors.NotFound;
        }

        var rows =
            from r in db.CouponRedemptions
            join u in users.Users on r.UserId equals u.Id
            where r.CouponId == query.CouponId
            orderby r.CreatedAt descending, r.Id descending
            select new CouponRedemptionDto(
                r.Id,
                r.UserId,
                u.FullName,
                r.BookingId,
                r.DiscountAmount,
                r.CreatedAt,
                r.ReleasedAt
            );
        return await rows.ToPagedResultAsync(
            new PageRequest(query.Page, query.PageSize),
            executor,
            cancellationToken
        );
    }
}
