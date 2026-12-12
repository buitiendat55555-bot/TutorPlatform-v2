import { VideoCameraIcon } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'

import { Avatar } from '@/components/Avatar'
import { Money } from '@/components/Money'
import { StatusBadge } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { payableOf } from '@/features/booking/format'
import type { BookingSummary } from '@/features/booking/queries'
import { usePolicy } from '@/features/config/policy'
import { formatTime, shortWeekday, toVnDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { BOOKING_TONE, canJoin, joinWindow, OPENS_SOON_HINT_MS } from '../rules'

const t = strings.student

/** Ô ngày kiểu "trang lịch" (số to, đậm `font-display`) — chữ ký thị giác của Lịch học. */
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
      <span className="mt-1.5 font-display text-2xl font-extrabold tabular-nums">{p.day}</span>
      <span className="mt-1 text-xs text-muted-foreground tabular-nums">
        {format(t.bookings.monthShort, { month: p.month })}
      </span>
    </time>
  )
}

/** "Vào lớp" từ danh sách: mở thẳng phòng học của buổi kế tiếp (`nextSessionId` trong DTO). */
function JoinButton({ sessionId }: { sessionId: string }) {
  return (
    <Button asChild size="sm">
      <Link to={`/phong-hoc/${sessionId}`}>
        <VideoCameraIcon aria-hidden="true" />
        {t.bookings.join}
      </Link>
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
  const policy = usePolicy()
  const next =
    b.nextSessionId && b.nextSessionStartsAt && b.nextSessionEndsAt
      ? { id: b.nextSessionId, startsAt: b.nextSessionStartsAt, endsAt: b.nextSessionEndsAt }
      : null
  const inWindow = next !== null && canJoin(b, { status: 'Scheduled', ...next }, now, policy)
  const opensAt = next && policy ? joinWindow(next, policy).from : null
  const opensSoon =
    b.status === 'Confirmed' &&
    b.mode === 'Online' &&
    !inWindow &&
    opensAt !== null &&
    opensAt > now &&
    opensAt - now < OPENS_SOON_HINT_MS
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
          <div className="flex items-start gap-2.5">
            {/* Tên người kia đã nằm trong tiêu đề ⇒ ảnh là trang trí. DTO tóm tắt không có id
                người kia nên hình vẽ dự phòng chọn theo tên. */}
            <Avatar
              id={b.counterpartName}
              src={b.counterpartAvatarUrl}
              size="sm"
              className="size-7 rounded-control"
            />
            <Link
              to={`/bookings/${b.id}`}
              className="pt-0.5 font-semibold text-foreground underline-offset-4 hover:underline focus-visible:rounded-control focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
            >
              {title}
            </Link>
          </div>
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
            <Money value={payableOf(b)} />
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-3 md:justify-end">
          <StatusBadge tone={BOOKING_TONE[b.status]}>{t.status[b.status]}</StatusBadge>
          {inWindow && next && <JoinButton sessionId={next.id} />}
          {opensSoon && opensAt !== null && (
            <span className="text-sm text-muted-foreground tabular-nums">
              {format(t.bookings.joinOpensAt, { time: formatTime(opensAt) })}
            </span>
          )}
          {action}
        </div>
      </div>
    </li>
  )
}
