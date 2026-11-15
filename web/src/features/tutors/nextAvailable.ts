import { addDays, buildWeekGrid, MIN_LEAD_MS, vnWeekStart } from '@/features/booking/slots'
import { formatShortDay, formatTime, toVnDate, type DateInput } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { AvailabilitySlot, BusySlot } from './queries'

const t = strings.public.card
const DAY_MS = 24 * 60 * 60_000

/** Số ngày lịch (theo giờ Việt Nam) từ `now` tới `value`: 0 = hôm nay, 1 = ngày mai. */
function vnDayDiff(value: DateInput, now: DateInput): number {
  const a = toVnDate(value)
  const b = toVnDate(now)
  return Math.round(
    (Date.UTC(a.year, a.month - 1, a.day) - Date.UTC(b.year, b.month - 1, b.day)) / DAY_MS,
  )
}

/**
 * Nhãn khung giờ trống gần nhất: "Trống hôm nay 19:00", "Trống ngày mai 08:30", xa hơn
 * "Trống T5, 20/11 · 19:00". Luôn theo giờ Việt Nam; `null`/không hợp lệ ⇒ `null` (ẩn, không bịa).
 */
export function nextAvailableLabel(
  value: string | null | undefined,
  now: DateInput = Date.now(),
): string | null {
  if (!value) return null
  const at = new Date(value)
  if (Number.isNaN(at.getTime())) return null
  const diff = vnDayDiff(at, now)
  const time = formatTime(at)
  if (diff === 0) return format(t.nextFreeToday, { time })
  if (diff === 1) return format(t.nextFreeTomorrow, { time })
  return format(t.nextFreeOn, { day: formatShortDay(at), time })
}

/** Cửa sổ tìm khung trống trên trang hồ sơ (khớp backend `nextAvailableAt`: 14 ngày, 60 phút). */
export const NEXT_FREE_DAYS = 14
export const NEXT_FREE_MINUTES = 60

/**
 * Khung bắt đầu sớm nhất đặt được 60 phút trong 14 ngày tới, tính bằng đúng lưới đặt lịch
 * (`buildWeekGrid`: lịch rảnh trừ khung bận thật từ API, đặt trước ≥ 2 giờ, bước 30 phút).
 * Hồ sơ công khai chưa có `nextAvailableAt` nên trang hồ sơ dùng hàm này; không có ⇒ `null`.
 */
export function firstFreeSlot(
  availability: readonly AvailabilitySlot[],
  busy: readonly BusySlot[],
  now: Date,
): Date | null {
  if (availability.length === 0) return null
  const limit = now.getTime() + NEXT_FREE_DAYS * DAY_MS
  let week = vnWeekStart(new Date(now.getTime() + MIN_LEAD_MS))
  while (week.getTime() <= limit) {
    const grid = buildWeekGrid({
      weekStart: week,
      availability,
      busy,
      durationMinutes: NEXT_FREE_MINUTES,
      now,
    })
    for (const day of grid.days) {
      for (const minute of grid.rows) {
        const cell = day.cells.get(minute)
        if (cell?.state === 'free' && cell.startsAt.getTime() <= limit) return cell.startsAt
      }
    }
    week = addDays(week, 7)
  }
  return null
}
