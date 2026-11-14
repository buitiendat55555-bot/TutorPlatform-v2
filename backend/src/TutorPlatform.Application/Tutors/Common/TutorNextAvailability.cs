using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Domain.Bookings;

namespace TutorPlatform.Application.Tutors.Common;

/// <summary>
/// Khung giờ trống gần nhất của gia sư (<c>nextAvailableAt</c> trên thẻ tìm kiếm): lịch rảnh hằng tuần trừ buổi đang giữ
/// chỗ, tính từ "bây giờ + <see cref="BookingPolicy.MinLeadTimeHours"/>" tới <see cref="HorizonDays"/> ngày, đủ chỗ cho
/// buổi ngắn nhất (<see cref="BookingPolicy.MinDurationMinutes"/>), bắt đầu ở bội số 30 phút theo giờ địa phương.
/// </summary>
public static class TutorNextAvailability
{
    /// <summary>Chỉ nhìn tới ngần này ngày; xa hơn coi như chưa có chỗ gần (client không hiện nhãn).</summary>
    public const int HorizonDays = 14;

    private const int StepMinutes = 30;

    public readonly record struct Window(DayOfWeek Day, TimeOnly Start, TimeOnly End);

    public readonly record struct Busy(DateTimeOffset Start, DateTimeOffset End);

    /// <summary>Thuần hàm, không đụng CSDL: <paramref name="busy"/> là các khoảng đang giữ chỗ (đã loại giữ chỗ hết hạn).</summary>
    public static DateTimeOffset? Compute(
        IReadOnlyCollection<Window> windows,
        IReadOnlyCollection<Busy> busy,
        DateTimeOffset now,
        TimeZoneInfo timeZone
    )
    {
        ArgumentNullException.ThrowIfNull(windows);
        ArgumentNullException.ThrowIfNull(busy);
        ArgumentNullException.ThrowIfNull(timeZone);
        if (windows.Count == 0)
        {
            return null;
        }

        var earliest = now.AddHours(BookingPolicy.MinLeadTimeHours);
        var minLength = TimeSpan.FromMinutes(BookingPolicy.MinDurationMinutes);
        var firstDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(earliest, timeZone).DateTime);
        var ordered = busy.OrderBy(b => b.Start).ToList();

        for (var d = 0; d <= HorizonDays; d++)
        {
            var date = firstDay.AddDays(d);
            foreach (var (startTime, endTime) in Merge(windows, date.DayOfWeek))
            {
                var windowStart = At(date, startTime, timeZone);
                var windowEnd = At(date, endTime, timeZone);
                var t = RoundUp(windowStart > earliest ? windowStart : earliest, timeZone);
                while (t + minLength <= windowEnd)
                {
                    var clash = ordered.FirstOrDefault(b => b.Start < t + minLength && b.End > t);
                    if (clash == default)
                    {
                        return t;
                    }

                    t = RoundUp(clash.End, timeZone);
                }
            }
        }

        return null;
    }

    /// <summary>Gộp khung liền kề cùng ngày (08–10 + 10–12 = 08–12), giống <c>TutorProfile.IsAvailable</c>.</summary>
    private static List<(TimeOnly Start, TimeOnly End)> Merge(
        IReadOnlyCollection<Window> windows,
        DayOfWeek day
    )
    {
        var merged = new List<(TimeOnly Start, TimeOnly End)>();
        foreach (var w in windows.Where(w => w.Day == day).OrderBy(w => w.Start))
        {
            if (merged.Count > 0 && w.Start <= merged[^1].End)
            {
                var last = merged[^1];
                merged[^1] = (last.Start, w.End > last.End ? w.End : last.End);
            }
            else
            {
                merged.Add((w.Start, w.End));
            }
        }

        return merged;
    }

    private static DateTimeOffset At(DateOnly date, TimeOnly time, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(time);
        return new DateTimeOffset(local, timeZone.GetUtcOffset(local));
    }

    /// <summary>Làm tròn lên bội số 30 phút của giờ địa phương (bỏ giây lẻ).</summary>
    private static DateTimeOffset RoundUp(DateTimeOffset value, TimeZoneInfo timeZone)
    {
        var local = TimeZoneInfo.ConvertTime(value, timeZone);
        var ticksIntoStep = local.TimeOfDay.Ticks % TimeSpan.FromMinutes(StepMinutes).Ticks;
        return ticksIntoStep == 0
            ? value
            : value.AddTicks(TimeSpan.FromMinutes(StepMinutes).Ticks - ticksIntoStep);
    }
}

/// <summary>Nạp <c>nextAvailableAt</c> cho cả một danh sách gia sư bằng hai truy vấn (không N+1).</summary>
internal static class TutorNextAvailabilityLoader
{
    public static async Task<Dictionary<Guid, DateTimeOffset>> LoadAsync(
        IAppDbContext db,
        IQueryExecutor executor,
        IReadOnlyCollection<Guid> profileIds,
        DateTimeOffset now,
        BookingSettings settings,
        CancellationToken cancellationToken
    )
    {
        if (profileIds.Count == 0)
        {
            return [];
        }

        var ids = profileIds.ToList();
        var horizonEnd = now.AddDays(TutorNextAvailability.HorizonDays + 2);
        var windows = await executor.ToListAsync(
            db.TutorAvailabilities.Where(a => ids.Contains(a.TutorProfileId))
                .Select(a => new
                {
                    a.TutorProfileId,
                    a.DayOfWeek,
                    a.StartTime,
                    a.EndTime,
                }),
            cancellationToken
        );
        if (windows.Count == 0)
        {
            return [];
        }

        // Buổi đang giữ chỗ trong tầm nhìn; giữ chỗ quá hạn mà job chưa kịp nhả thì bỏ (cùng công thức Booking.IsExpiredAt).
        var held = await executor.ToListAsync(
            from s in db.BookingSessions
            where
                ids.Contains(s.TutorProfileId)
                && s.Status == SessionStatus.Scheduled
                && s.EndsAt > now
                && s.StartsAt < horizonEnd
            join b in db.Bookings on s.BookingId equals b.Id
            where
                b.Status == BookingStatus.AwaitingPayment
                || b.Status == BookingStatus.Pending
                || b.Status == BookingStatus.Confirmed
            select new
            {
                s.TutorProfileId,
                s.StartsAt,
                s.EndsAt,
                b.Status,
                b.CreatedAt,
                b.PaidAt,
                FirstStartsAt = db
                    .BookingSessions.Where(x => x.BookingId == b.Id)
                    .Min(x => x.StartsAt),
            },
            cancellationToken
        );

        var busyByTutor = held.Where(h =>
                !Booking.IsHoldExpired(
                    h.Status,
                    h.CreatedAt,
                    h.PaidAt,
                    h.FirstStartsAt,
                    now,
                    settings.Policy
                )
            )
            .ToLookup(
                h => h.TutorProfileId,
                h => new TutorNextAvailability.Busy(h.StartsAt, h.EndsAt)
            );
        var windowsByTutor = windows.ToLookup(
            w => w.TutorProfileId,
            w => new TutorNextAvailability.Window(w.DayOfWeek, w.StartTime, w.EndTime)
        );

        var result = new Dictionary<Guid, DateTimeOffset>();
        foreach (var id in ids.Distinct())
        {
            var next = TutorNextAvailability.Compute(
                windowsByTutor[id].ToList(),
                busyByTutor[id].ToList(),
                now,
                settings.TimeZone
            );
            if (next is { } value)
            {
                result[id] = value;
            }
        }

        return result;
    }
}
