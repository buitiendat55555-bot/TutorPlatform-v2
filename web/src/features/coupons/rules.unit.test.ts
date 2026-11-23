import { describe, expect, it } from 'vitest'

import { ApiError } from '@/api/problem'
import { strings } from '@/lib/i18n/vi'

import {
  couponErrorMessage,
  couponPhase,
  isCouponCode,
  isCouponErrorCode,
  normalizeCode,
  optionalMoney,
} from './rules'

const NOW = Date.parse('2026-11-23T10:00:00Z')
const day = 86_400_000
const iso = (ms: number) => new Date(ms).toISOString()

describe('couponPhase', () => {
  it('tắt thủ công thắng mọi mốc thời gian khác', () => {
    expect(
      couponPhase({ isActive: false, validFrom: iso(NOW - day), validUntil: iso(NOW + day) }, NOW),
    ).toBe('inactive')
    expect(
      couponPhase(
        { isActive: false, validFrom: iso(NOW - 3 * day), validUntil: iso(NOW - day) },
        NOW,
      ),
    ).toBe('inactive')
  })

  it('hết hạn đúng tại validUntil (biên là hết hạn), trước đó còn hiệu lực', () => {
    const c = { isActive: true, validFrom: iso(NOW - day), validUntil: iso(NOW) }
    expect(couponPhase(c, NOW)).toBe('expired')
    expect(couponPhase(c, NOW - 1)).toBe('active')
  })

  it('chưa tới validFrom ⇒ sắp có hiệu lực; đúng tại validFrom ⇒ đang hoạt động', () => {
    const c = { isActive: true, validFrom: iso(NOW + day), validUntil: iso(NOW + 2 * day) }
    expect(couponPhase(c, NOW)).toBe('upcoming')
    expect(couponPhase(c, NOW + day)).toBe('active')
  })
})

describe('mã giảm giá: chuẩn hoá và kiểm định dạng', () => {
  it('normalizeCode bỏ khoảng trắng hai đầu và in hoa, giữ ký tự giữa', () => {
    expect(normalizeCode('  hello-2026 ')).toBe('HELLO-2026')
    expect(normalizeCode('a b')).toBe('A B')
  })

  it.each([
    ['ABC', true],
    ['AB', false],
    ['A'.repeat(32), true],
    ['A'.repeat(33), false],
    ['GIAM_10-OK', true],
    ['giam10', false],
    ['GIAM 10', false],
    ['GIẢM10', false],
    ['', false],
  ])('isCouponCode(%j) = %s', (code, expected) => {
    expect(isCouponCode(code)).toBe(expected)
  })

  it('isCouponErrorCode chỉ nhận mã bắt đầu bằng "coupon."', () => {
    expect(isCouponErrorCode('coupon.exhausted')).toBe(true)
    expect(isCouponErrorCode('booking.slot_taken')).toBe(false)
    expect(isCouponErrorCode('coupons')).toBe(false)
    expect(isCouponErrorCode(undefined)).toBe(false)
  })
})

describe('optionalMoney', () => {
  it('null/rỗng/không hợp lệ ⇒ null (không giới hạn), số và chuỗi số ⇒ làm tròn VND', () => {
    expect(optionalMoney(null)).toBeNull()
    expect(optionalMoney(undefined)).toBeNull()
    expect(optionalMoney('')).toBeNull()
    expect(optionalMoney('abc')).toBeNull()
    expect(optionalMoney('50000')).toBe(50_000)
    expect(optionalMoney(1234.6)).toBe(1235)
    expect(optionalMoney(0)).toBe(0)
  })
})

describe('couponErrorMessage', () => {
  it('429 ⇒ nhắc chờ một phút, không dùng thông điệp chung', () => {
    expect(couponErrorMessage(new ApiError({ status: 429 }))).toBe(strings.coupons.field.tooMany)
  })

  it('lỗi khác ⇒ thông điệp chung theo bảng mã lỗi, khác thông điệp 429', () => {
    const msg = couponErrorMessage(new ApiError({ status: 500 }))
    expect(msg.length).toBeGreaterThan(0)
    expect(msg).not.toBe(strings.coupons.field.tooMany)
  })
})
