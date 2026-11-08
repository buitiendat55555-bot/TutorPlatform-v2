import type { StatusTone } from '@/components/StatusBadge'
import type { Booking, BookingSession, BookingStatus } from '@/features/booking/queries'
import { toMoney } from '@/lib/format'

/**
 * Quy tắc hiển thị hành động trên lịch học — khớp chính sách backend nhưng **chỉ để ẩn/hiện
 * nút**; quyền và điều kiện thật do API kiểm (lỗi trả về vẫn được hiển thị).
 * - Vào lớp: [bắt đầu − 15 phút, kết thúc + 30 phút] (`Classroom:JoinBefore/AfterMinutes`).
 * - Huỷ (học viên): lịch đã xác nhận cần buổi kế tiếp còn ≥ 24 giờ (`Booking:FreeCancellationHours`).
 * - Khiếu nại: buổi Hoàn thành/Vắng mặt đang chờ giải ngân, trước `releaseAfter`
 *   (24 giờ sau khi chốt — `Payments:DisputeWindowHours`).
 */
export const JOIN_BEFORE_MS = 15 * 60_000
export const JOIN_AFTER_MS = 30 * 60_000
export const FREE_CANCEL_MS = 24 * 60 * 60_000

export const BOOKING_TONE: Record<BookingStatus, StatusTone> = {
  AwaitingPayment: 'warning',
  Pending: 'warning',
  Confirmed: 'primary',
  Completed: 'success',
  Cancelled: 'muted',
  Rejected: 'muted',
  Expired: 'muted',
}

export type BookingTab = 'upcoming' | 'pending' | 'completed' | 'cancelled'
export const BOOKING_TABS: readonly BookingTab[] = ['upcoming', 'pending', 'completed', 'cancelled']

/** Slug trên URL (`?tab=`) — tiếng Việt không dấu (W18). */
export const TAB_SLUG: Record<BookingTab, string> = {
  upcoming: 'sap-toi',
  pending: 'cho-xac-nhan',
  completed: 'da-xong',
  cancelled: 'da-huy',
}

export const ENDED_STATUSES = ['Cancelled', 'Rejected', 'Expired'] as const
export type EndedStatus = (typeof ENDED_STATUSES)[number]

export function tabFromSlug(slug: string | null): BookingTab {
  return BOOKING_TABS.find((t) => TAB_SLUG[t] === slug) ?? 'upcoming'
}

/** Mỗi tab ⇒ đúng một `status` của API (tab "Đã huỷ" có bộ lọc phụ). */
export function tabStatus(tab: BookingTab, ended: EndedStatus = 'Cancelled'): BookingStatus {
  switch (tab) {
    case 'upcoming':
      return 'Confirmed'
    case 'pending':
      return 'Pending'
    case 'completed':
      return 'Completed'
    case 'cancelled':
      return ended
  }
}

const t = (v: string) => new Date(v).getTime()

export function joinWindow(session: Pick<BookingSession, 'startsAt' | 'endsAt'>) {
  return { from: t(session.startsAt) - JOIN_BEFORE_MS, until: t(session.endsAt) + JOIN_AFTER_MS }
}

/**
 * Nút "Vào lớp": lịch online đã xác nhận, buổi còn lên lịch, đang trong cửa sổ vào lớp
 * (lịch học tại nhà không cần phòng học trực tuyến).
 */
export function canJoin(
  booking: Pick<Booking, 'status' | 'mode'>,
  session: BookingSession,
  now: number,
) {
  if (booking.mode !== 'Online') return false
  if (booking.status !== 'Confirmed' || session.status !== 'Scheduled') return false
  const w = joinWindow(session)
  return now >= w.from && now <= w.until
}

export type SessionPhase = 'upcoming' | 'scheduled' | 'live' | 'awaitingClose' | 'done'

/** Pha của buổi trên timeline: buổi kế tiếp = "Sắp tới", đã qua giờ chưa chốt = chờ gia sư chốt. */
export function sessionPhase(session: BookingSession, nextId: string | null, now: number) {
  if (session.status !== 'Scheduled') return 'done' as const
  if (now > t(session.endsAt)) return 'awaitingClose' as const
  if (now >= t(session.startsAt)) return 'live' as const
  return session.id === nextId ? ('upcoming' as const) : ('scheduled' as const)
}

/** Buổi lên lịch sớm nhất chưa kết thúc. */
export function nextSessionId(booking: Pick<Booking, 'sessions'>, now: number): string | null {
  const next = [...booking.sessions]
    .filter((s) => s.status === 'Scheduled' && t(s.endsAt) >= now)
    .sort((a, b) => t(a.startsAt) - t(b.startsAt))[0]
  return next?.id ?? null
}

export interface CancelQuote {
  allowed: boolean
  /** Tiền hoàn về ví (VND) — tổng các buổi chưa học đang được giữ. */
  refund: number
  /** Số buổi sẽ bị huỷ. */
  sessions: number
  windowPassed: boolean
}

/** Báo giá huỷ cho học viên (D6): hiện trong hộp thoại trước khi xác nhận. */
export function cancelQuote(booking: Booking, now: number): CancelQuote {
  const none: CancelQuote = { allowed: false, refund: 0, sessions: 0, windowPassed: false }
  if (!['AwaitingPayment', 'Pending', 'Confirmed'].includes(booking.status)) return none
  const scheduled = booking.sessions.filter((s) => s.status === 'Scheduled')
  const affected =
    booking.status === 'Confirmed' ? scheduled.filter((s) => t(s.startsAt) > now) : scheduled
  if (affected.length === 0) return none
  const refund = affected
    .filter((s) => s.payoutStatus === 'Held')
    .reduce((sum, s) => sum + toMoney(s.amount), 0)
  if (booking.status === 'Confirmed') {
    const next = Math.min(...affected.map((s) => t(s.startsAt)))
    if (next - now < FREE_CANCEL_MS) {
      return { allowed: false, refund, sessions: affected.length, windowPassed: true }
    }
  }
  return { allowed: true, refund, sessions: affected.length, windowPassed: false }
}

/** Đánh giá: có ≥ 1 buổi hoàn thành và chưa đánh giá. */
export function canReview(booking: Pick<Booking, 'sessions' | 'hasReview'>) {
  return !booking.hasReview && booking.sessions.some((s) => s.status === 'Completed')
}

export function hasCompletedSession(booking: Pick<Booking, 'sessions'>) {
  return booking.sessions.some((s) => s.status === 'Completed')
}

/** Khiếu nại buổi: đã chốt (hoàn thành/vắng mặt), tiền đang chờ giải ngân, còn trong cửa sổ. */
export function canDispute(session: BookingSession, now: number) {
  return (
    (session.status === 'Completed' || session.status === 'NoShow') &&
    session.payoutStatus === 'ReleasePending' &&
    session.releaseAfter !== null &&
    t(session.releaseAfter) > now
  )
}

export interface PaymentBreakdown {
  total: number
  held: number
  released: number
  refunded: number
}

export function paymentBreakdown(booking: Booking): PaymentBreakdown {
  const sum = (pred: (s: BookingSession) => boolean) =>
    booking.sessions.filter(pred).reduce((acc, s) => acc + toMoney(s.amount), 0)
  return {
    total: toMoney(booking.totalAmount),
    held: sum((s) => ['Held', 'ReleasePending', 'Disputed'].includes(s.payoutStatus)),
    released: sum((s) => s.payoutStatus === 'Released'),
    refunded: sum((s) => s.payoutStatus === 'Refunded'),
  }
}
