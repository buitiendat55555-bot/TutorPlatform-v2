import { toVnDate } from '@/lib/format'

/** Ngày `yyyy-MM-dd` theo giờ Việt Nam (API tài chính hiểu ngày theo giờ VN, gồm cả hai đầu). */
export function vnIsoDate(value: Date | number): string {
  const p = toVnDate(value)
  return `${p.year}-${String(p.month).padStart(2, '0')}-${String(p.day).padStart(2, '0')}`
}

const DAY_MS = 86_400_000

export type RangePreset = 'd7' | 'd30' | 'month'

/** Khoảng ngày nhanh tính tới hôm nay (giờ VN). */
export function presetRange(preset: RangePreset, now: number = Date.now()) {
  const to = vnIsoDate(now)
  if (preset === 'month') return { from: `${to.slice(0, 8)}01`, to }
  const days = preset === 'd7' ? 7 : 30
  return { from: vnIsoDate(now - (days - 1) * DAY_MS), to }
}

/** Khoảng hợp lệ: đúng định dạng, from ≤ to, tối đa 366 ngày (khớp `FinanceRange` backend). */
export function isValidRange(from: string, to: string) {
  const re = /^\d{4}-\d{2}-\d{2}$/
  if (!re.test(from) || !re.test(to)) return false
  const a = Date.parse(`${from}T00:00:00Z`)
  const b = Date.parse(`${to}T00:00:00Z`)
  return a <= b && (b - a) / DAY_MS + 1 <= 366
}

/** `2026-11-08` ⇒ `08/11/2026`. */
export function displayDate(iso: string) {
  const [y, m, d] = iso.split('-')
  return `${d}/${m}/${y}`
}
