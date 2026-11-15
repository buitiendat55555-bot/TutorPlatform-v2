import { describe, expect, it } from 'vitest'

import {
  buildWeekGrid,
  firstBookableWeek,
  isInSelection,
  lastBookableWeek,
  sessionAmount,
  sessionStarts,
  vnWeekStart,
} from './slots'

// Thứ Bảy 07/11/2026 10:00 giờ VN (= 03:00Z) — "bây giờ" cố định cho mọi test.
const NOW = new Date('2026-11-07T03:00:00Z')
const MONDAY_9_11 = new Date('2026-11-08T17:00:00Z') // 00:00 thứ Hai 09/11 giờ VN
const HOUR = 60 * 60_000
const DAY = 24 * HOUR
/** Cửa sổ mặc định của backend (`/api/config`: 2 giờ, 60 ngày). */
const WINDOW = { minLeadMs: 2 * HOUR, maxAdvanceMs: 60 * DAY }

const eveningWed = [{ dayOfWeek: 'Wednesday', startTime: '18:00:00', endTime: '21:00:00' }] as const

describe('vnWeekStart', () => {
  it('là 00:00 thứ Hai giờ VN, kể cả khi giờ UTC còn ở Chủ Nhật', () => {
    // 01:00 thứ Hai 09/11 giờ VN = 18:00Z Chủ Nhật 08/11.
    expect(vnWeekStart(new Date('2026-11-08T18:00:00Z')).toISOString()).toBe(
      '2026-11-08T17:00:00.000Z',
    )
    // 23:30 Chủ Nhật 15/11 giờ VN vẫn thuộc tuần 09/11.
    expect(vnWeekStart(new Date('2026-11-15T16:30:00Z')).toISOString()).toBe(
      MONDAY_9_11.toISOString(),
    )
  })
})

