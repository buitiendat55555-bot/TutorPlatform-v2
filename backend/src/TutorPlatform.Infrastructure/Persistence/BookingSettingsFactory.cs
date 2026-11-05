using Microsoft.Extensions.Configuration;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Infrastructure.Persistence;

/// <summary>Dựng <see cref="BookingSettings"/> từ mục cấu hình <c>Booking</c> và <c>Payments</c> (hạn thanh toán, cửa sổ khiếu nại).</summary>
internal static class BookingSettingsFactory
{
    public const string FreeCancellationHoursKey = "Booking:FreeCancellationHours";
    public const string PendingTtlHoursKey = "Booking:PendingTtlHours";
    public const string MaxPendingPerStudentKey = "Booking:MaxPendingPerStudent";
    public const string MaxPendingPerTutorKey = "Booking:MaxPendingPerTutor";
    public const string PaymentTimeoutMinutesKey = "Payments:PaymentTimeoutMinutes";
    public const string DisputeWindowHoursKey = "Payments:DisputeWindowHours";
    public const string AutoCompleteAfterHoursKey = "Payments:AutoCompleteAfterHours";

    public static BookingSettings Create(IConfiguration configuration) =>
        BookingSettings.CreateDefault(
            new BookingPolicy
            {
                FreeCancellationHours = Read(
                    configuration,
                    FreeCancellationHoursKey,
                    BookingPolicy.DefaultFreeCancellationHours,
                    min: 0
                ),
                PendingTtlHours = Read(
                    configuration,
                    PendingTtlHoursKey,
                    BookingPolicy.DefaultPendingTtlHours,
                    min: 1
                ),
                MaxPendingPerStudent = Read(
                    configuration,
                    MaxPendingPerStudentKey,
                    BookingPolicy.DefaultMaxPendingPerStudent,
                    min: 1
                ),
                MaxPendingPerTutor = Read(
                    configuration,
                    MaxPendingPerTutorKey,
                    BookingPolicy.DefaultMaxPendingPerTutor,
                    min: 1
                ),
                PaymentTimeoutMinutes = Read(
                    configuration,
                    PaymentTimeoutMinutesKey,
                    BookingPolicy.DefaultPaymentTimeoutMinutes,
                    min: 1
                ),
                DisputeWindowHours = Read(
                    configuration,
                    DisputeWindowHoursKey,
                    BookingPolicy.DefaultDisputeWindowHours,
                    min: 0
                ),
                AutoCompleteAfterHours = Read(
                    configuration,
                    AutoCompleteAfterHoursKey,
                    BookingPolicy.DefaultAutoCompleteAfterHours,
                    min: 1
                ),
            }
        );

    private static int Read(IConfiguration configuration, string key, int fallback, int min)
    {
        var value = configuration.GetValue(key, fallback);
        if (value < min)
        {
            throw new InvalidOperationException(
                $"Cấu hình '{key}' phải ≥ {min} (đang là {value})."
            );
        }

        return value;
    }
}
