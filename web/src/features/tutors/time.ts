import type { components } from '@/api/generated/schema'

type DayOfWeek = components['schemas']['DayOfWeek']

/** `DayOfWeek` của .NET ⇒ chỉ số 0 = Chủ Nhật (khớp `Date#getUTCDay` / `toVnDate().weekday`). */
export const DAY_INDEX: Record<DayOfWeek, number> = {
  Sunday: 0,
  Monday: 1,
  Tuesday: 2,
  Wednesday: 3,
  Thursday: 4,
  Friday: 5,
  Saturday: 6,
}

/** `"18:30:00"` (TimeOnly của API, giờ Việt Nam) ⇒ số phút trong ngày (1110). */
export function minutesOf(time: string): number {
  const [h = '0', m = '0'] = time.split(':')
  return Number(h) * 60 + Number(m)
}

/** 1110 ⇒ `"18:30"`; 1440 ⇒ `"24:00"`. */
export function formatMinutes(total: number): string {
  const h = Math.floor(total / 60)
  const m = total % 60
  return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`
}
