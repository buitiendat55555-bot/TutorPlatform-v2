import { formatShortDay, formatTime, toVnDate, type DateInput } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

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