describe('buildWeekGrid — lệch giờ VN/UTC', () => {
  it('ô 19:00 thứ Tư 11/11 (giờ VN) có startsAt = 12:00Z', () => {
    const grid = buildWeekGrid({
      window: WINDOW,
      weekStart: MONDAY_9_11,
      availability: eveningWed,
      busy: [],
      durationMinutes: 90,
      now: NOW,
    })
    expect(grid.rows).toEqual([1080, 1110, 1140, 1170, 1200, 1230])
    const wed = grid.days[2]!
    expect(wed.weekday).toBe(3)
    const cell = wed.cells.get(19 * 60)!
    expect(cell.startsAt.toISOString()).toBe('2026-11-11T12:00:00.000Z')
    expect(cell.state).toBe('free')
    // Ngày khác không có ô (ngoài lịch rảnh).
    expect(grid.days[0]!.cells.size).toBe(0)
  })

  it('lịch rảnh sáng sớm thứ Hai (06:00 VN) rơi vào Chủ Nhật theo UTC nhưng vẫn ở cột thứ Hai', () => {
    const grid = buildWeekGrid({
      window: WINDOW,
      weekStart: MONDAY_9_11,
      availability: [{ dayOfWeek: 'Monday', startTime: '06:00:00', endTime: '08:00:00' }],
      busy: [],
      durationMinutes: 60,
      now: NOW,
    })
    const mon = grid.days[0]!
    expect(mon.weekday).toBe(1)
    expect(mon.cells.get(6 * 60)!.startsAt.toISOString()).toBe('2026-11-08T23:00:00.000Z')
    expect(grid.days[6]!.cells.size).toBe(0) // Chủ Nhật trống
  })

  it('khung bận (UTC) khoá đúng ô giờ VN và mọi giờ bắt đầu chồng lên nó', () => {
    const grid = buildWeekGrid({
      window: WINDOW,
      weekStart: MONDAY_9_11,
      availability: eveningWed,
      // 19:00–20:00 thứ Tư giờ VN
      busy: [{ startsAt: '2026-11-11T12:00:00Z', endsAt: '2026-11-11T13:00:00Z' }],
      durationMinutes: 60,
      now: NOW,
    })
    const wed = grid.days[2]!
    const state = (h: number, m = 0) => wed.cells.get(h * 60 + m)!.state
    expect(state(18)).toBe('free') // 18:00–19:00 vừa khít
    expect(state(18, 30)).toBe('locked') // 18:30–19:30 chồng khung bận
    expect(state(19)).toBe('busy')
    expect(state(19, 30)).toBe('busy')
    expect(state(20)).toBe('free') // 20:00–21:00
    expect(state(20, 30)).toBe('locked') // không đủ 60 phút trước 21:00
  })

  it('khoá giờ trong quá khứ và chưa đủ 2 giờ báo trước', () => {
    // 17:30 thứ Tư 11/11 giờ VN
    const now = new Date('2026-11-11T10:30:00Z')
    const grid = buildWeekGrid({
      window: WINDOW,
      weekStart: MONDAY_9_11,
      availability: eveningWed,
      busy: [],
      durationMinutes: 60,
      now,
    })
    const wed = grid.days[2]!
    expect(wed.cells.get(18 * 60)!.state).toBe('locked')
    expect(wed.cells.get(19 * 60)!.state).toBe('locked')
    expect(wed.cells.get(19 * 60 + 30)!.state).toBe('free') // đúng 2 giờ sau
  })

  it('không cho đặt quá 60 ngày', () => {
    const far = vnWeekStart(new Date(NOW.getTime() + 63 * 86_400_000))
    const grid = buildWeekGrid({
      window: WINDOW,
      weekStart: far,
      availability: eveningWed,
      busy: [],
      durationMinutes: 60,
      now: NOW,
    })
    expect(grid.days.every((d) => !d.hasFree)).toBe(true)
  })

  it('mốc theo cửa sổ truyền vào (config), không theo hằng: đặt trước 24 giờ, tối đa 7 ngày', () => {
    // 17:30 thứ Ba 10/11 giờ VN ⇒ sớm nhất 17:30 thứ Tư 11/11, muộn nhất 17:30 thứ Ba 17/11.
    const now = new Date('2026-11-10T10:30:00Z')
    const window = { minLeadMs: 24 * HOUR, maxAdvanceMs: 7 * DAY }
    const wed = buildWeekGrid({
      weekStart: MONDAY_9_11,
      window,
      availability: eveningWed,
      busy: [],
      durationMinutes: 60,
      now,
    }).days[2]!
    expect(wed.cells.get(18 * 60)!.state).toBe('free') // 18:00 thứ Tư ≥ now + 24 giờ (17:30)
    const tight = buildWeekGrid({
      weekStart: MONDAY_9_11,
      window: { minLeadMs: 26 * HOUR, maxAdvanceMs: 7 * DAY },
      availability: eveningWed,
      busy: [],
      durationMinutes: 60,
      now,
    }).days[2]!
    expect(tight.cells.get(19 * 60)!.state).toBe('locked') // 19:00 < now + 26 giờ (19:30)
    expect(tight.cells.get(19 * 60 + 30)!.state).toBe('free')
    // Thứ Tư tuần sau (18/11) vượt 7 ngày ⇒ khoá cả ngày.
    const nextWeek = buildWeekGrid({
      weekStart: new Date(MONDAY_9_11.getTime() + 7 * DAY),
      window,
      availability: eveningWed,
      busy: [],
      durationMinutes: 60,
      now,
    })
    expect(nextWeek.days.every((d) => !d.hasFree)).toBe(true)
    expect(lastBookableWeek(now, window).toISOString()).toBe(
      new Date(MONDAY_9_11.getTime() + 7 * DAY).toISOString(),
    )
    // Cửa sổ 60 ngày ⇒ 09/01/2027 ⇒ tuần bắt đầu 00:00 thứ Hai 04/01/2027 giờ VN.
    expect(lastBookableWeek(now, WINDOW).toISOString()).toBe('2027-01-03T17:00:00.000Z')
  })
})

describe('tiện ích', () => {
  it('khối chọn phủ đúng các ô 30 phút', () => {
    const start = new Date('2026-11-11T12:00:00Z')
    const cell = (iso: string) => ({ startsAt: new Date(iso), minute: 0, state: 'free' as const })
    expect(isInSelection(cell('2026-11-11T13:00:00Z'), start, 90)).toBe(true)
    expect(isInSelection(cell('2026-11-11T13:30:00Z'), start, 90)).toBe(false)
  })

  it('lặp hằng tuần giữ nguyên giờ VN', () => {
    const starts = sessionStarts(new Date('2026-11-11T12:00:00Z'), 3).map((d) => d.toISOString())
    expect(starts).toEqual([
      '2026-11-11T12:00:00.000Z',
      '2026-11-18T12:00:00.000Z',
      '2026-11-25T12:00:00.000Z',
    ])
  })

  it('tiền buổi làm tròn như backend', () => {
    expect(sessionAmount(250000, 90)).toBe(375000)
    expect(sessionAmount(333333, 90)).toBe(500000) // 499999,5 ⇒ 500000
  })

  it('tuần đầu tiên tính theo now + 2 giờ', () => {
    // 23:00 Chủ Nhật 08/11 giờ VN ⇒ +2 giờ là thứ Hai 09/11
    expect(firstBookableWeek(new Date('2026-11-08T16:00:00Z'), WINDOW).toISOString()).toBe(
      MONDAY_9_11.toISOString(),
    )
  })
})
