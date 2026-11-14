import { VideoCameraIcon } from '@phosphor-icons/react'
import { useQueryClient } from '@tanstack/react-query'
import { useState, type ReactNode } from 'react'
import { Link, useNavigate } from 'react-router'

import { api } from '@/api/client'
import { Money } from '@/components/Money'
import { StatusBadge } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { bookingKeys, type BookingSummary } from '@/features/booking/queries'
import { formatTime, shortWeekday, toVnDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { BOOKING_TONE, canJoin, JOIN_AFTER_MS, JOIN_BEFORE_MS } from '../rules'

const t = strings.student

/** Buổi dài nhất 180 phút: danh sách chỉ có giờ bắt đầu, không có giờ kết thúc. */
const MAX_SESSION_MS = 180 * 60_000

/** Ô ngày kiểu "trang lịch" (serif, số to) — chữ ký thị giác của Lịch học. */
export function DateTile({ value, muted = false }: { value: string | null; muted?: boolean }) {
  if (!value) {
    return (
      <div
        aria-hidden="true"
        className="flex w-14 shrink-0 flex-col items-center justify-center rounded-control border border-border py-2 text-muted-foreground"
      >
        —
      </div>
    )
  }
  const p = toVnDate(value)
  return (
    <time
      dateTime={new Date(value).toISOString()}
      className={
        'flex w-14 shrink-0 flex-col items-center self-start overflow-hidden rounded-control border border-border pb-1.5 leading-none ' +
        (muted ? 'text-muted-foreground' : 'text-foreground')
      }
    >
      <span
        className={
          'w-full py-1 text-center text-xs font-semibold tracking-wide uppercase ' +
          (muted ? 'bg-muted text-muted-foreground' : 'bg-primary-soft text-primary')
        }
      >
        {shortWeekday(p.weekday)}
      </span>
      <span className="mt-1.5 font-serif text-2xl font-semibold tabular-nums">{p.day}</span>
      <span className="mt-1 text-xs text-muted-foreground tabular-nums">
        {format(t.bookings.monthShort, { month: p.month })}
      </span>
    </time>
  )
}

/** "Vào lớp" từ danh sách: tải chi tiết lấy đúng buổi trong cửa sổ rồi mở phòng học. */
function JoinButton({ bookingId }: { bookingId: string }) {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [busy, setBusy] = useState(false)
  const join = async () => {
    setBusy(true)
    try {
      const booking = await queryClient.fetchQuery({
        queryKey: bookingKeys.detail(bookingId),
        queryFn: async () =>
          (await api.GET('/api/bookings/{id}', { params: { path: { id: bookingId } } })).data!,
        staleTime: 0,
      })
      const now = Date.now()
      const session = booking.sessions.find((s) => canJoin(booking, s, now))
      void navigate(session ? `/phong-hoc/${session.id}` : `/bookings/${bookingId}`)
    } catch {
      void navigate(`/bookings/${bookingId}`)
    } finally {
      setBusy(false)
    }
  }
  return (
    <Button size="sm" onClick={join} disabled={busy}>
      <VideoCameraIcon aria-hidden="true" />
      {t.bookings.join}
    </Button>
  )
}

/**
 * Một dòng lịch học (thiết kế §4.7): ô ngày | môn + người học/dạy + giờ | trạng thái + hành động.
 * Tiêu đề là link tới chi tiết; nút bên trong không lan sự kiện.
 */
export function BookingRow({
  booking,
  now,
  as,
  action,
}: {
  booking: BookingSummary
  now: number
  as: 'student' | 'tutor'
  /** Hành động phụ do trang quyết định (đánh giá, thanh toán…). */
  action?: ReactNode
}) {
  const b = booking
  const next = b.nextSessionStartsAt ? new Date(b.nextSessionStartsAt).getTime() : null
  const confirmed = b.status === 'Confirmed' && b.mode === 'Online'
  const inWindow =
    confirmed &&
    next !== null &&
    now >= next - JOIN_BEFORE_MS &&
    now <= next + MAX_SESSION_MS + JOIN_AFTER_MS
  const opensSoon =
    confirmed && next !== null && !inWindow && next - JOIN_BEFORE_MS - now < 24 * 60 * 60_000
  const sessions = Number(b.sessionCount)
  const title = format(as === 'student' ? t.bookings.withTutor : t.bookings.withStudent, {
    subject: b.subjectName,
    grade: b.gradeLevelName,
    name: b.counterpartName,
  })

  return (
    <li className="flex gap-4 border-b border-border px-4 py-4 transition-colors duration-150 ease-standard last:border-b-0 hover:bg-muted/40 sm:px-5">
      <DateTile value={b.nextSessionStartsAt ?? b.createdAt} muted={!b.nextSessionStartsAt} />
      <div className="flex min-w-0 flex-1 flex-col gap-3 md:flex-row md:items-center md:justify-between">
        <div className="min-w-0">
          <Link
            to={`/bookings/${b.id}`}
            className="font-semibold text-foreground underline-offset-4 hover:underline focus-visible:rounded-control focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
          >
            {title}
          </Link>
          <p className="mt-1 text-sm text-muted-foreground tabular-nums">
            {b.nextSessionStartsAt ? (
              <span className="font-semibold text-foreground">
                {formatTime(b.nextSessionStartsAt)}
              </span>
            ) : (
              t.bookings.noNextSession
            )}
            {' · '}
            {t.detail.modes[b.mode]}
            {' · '}
            {b.type === 'Recurring'
              ? format(t.bookings.recurring, { count: sessions })
              : format(t.bookings.sessions, { count: sessions })}
            {' · '}
            <Money value={b.totalAmount} />
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-3 md:justify-end">
          <StatusBadge tone={BOOKING_TONE[b.status]}>{t.status[b.status]}</StatusBadge>
          {inWindow && <JoinButton bookingId={b.id} />}
          {opensSoon && next !== null && (
            <span className="text-sm text-muted-foreground tabular-nums">
              {format(t.bookings.joinOpensAt, { time: formatTime(next - JOIN_BEFORE_MS) })}
            </span>
          )}
          {action}
        </div>
      </div>
    </li>
  )
}
