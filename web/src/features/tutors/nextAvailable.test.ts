import { describe, expect, it } from 'vitest'

import { firstFreeSlot, nextAvailableLabel } from './nextAvailable'

// Thứ Năm 12/11/2026 10:00 giờ Việt Nam = 03:00 UTC.
const NOW = new Date('2026-11-12T03:00:00Z')

describe('nextAvailableLabel', () => {
  it('cùng ngày (giờ VN) ⇒ "Trống hôm nay HH:mm"', () => {
    expect(nextAvailableLabel('2026-11-12T12:00:00Z', NOW)).toBe('Trống hôm nay 19:00')
  })

  it('ngày mai theo giờ VN kể cả khi UTC còn cùng ngày', () => {
    // 17:30 UTC ngày 12 = 00:30 ngày 13 giờ VN.
    expect(nextAvailableLabel('2026-11-12T17:30:00Z', NOW)).toBe('Trống ngày mai 00:30')
  })

  it('xa hơn ⇒ thứ, ngày và giờ', () => {
    expect(nextAvailableLabel('2026-11-15T01:30:00Z', NOW)).toBe('Trống CN, 15/11 · 08:30')
  })

  it('null/không hợp lệ ⇒ null (ẩn, không bịa)', () => {
    expect(nextAvailableLabel(null, NOW)).toBeNull()
    expect(nextAvailableLabel(undefined, NOW)).toBeNull()
    expect(nextAvailableLabel('không-phải-ngày', NOW)).toBeNull()
  })
})

describe('firstFreeSlot', () => {
  const evenings = [{ dayOfWeek: 'Thursday' as const, startTime: '18:00:00', endTime: '21:00:00' }]

  it('lịch rảnh tối nay, không bận ⇒ 18:00 hôm nay', () => {
    expect(firstFreeSlot(evenings, [], NOW)?.toISOString()).toBe('2026-11-12T11:00:00.000Z')
  })

  it('bỏ khung bận, lấy ô bắt đầu kế tiếp đủ 60 phút', () => {
    const busy = [{ startsAt: '2026-11-12T11:00:00Z', endsAt: '2026-11-12T12:30:00Z' }]
    expect(firstFreeSlot(evenings, busy, NOW)?.toISOString()).toBe('2026-11-12T12:30:00.000Z')
  })

  it('bận hết tuần này ⇒ tuần sau', () => {
    const busy = [{ startsAt: '2026-11-12T11:00:00Z', endsAt: '2026-11-12T14:00:00Z' }]
    expect(firstFreeSlot(evenings, busy, NOW)?.toISOString()).toBe('2026-11-19T11:00:00.000Z')
  })

  it('không có lịch rảnh ⇒ null', () => {
    expect(firstFreeSlot([], [], NOW)).toBeNull()
  })
})
