import { getErrorMessage, isApiError } from '@/api/problem'
import { toMoney } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import type { Coupon } from './queries'

/** Học viên luôn trả tối thiểu 10.000 đ mỗi lịch (ADR 0016); mã bị cắt để không xuống dưới mức này. */
export const MIN_PAYABLE = 10_000

const CODE_RE = /^[A-Z0-9_-]{3,32}$/

/** Mã chuẩn hoá như backend: bỏ khoảng trắng hai đầu, in hoa. */
export function normalizeCode(value: string): string {
  return value.trim().toUpperCase()
}

export function isCouponCode(code: string): boolean {
  return CODE_RE.test(code)
}

/** Mã học viên đã kiểm thành công cho đúng một tổng tiền (`basis`). */
export interface AppliedCoupon {
  code: string
  discount: number
  final: number
}

/** Lỗi do server trả khi tạo lịch kèm mã (`coupon.*`) ⇒ hiển thị ở ô mã. */
export function isCouponErrorCode(code: string | undefined): boolean {
  return typeof code === 'string' && code.startsWith('coupon.')
}

export type CouponPhase = 'active' | 'inactive' | 'expired' | 'upcoming'

/** Trạng thái hiển thị của mã ở trang quản trị. */
export function couponPhase(c: Pick<Coupon, 'isActive' | 'validFrom' | 'validUntil'>, now: number) {
  if (!c.isActive) return 'inactive' as const
  if (new Date(c.validUntil).getTime() <= now) return 'expired' as const
  if (new Date(c.validFrom).getTime() > now) return 'upcoming' as const
  return 'active' as const
}

/** Số tiền tuỳ chọn (`null` ⇒ không giới hạn). */
export function optionalMoney(value: number | string | null | undefined): number | null {
  const n = toMoney(value)
  return Number.isFinite(n) ? n : null
}

/** Thông điệp cho lỗi khi kiểm mã: 429 nói rõ phải chờ, còn lại theo bảng mã lỗi chung. */
export function couponErrorMessage(error: unknown): string {
  if (isApiError(error) && error.status === 429) return strings.coupons.field.tooMany
  return getErrorMessage(error)
}
