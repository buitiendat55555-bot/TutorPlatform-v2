import { DAY_INDEX, minutesOf } from '@/features/tutors/time'
import { fromVnLocal, toVnDate } from '@/lib/format'

import type { components } from '@/api/generated/schema'

type AvailabilitySlot = components['schemas']['AvailabilitySlotDto']
type BusySlot = components['schemas']['BusySlotDto']

/**
 * Lưới tuần đặt lịch (thiết kế §4.4). Lịch rảnh của gia sư lưu theo **giờ Việt Nam** (thứ +
 * giờ trong ngày), còn khung bận và `startsAt` gửi API là **UTC**. Mọi phép tính ngày ở đây đi qua
 * `fromVnLocal`/`toVnDate` (UTC+7 cố định, không giờ mùa hè) nên không phụ thuộc múi giờ máy.
 * Quy tắc khớp backend (`BookingPolicy`): bước 30 phút, thời lượng 60–180 phút, cả buổi nằm trọn
 * trong một khung rảnh của đúng ngày đó. Mốc đặt trước tối thiểu/tối đa **không** là hằng ở client:
 * lấy từ `GET /api/config` (`minLeadTimeHours`, `maxAdvanceDays`) qua {@link BookingWindow}.
 */
export const STEP_MINUTES = 30
export const DURATIONS = [60, 90, 120, 150, 180] as const
export const MAX_WEEKS = 12

const DAY_MS = 24 * 60 * 60_000
const WEEK_MS = 7 * DAY_MS

export type CellState = 'free' | 'busy' | 'locked'

export interface SlotCell {
  /** Thời điểm thật (UTC) của ô — gửi API bằng `toISOString()`. */
  startsAt: Date
  /** Phút trong ngày theo giờ Việt Nam. */
  minute: number
  state: CellState
}

export interface DayColumn {
  /** 00:00 giờ Việt Nam của ngày. */
  date: Date
  weekday: number
  /** Ô theo phút trong ngày; không có khoá ⇒ ngoài lịch rảnh (không vẽ ô). */
  cells: Map<number, SlotCell>
  /** Có ít nhất một ô chọn được. */
  hasFree: boolean
}

export interface WeekGrid {
  days: DayColumn[]
  /** Các dòng giờ (phút trong ngày) có ít nhất một khung rảnh trong tuần, tăng dần. */
  rows: number[]
}

interface Range {
  start: number
  end: number
}

/** 00:00 thứ Hai (giờ Việt Nam) của tuần chứa `date`. */
export function vnWeekStart(date: Date): Date {
  const p = toVnDate(date)
  const offset = (p.weekday + 6) % 7
  return fromVnLocal(p.year, p.month, p.day - offset)
}

export function addDays(date: Date, days: number): Date {
  return new Date(date.getTime() + days * DAY_MS)
}

/** Các buổi của lịch lặp hằng tuần (cùng giờ Việt Nam mỗi tuần). */
export function sessionStarts(first: Date, weeks: number): Date[] {
  return Array.from({ length: weeks }, (_, i) => new Date(first.getTime() + i * WEEK_MS))
}

/** Tiền một buổi = round(học phí/giờ × phút / 60), làm tròn như backend (D4). */
export function sessionAmount(hourlyRate: number, durationMinutes: number): number {
  return Math.round((hourlyRate * durationMinutes) / 60)
}

function rangesByWeekday(availability: readonly AvailabilitySlot[]): Map<number, Range[]> {
  const map = new Map<number, Range[]>()
  for (const s of availability) {
    const day = DAY_INDEX[s.dayOfWeek]
    const list = map.get(day) ?? []
    list.push({ start: minutesOf(s.startTime), end: minutesOf(s.endTime) })
    map.set(day, list)
  }
  return map
}

/** Cửa sổ đặt lịch tính từ "bây giờ" (ms), lấy từ `Policy` của `/api/config`. */
export interface BookingWindow {
  minLeadMs: number
  maxAdvanceMs: number
}

export interface WeekGridInput {
  weekStart: Date
  window: BookingWindow
  availability: readonly AvailabilitySlot[]
  busy: readonly BusySlot[]
  durationMinutes: number
  now: Date
}

export function buildWeekGrid({
  weekStart,
  window,
  availability,
  busy,
  durationMinutes,
  now,
}: WeekGridInput): WeekGrid {
  const ranges = rangesByWeekday(availability)
  const busyMs = busy.map((b) => ({
    start: new Date(b.startsAt).getTime(),
    end: new Date(b.endsAt).getTime(),
  }))
  const overlapsBusy = (start: number, end: number) =>
    busyMs.some((b) => b.start < end && b.end > start)
  const earliest = now.getTime() + window.minLeadMs
  const latest = now.getTime() + window.maxAdvanceMs
  const durationMs = durationMinutes * 60_000

  const rowSet = new Set<number>()
  for (const list of ranges.values()) {
    for (const r of list) {
      for (let m = r.start; m + STEP_MINUTES <= r.end; m += STEP_MINUTES) rowSet.add(m)
    }
  }
  const rows = [...rowSet].sort((a, b) => a - b)

  const days: DayColumn[] = []
  for (let i = 0; i < 7; i++) {
    const date = addDays(weekStart, i)
    const weekday = toVnDate(date).weekday
    const dayRanges = ranges.get(weekday) ?? []
    const cells = new Map<number, SlotCell>()
    let hasFree = false
    for (const minute of rows) {
      if (!dayRanges.some((r) => r.start <= minute && minute + STEP_MINUTES <= r.end)) continue
      const start = date.getTime() + minute * 60_000
      let state: CellState
      if (overlapsBusy(start, start + STEP_MINUTES * 60_000)) state = 'busy'
      else {
        const fits = dayRanges.some((r) => r.start <= minute && minute + durationMinutes <= r.end)
        const startable =
          fits && start >= earliest && start <= latest && !overlapsBusy(start, start + durationMs)
        state = startable ? 'free' : 'locked'
      }
      if (state === 'free') hasFree = true
      cells.set(minute, { startsAt: new Date(start), minute, state })
    }
    days.push({ date, weekday, cells, hasFree })
  }
  return { days, rows }
}

/** Ô có thuộc khối đã chọn [start, start + thời lượng) không. */
export function isInSelection(
  cell: SlotCell,
  selected: Date | null,
  durationMinutes: number,
): boolean {
  if (!selected) return false
  const t = cell.startsAt.getTime()
  const s = selected.getTime()
  return t >= s && t < s + durationMinutes * 60_000
}

/** Tuần đầu tiên được phép xem: tuần chứa thời điểm sớm nhất đặt được (now + minLead). */
export function firstBookableWeek(now: Date, window: BookingWindow): Date {
  return vnWeekStart(new Date(now.getTime() + window.minLeadMs))
}

/** Tuần cuối được phép xem: tuần chứa thời điểm muộn nhất đặt được (now + maxAdvance). */
export function lastBookableWeek(now: Date, window: BookingWindow): Date {
  return vnWeekStart(new Date(now.getTime() + window.maxAdvanceMs))
}
