import { formatShortDay, formatTime, toMoney } from '@/lib/format'

import { sessionAmount } from './slots'

export function bookingTotal(hourlyRate: number, durationMinutes: number, weeks: number) {
  return sessionAmount(hourlyRate, durationMinutes) * weeks
}

/** `T4, 11/11 · 19:00–20:30` */
export function formatSlot(startsAt: Date, durationMinutes: number) {
  const end = new Date(startsAt.getTime() + durationMinutes * 60_000)
  return `${formatShortDay(startsAt)} · ${formatTime(startsAt)}–${formatTime(end)}`
}

type Amount = number | string | null | undefined

/** Phần giảm giá (VND) của lịch/buổi; không có mã ⇒ 0. */
export function discountOf(x: { discountAmount?: Amount }): number {
  const d = toMoney(x.discountAmount)
  return Number.isFinite(d) ? d : 0
}

/**
 * Số học viên thực trả cho lịch (ADR 0016): `payableAmount` của API, thiếu thì `totalAmount −
 * discountAmount`. `totalAmount` luôn là giá gốc (gross) — gia sư nhận theo số này.
 */
export function payableOf(b: {
  totalAmount: Amount
  discountAmount?: Amount
  payableAmount?: Amount
}): number {
  const p = toMoney(b.payableAmount)
  return Number.isFinite(p) ? p : toMoney(b.totalAmount) - discountOf(b)
}

/** Số học viên đã trả cho một buổi: tiền buổi trừ phần giảm được phân bổ. */
export function sessionPaid(s: { amount: Amount; discountAmount?: Amount }): number {
  return toMoney(s.amount) - discountOf(s)
}
