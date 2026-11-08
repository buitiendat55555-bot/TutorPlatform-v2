import { describe, expect, it } from 'vitest'

import {
  formatDate,
  formatDateTime,
  formatLongDate,
  formatRelative,
  formatShortDay,
  formatTime,
  formatVnd,
  fromVnLocal,
  toMoney,
  toVnDate,
} from '@/lib/format'

/** Intl dùng khoảng trắng không ngắt (U+00A0) trước ₫; chuẩn hoá để so sánh dễ đọc. */
const NBSP = String.fromCharCode(0xa0)
const plain = (s: string) => s.split(NBSP).join(' ')

describe('formatVnd', () => {
  it('định dạng VND kiểu vi-VN, dấu chấm ngăn cách, không phần lẻ', () => {
    expect(plain(formatVnd(1_250_000))).toBe('1.250.000 ₫')
    expect(plain(formatVnd('375000'))).toBe('375.000 ₫')
    expect(plain(formatVnd(0))).toBe('0 ₫')
  })

  it('giá trị không hợp lệ hiển thị gạch ngang', () => {
    expect(formatVnd(null)).toBe('—')
    expect(formatVnd('abc')).toBe('—')
  })
})

describe('toMoney', () => {
  it('nhận cả số và chuỗi từ API, làm tròn về VND nguyên', () => {
    expect(toMoney(250000)).toBe(250000)
    expect(toMoney('250000')).toBe(250000)
    expect(toMoney('1250000.00')).toBe(1250000)
    expect(toMoney('-375000')).toBe(-375000)
  })

  it('chuỗi rỗng/không phải số ⇒ NaN', () => {
    expect(toMoney('')).toBeNaN()
    expect(toMoney('12a')).toBeNaN()
    expect(toMoney(undefined)).toBeNaN()
  })
})

describe('giờ Việt Nam', () => {
  it('mốc UTC 17:30 là 00:30 ngày hôm sau ở Việt Nam (qua nửa đêm)', () => {
    const iso = '2026-11-11T17:30:00Z'
    expect(formatTime(iso)).toBe('00:30')
    expect(formatDate(iso)).toBe('12/11/2026')
    expect(formatDateTime(iso)).toBe('12/11/2026 00:30')
    expect(toVnDate(iso)).toMatchObject({ year: 2026, month: 11, day: 12, weekday: 4 })
  })

  it('19:00 giờ VN tương ứng 12:00Z', () => {
    expect(fromVnLocal(2026, 11, 12, 19, 0).toISOString()).toBe('2026-11-12T12:00:00.000Z')
  })

  it('nửa đêm VN là 17:00Z ngày hôm trước', () => {
    expect(fromVnLocal(2026, 1, 1).toISOString()).toBe('2025-12-31T17:00:00.000Z')
  })

  it('ngày ngắn và đầy đủ kèm thứ', () => {
    const iso = '2026-11-12T12:00:00Z'
    expect(formatShortDay(iso)).toBe('T5, 12/11')
    expect(formatLongDate(iso)).toBe('Thứ Năm, 12 tháng 11, 2026')
  })

  it('Chủ Nhật dùng nhãn CN', () => {
    expect(formatShortDay(fromVnLocal(2026, 11, 15, 9))).toBe('CN, 15/11')
  })
})

describe('formatRelative', () => {
  const now = new Date('2026-11-12T12:00:00Z')

  it('mô tả thời gian tương đối bằng tiếng Việt', () => {
    expect(formatRelative('2026-11-12T11:58:00Z', now)).toBe('2 phút trước')
    expect(formatRelative('2026-11-12T15:00:00Z', now)).toBe('sau 3 giờ nữa')
    expect(formatRelative('2026-11-11T12:00:00Z', now)).toBe('Hôm qua')
  })

  it('quá 7 ngày hiển thị ngày cụ thể', () => {
    expect(formatRelative('2026-10-01T12:00:00Z', now)).toBe('01/10/2026')
  })
})
