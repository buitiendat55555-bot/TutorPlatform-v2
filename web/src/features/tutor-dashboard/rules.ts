import type { Booking, BookingSession, BookingSummary } from '@/features/booking/queries'

const t = (v: string) => new Date(v).getTime()

/**
 * Chốt buổi (hoàn thành / vắng mặt): khớp `Booking.EndedScheduledSession` của backend — lịch đã
 * xác nhận (hoặc đã huỷ nhưng còn buổi đã tới giờ trước lúc huỷ), buổi còn `Scheduled` và đã qua
 * giờ kết thúc. Chỉ để hiện nút; API vẫn kiểm (`booking.session_not_ended`).
 */
export function canCloseSession(
  booking: Pick<Booking, 'status'>,
  session: Pick<BookingSession, 'status' | 'endsAt'>,
  now: number,
) {
  return (
    (booking.status === 'Confirmed' || booking.status === 'Cancelled') &&
    session.status === 'Scheduled' &&
    now >= t(session.endsAt)
  )
}

/**
 * Tách lịch đã xác nhận thành "cần chốt" (buổi chờ học sớm nhất đã bắt đầu — danh sách không có
 * giờ kết thúc nên trang chi tiết quyết định nút) và "sắp tới" (theo giờ bắt đầu tăng dần).
 */
export function splitConfirmed(items: BookingSummary[], now: number) {
  const withNext = items.filter(
    (b): b is BookingSummary & { nextSessionStartsAt: string } => b.nextSessionStartsAt !== null,
  )
  const byStart = (a: { nextSessionStartsAt: string }, b: { nextSessionStartsAt: string }) =>
    t(a.nextSessionStartsAt) - t(b.nextSessionStartsAt)
  return {
    toClose: withNext.filter((b) => t(b.nextSessionStartsAt) <= now).sort(byStart),
    upcoming: withNext.filter((b) => t(b.nextSessionStartsAt) > now).sort(byStart),
  }
}
