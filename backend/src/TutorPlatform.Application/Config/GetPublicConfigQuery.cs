using Mediator;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Classroom;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Config;

/// <summary>
/// Hằng chính sách công khai (không bí mật) để web/mobile hiển thị đúng thay vì nhân bản cứng (M2): giữ chỗ chờ thanh
/// toán, cửa sổ huỷ miễn phí, cửa sổ khiếu nại, cửa sổ vào lớp và múi giờ. Mốc tuyệt đối theo từng lịch nằm ở
/// <c>paymentExpiresAt</c>/<c>cancellableUntil</c> của DTO lịch đặt.
/// </summary>
public sealed record GetPublicConfigQuery : IQuery<Result<PublicConfigDto>>;

public sealed record PublicConfigDto(
    int PaymentTimeoutMinutes,
    int FreeCancellationHours,
    int DisputeWindowHours,
    int ClassroomJoinBeforeMinutes,
    int ClassroomJoinAfterMinutes,
    string TimeZone
);

public sealed class GetPublicConfigQueryHandler(
    BookingSettings booking,
    ClassroomSettings classroom
) : IQueryHandler<GetPublicConfigQuery, Result<PublicConfigDto>>
{
    public ValueTask<Result<PublicConfigDto>> Handle(
        GetPublicConfigQuery query,
        CancellationToken cancellationToken
    ) =>
        ValueTask.FromResult<Result<PublicConfigDto>>(
            new PublicConfigDto(
                booking.Policy.PaymentTimeoutMinutes,
                booking.Policy.FreeCancellationHours,
                booking.Policy.DisputeWindowHours,
                (int)classroom.JoinBefore.TotalMinutes,
                (int)classroom.JoinAfter.TotalMinutes,
                BookingPolicy.TimeZoneId
            )
        );
}
