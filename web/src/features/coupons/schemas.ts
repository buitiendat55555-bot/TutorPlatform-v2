import { z } from 'zod'

import { fromVnLocal, toVnDate } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import type { Coupon, CouponKind, CouponRequest } from './queries'
import { isCouponCode, normalizeCode } from './rules'

const e = strings.coupons.admin.form.errors
const DATE_RE = /^\d{4}-\d{2}-\d{2}$/
export const MAX_FIXED_VALUE = 100_000_000

/** `"50.000"`, `"50 000"`, `"50000"` ⇒ 50000; rỗng ⇒ `null`; sai ⇒ `NaN`. */
export function parseWhole(value: string): number | null {
  const s = value.replace(/[.,\s]/g, '')
  if (!s) return null
  return /^\d+$/.test(s) ? Number(s) : Number.NaN
}

const optionalPositive = z.string().refine((v) => {
  const n = parseWhole(v)
  return n === null || (Number.isInteger(n) && n > 0)
}, e.wholeNumber)

export const couponFormSchema = z
  .object({
    code: z
      .string()
      .trim()
      .min(1, e.codeRequired)
      .refine((v) => isCouponCode(normalizeCode(v)), e.codeFormat),
    kind: z.enum(['Percent', 'Fixed']),
    value: z.string().refine((v) => parseWhole(v) !== null, e.valueRequired),
    maxDiscount: optionalPositive,
    minOrderAmount: z.string().refine((v) => {
      const n = parseWhole(v)
      return n === null || Number.isInteger(n)
    }, e.wholeNonNegative),
    validFrom: z.string().regex(DATE_RE, e.dateRequired),
    validUntil: z.string().regex(DATE_RE, e.dateRequired),
    maxRedemptions: optionalPositive,
    perUserLimit: z.string().refine((v) => {
      const n = parseWhole(v)
      return n !== null && Number.isInteger(n) && n >= 1
    }, e.countMin),
    isActive: z.boolean(),
  })
  .superRefine((v, ctx) => {
    const n = parseWhole(v.value)
    if (n !== null) {
      const ok =
        v.kind === 'Percent'
          ? Number.isInteger(n) && n >= 1 && n <= 100
          : Number.isInteger(n) && n > 0 && n <= MAX_FIXED_VALUE
      if (!ok)
        ctx.addIssue({
          code: 'custom',
          path: ['value'],
          message: v.kind === 'Percent' ? e.percentRange : e.fixedRange,
        })
    }
    if (DATE_RE.test(v.validFrom) && DATE_RE.test(v.validUntil) && v.validUntil < v.validFrom)
      ctx.addIssue({ code: 'custom', path: ['validUntil'], message: e.periodInvalid })
  })
export type CouponFormValues = z.infer<typeof couponFormSchema>

const pad = (n: number) => String(n).padStart(2, '0')

/** Thời điểm ⇒ ngày theo giờ Việt Nam `YYYY-MM-DD` (cho ô `type=date`). */
export function toVnDateInput(value: string | number | Date): string {
  const p = toVnDate(value)
  return `${p.year}-${pad(p.month)}-${pad(p.day)}`
}

function startOfVnDay(date: string): Date {
  const [y, m, d] = date.split('-').map(Number) as [number, number, number]
  return fromVnLocal(y, m, d, 0, 0)
}

/** Hết ngày theo giờ Việt Nam: 00:00 hôm sau (API so `now < validUntil`). */
function endOfVnDay(date: string): Date {
  return new Date(startOfVnDay(date).getTime() + 24 * 60 * 60_000)
}

const str = (v: number | string | null | undefined) =>
  v === null || v === undefined ? '' : String(v)

export function defaultFormValues(coupon?: Coupon, now = Date.now()): CouponFormValues {
  if (!coupon) {
    return {
      code: '',
      kind: 'Percent',
      value: '',
      maxDiscount: '',
      minOrderAmount: '',
      validFrom: toVnDateInput(now),
      validUntil: toVnDateInput(now + 30 * 24 * 60 * 60_000),
      maxRedemptions: '',
      perUserLimit: '1',
      isActive: true,
    }
  }
  return {
    code: coupon.code,
    kind: (coupon.kind ?? 'Percent') as CouponKind,
    value: str(coupon.value),
    maxDiscount: str(coupon.maxDiscount),
    minOrderAmount: str(coupon.minOrderAmount),
    validFrom: toVnDateInput(coupon.validFrom),
    // Hết hạn đúng 00:00 ⇒ ngày cuối hiệu lực là hôm trước.
    validUntil: toVnDateInput(new Date(coupon.validUntil).getTime() - 1),
    maxRedemptions: str(coupon.maxRedemptions),
    perUserLimit: str(coupon.perUserLimit),
    isActive: coupon.isActive,
  }
}

/**
 * Giá trị form ⇒ body API. Sửa mã đã có lượt dùng (`locked`) gửi lại nguyên mã/loại/mức giảm cũ
 * (backend từ chối đổi). Ngày không đổi ⇒ giữ nguyên thời điểm gốc để không xê dịch giờ.
 */
export function toCouponRequest(
  v: CouponFormValues,
  original?: Coupon,
  locked = false,
): CouponRequest {
  const kind = v.kind
  const from =
    original && toVnDateInput(original.validFrom) === v.validFrom
      ? original.validFrom
      : startOfVnDay(v.validFrom).toISOString()
  const until =
    original && defaultFormValues(original).validUntil === v.validUntil
      ? original.validUntil
      : endOfVnDay(v.validUntil).toISOString()
  const base: CouponRequest = {
    code: normalizeCode(v.code),
    kind,
    value: parseWhole(v.value) ?? 0,
    maxDiscount: kind === 'Percent' ? parseWhole(v.maxDiscount) : null,
    minOrderAmount: parseWhole(v.minOrderAmount),
    validFrom: from,
    validUntil: until,
    maxRedemptions: parseWhole(v.maxRedemptions),
    perUserLimit: parseWhole(v.perUserLimit) ?? 1,
    isActive: v.isActive,
  }
  if (locked && original) {
    return {
      ...base,
      code: original.code,
      kind: original.kind,
      value: original.value,
      maxDiscount: original.maxDiscount,
    }
  }
  return base
}

/** Mã lỗi của server ⇒ trường form để gắn thông điệp ngay dưới ô. */
export const SERVER_ERROR_FIELD: Record<string, keyof CouponFormValues> = {
  'coupon.code_taken': 'code',
  'coupon.invalid_code': 'code',
  'coupon.invalid_value': 'value',
  'coupon.invalid_max_discount': 'maxDiscount',
  'coupon.invalid_period': 'validUntil',
  'coupon.invalid_max_redemptions': 'maxRedemptions',
}
