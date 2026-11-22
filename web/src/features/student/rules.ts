import type { StatusTone } from '@/components/StatusBadge'
import type { Booking, BookingSession, BookingStatus } from '@/features/booking/queries'
import type { Policy } from '@/features/config/policy'
import { discountOf, payableOf, sessionPaid } from '@/features/booking/format'
import { toMoney } from '@/lib/format'

/**
 * Quy tắc hiển thị hành động trên lịch học — **chỉ để ẩn/hiện nút**; quyền và điều kiện thật do
 * API kiểm (lỗi trả về vẫn được hiển thị). Không có hằng chính sách cứng ở client:
 * - Vào lớp: [bắt đầu − `joinBefore`, kết thúc + `joinAfter`] từ `GET /api/config`
 *   (chưa tải được config ⇒ ẩn nút; phòng học vẫn kiểm `canJoinFrom/Until` của server).
 * - Huỷ (học viên): lịch đã xác nhận huỷ được tới mốc `cancellableUntil` của DTO.
 * - Khiếu nại: buổi Hoàn thành/Vắng mặt đang chờ giải ngân, trước `releaseAfter` của DTO.
 */
export type JoinPolicy = Pick<Policy, 'joinBeforeMs' | 'joinAfterMs'>

/** Gợi ý giao diện (không phải chính sách): hiện "Mở phòng lúc …" khi còn dưới 24 giờ. */
export const OPENS_SOON_HINT_MS = 24 * 60 * 60_000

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

export function joinWindow(
  session: Pick<BookingSession, 'startsAt' | 'endsAt'>,
  policy: JoinPolicy,
) {
  return {
    from: t(session.startsAt) - policy.joinBeforeMs,
    until: t(session.endsAt) + policy.joinAfterMs,
  }
}

/**
 * Nút "Vào lớp": lịch online đã xác nhận, buổi còn lên lịch, đang trong cửa sổ vào lớp
 * (lịch học tại nhà không cần phòng học trực tuyến). Chưa có config ⇒ `false`.
 */
export function canJoin(
  booking: Pick<Booking, 'status' | 'mode'>,
  session: Pick<BookingSession, 'status' | 'startsAt' | 'endsAt'>,
  now: number,
  policy: JoinPolicy | undefined,
) {
  if (!policy) return false
  if (booking.mode !== 'Online') return false
  if (booking.status !== 'Confirmed' || session.status !== 'Scheduled') return false
  const w = joinWindow(session, policy)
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
  /** Tiền hoàn về ví (VND) — số học viên đã trả cho các buổi chưa học đang được giữ (sau giảm giá). */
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
    .reduce((sum, s) => sum + sessionPaid(s), 0)
  // Lịch đã xác nhận: hạn huỷ là mốc tuyệt đối `cancellableUntil` do backend tính từ cấu hình.
  if (booking.status === 'Confirmed') {
    const until = booking.cancellableUntil ? t(booking.cancellableUntil) : Number.NaN
    if (!(now <= until)) {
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
  /** Giá gốc và phần giảm (chỉ phía học viên; gia sư luôn thấy giá gốc, `discount = 0`). */
  gross: number
  discount: number
  held: number
  released: number
  refunded: number
}

/**
 * Tiền của lịch theo góc nhìn: học viên thấy số thực trả (sau mã giảm giá, ADR 0016); gia sư thấy
 * giá gốc từng buổi như cũ (gia sư nhận đủ, nền tảng chịu phần giảm).
 */
export function paymentBreakdown(booking: Booking, asStudent = false): PaymentBreakdown {
  const amountOf = (s: BookingSession) => (asStudent ? sessionPaid(s) : toMoney(s.amount))
  const sum = (pred: (s: BookingSession) => boolean) =>
    booking.sessions.filter(pred).reduce((acc, s) => acc + amountOf(s), 0)
  const gross = toMoney(booking.totalAmount)
  return {
    total: asStudent ? payableOf(booking) : gross,
    gross,
    discount: asStudent ? discountOf(booking) : 0,
    held: sum((s) => ['Held', 'ReleasePending', 'Disputed'].includes(s.payoutStatus)),
    released: sum((s) => s.payoutStatus === 'Released'),
    refunded: sum((s) => s.payoutStatus === 'Refunded'),
  }
}
