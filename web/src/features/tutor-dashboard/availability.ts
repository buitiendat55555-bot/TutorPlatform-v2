import type { components } from '@/api/generated/schema'
import { DAY_INDEX, formatMinutes, minutesOf } from '@/features/tutors/time'

type DayOfWeek = components['schemas']['DayOfWeek']
type AvailabilitySlot = components['schemas']['AvailabilitySlotDto']

/**
 * Lịch rảnh hằng tuần dạng tập ô 30 phút (giờ Việt Nam). Khoá ô: `"<thứ 0-6>:<phút trong ngày>"`.
 * Giới hạn GD2: bước 30 phút, giờ kết thúc là `TimeOnly` nên khung muộn nhất kết thúc 23:30
 * (ô cuối bắt đầu 23:00); không chồng lấn trong ngày; tối đa 50 khung.
 */
export const STEP = 30
/** Ô cuối cùng bắt đầu 23:00 ⇒ khung kết thúc muộn nhất 23:30. */
export const LAST_CELL = 23 * 60
export const LAST_END = LAST_CELL + STEP
export const DEFAULT_FIRST_CELL = 6 * 60
export const MAX_SLOTS = 50

/** Thứ tự cột hiển thị: Thứ Hai → Chủ Nhật. */
export const WEEK_ORDER = [1, 2, 3, 4, 5, 6, 0] as const

const DAY_NAMES = Object.fromEntries(
  Object.entries(DAY_INDEX).map(([name, index]) => [index, name]),
) as Record<number, DayOfWeek>

export const cellKey = (day: number, minute: number) => `${day}:${minute}`

/** Khung lưu trên server không khớp lưới 30 phút (dữ liệu cũ/nhập qua API) và cách đã làm tròn. */
export interface AdjustedSlot {
  day: number
  original: { start: number; end: number }
  /** `null` ⇒ khung quá ngắn, sau khi làm tròn không còn ô nào. */
  rounded: { start: number; end: number } | null
}

/**
 * Khung ⇒ ô 30 phút, **làm tròn vào trong** (bắt đầu lên, kết thúc xuống, kết thúc muộn nhất
 * 23:30) để không bao giờ mở thêm giờ gia sư chưa chọn. Khung bị đổi được báo trong `adjusted`
 * để trang cảnh báo trước khi lưu (trước đây các ô lệch bước bị mất âm thầm khi lưu).
 */
export function normalizeSlots(slots: readonly AvailabilitySlot[]): {
  cells: Set<string>
  adjusted: AdjustedSlot[]
} {
  const cells = new Set<string>()
  const adjusted: AdjustedSlot[] = []
  for (const s of slots) {
    const day = DAY_INDEX[s.dayOfWeek]
    const start = minutesOf(s.startTime)
    const end = minutesOf(s.endTime)
    const roundedStart = Math.ceil(start / STEP) * STEP
    const roundedEnd = Math.min(Math.floor(end / STEP) * STEP, LAST_END)
    for (let m = roundedStart; m < roundedEnd; m += STEP) cells.add(cellKey(day, m))
    if (roundedStart !== start || roundedEnd !== end) {
      adjusted.push({
        day,
        original: { start, end },
        rounded: roundedEnd > roundedStart ? { start: roundedStart, end: roundedEnd } : null,
      })
    }
  }
  return { cells, adjusted }
}

export function slotsToCells(slots: readonly AvailabilitySlot[]): Set<string> {
  return normalizeSlots(slots).cells
}

export interface Range {
  day: number
  start: number
  end: number
}

/** Gộp ô liền kề cùng ngày thành khung; ô ngoài [00:00, 23:00] bị bỏ. */
export function cellsToRanges(cells: ReadonlySet<string>): Range[] {
  const byDay = new Map<number, number[]>()
  for (const key of cells) {
    const [d, m] = key.split(':').map(Number) as [number, number]
    if (m < 0 || m > LAST_CELL || m % STEP !== 0) continue
    byDay.set(d, [...(byDay.get(d) ?? []), m])
  }
  const ranges: Range[] = []
  for (const day of WEEK_ORDER) {
    const minutes = (byDay.get(day) ?? []).sort((a, b) => a - b)
    let current: Range | null = null
    for (const m of minutes) {
      if (current && m === current.end) current.end = m + STEP
      else {
        if (current) ranges.push(current)
        current = { day, start: m, end: m + STEP }
      }
    }
    if (current) ranges.push(current)
  }
  return ranges
}

const toTime = (minute: number) => `${formatMinutes(minute)}:00`

/** Tập ô ⇒ body `PUT /api/tutors/me/availability` (khung đã gộp, giờ dạng `HH:mm:00`). */
export function cellsToSlots(cells: ReadonlySet<string>): AvailabilitySlot[] {
  return cellsToRanges(cells).map((r) => ({
    dayOfWeek: DAY_NAMES[r.day]!,
    startTime: toTime(r.start),
    endTime: toTime(r.end),
  }))
}

/** Các dòng giờ của lưới: từ 06:00 (sớm hơn nếu đã có khung sớm hơn) tới 23:00. */
export function gridRows(cells: ReadonlySet<string>): number[] {
  let first = DEFAULT_FIRST_CELL
  for (const key of cells) {
    const m = Number(key.split(':')[1])
    if (m < first) first = m
  }
  const rows: number[] = []
  for (let m = first; m <= LAST_CELL; m += STEP) rows.push(m)
  return rows
}

/** Bật/tắt mọi ô trong hình chữ nhật giữa hai ô (kéo chọn). */
export function applyRect(
  cells: ReadonlySet<string>,
  from: { day: number; minute: number },
  to: { day: number; minute: number },
  on: boolean,
): Set<string> {
  const next = new Set(cells)
  const cols = WEEK_ORDER.slice(
    Math.min(WEEK_ORDER.indexOf(from.day as 0), WEEK_ORDER.indexOf(to.day as 0)),
    Math.max(WEEK_ORDER.indexOf(from.day as 0), WEEK_ORDER.indexOf(to.day as 0)) + 1,
  )
  const lo = Math.min(from.minute, to.minute)
  const hi = Math.max(from.minute, to.minute)
  for (const day of cols) {
    for (let m = lo; m <= hi; m += STEP) {
      if (on) next.add(cellKey(day, m))
      else next.delete(cellKey(day, m))
    }
  }
  return next
}

export function sameCells(a: ReadonlySet<string>, b: ReadonlySet<string>) {
  if (a.size !== b.size) return false
  for (const k of a) if (!b.has(k)) return false
  return true
}

export function rangeLabel(r: Pick<Range, 'start' | 'end'>) {
  return `${formatMinutes(r.start)}–${formatMinutes(r.end)}`
}
