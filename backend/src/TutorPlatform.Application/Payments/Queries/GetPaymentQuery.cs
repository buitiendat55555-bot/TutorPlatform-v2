using Mediator;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Payments.Common;
using TutorPlatform.Domain.Bookings;
using TutorPlatform.Domain.Ledger;
using TutorPlatform.Domain.Payments;

namespace TutorPlatform.Application.Payments.Queries;

/// <summary>Trạng thái giao dịch theo mã (sau khi cổng redirect về).</summary>
public sealed record GetPaymentQuery(string TxnRef) : IQuery<Result<PaymentDto>>;

/// <summary>Chỉ chủ giao dịch xem được; mã lạ hoặc của người khác → 404 <c>payment.not_found</c> (chống IDOR).</summary>
public sealed class GetPaymentQueryHandler(
    IAppDbContext db,
    IQueryExecutor executor,
    ICurrentUser currentUser
) : IQueryHandler<GetPaymentQuery, Result<PaymentDto>>
{
    public async ValueTask<Result<PaymentDto>> Handle(
        GetPaymentQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        var dto = await executor.FirstOrDefaultAsync(
            db.Payments.Where(p => p.TxnRef == query.TxnRef && p.UserId == userId)
                .Select(p => new PaymentDto(
                    p.TxnRef,
                    p.BookingId,
                    p.Amount,
                    p.Provider,
                    p.Status,
                    p.ResponseCode,
                    p.CreatedAt,
                    p.ExpiresAt,
                    p.ProcessedAt,
                    p.Status != PaymentStatus.Succeeded ? null
                        : db.Journals.Any(j =>
                            j.PaymentId == p.Id && j.Type == JournalType.DepositToWallet
                        )
                            ? PaymentOutcome.CreditedToWallet
                        : PaymentOutcome.BookingPaid,
                    db.Bookings.Where(b => b.Id == p.BookingId)
                        .Select(b => (BookingStatus?)b.Status)
                        .FirstOrDefault(),
                    db.Bookings.Where(b => b.Id == p.BookingId)
                        .Select(b => (Guid?)b.TutorProfileId)
                        .FirstOrDefault(),
                    db.Bookings.Where(b => b.Id == p.BookingId)
                        .Select(b => b.DiscountAmount)
                        .FirstOrDefault(),
                    db.Bookings.Where(b => b.Id == p.BookingId)
                        .Select(b => b.CouponCode)
                        .FirstOrDefault()
                )),
            cancellationToken
        );
        return dto is null ? PaymentErrors.NotFound : dto;
    }
}
