using Microsoft.Extensions.Configuration;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Dựng <see cref="BookingSettings"/> từ mục cấu hình <c>Booking</c>.</summary>
internal static class BookingSettingsFactory
{
    public const string FreeCancellationHoursKey = "Booking:FreeCancellationHours";

    public static BookingSettings Create(IConfiguration configuration)
    {
        var hours = configuration.GetValue(
            FreeCancellationHoursKey,
            BookingPolicy.DefaultFreeCancellationHours
        );
        if (hours < 0)
        {
            throw new InvalidOperationException(
                $"Cấu hình '{FreeCancellationHoursKey}' phải ≥ 0 (đang là {hours})."
            );
        }

        return BookingSettings.CreateDefault(hours);
    }
}
