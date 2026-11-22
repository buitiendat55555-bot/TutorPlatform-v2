import { VideoCameraIcon, WarningIcon } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'

import { DateTime } from '@/components/DateTime'
import { Money } from '@/components/Money'
import { Button } from '@/components/ui/button'
import type { Booking, BookingSession } from '@/features/booking/queries'
import { formatSlot, sessionPaid } from '@/features/booking/format'
import { cn } from '@/lib/cn'
import { formatTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { usePolicy } from '@/features/config/policy'

import {
  canDispute,
  canJoin,
  joinWindow,
  nextSessionId,
  OPENS_SOON_HINT_MS,
  sessionPhase,
} from '../rules'

const t = strings.student
const d = t.detail

function statusText(session: BookingSession, phase: ReturnType<typeof sessionPhase>) {
  switch (phase) {
    case 'upcoming':
    case 'live':
      return t.sessionStatus.upcoming
    case 'scheduled':
      return t.sessionStatus.scheduled
    case 'awaitingClose':
      return t.sessionStatus.awaitingClose
    case 'done':
      return t.sessionStatus[session.status as 'Completed' | 'Cancelled' | 'NoShow']
  }
}

/**
 * Timeline dọc các buổi (thiết kế §4.7): chấm đặc = đã chốt, vòng = chưa học, buổi kế tiếp viền
 * `primary`. "Vào lớp" chỉ trong cửa sổ vào lớp (theo `GET /api/config`); buổi đã chốt còn trước
 * `releaseAfter` có "Báo vấn đề".
 */
export function SessionTimeline({
  booking,
  now,
  isStudent,
  onDispute,
  sessionAction,
}: {
  booking: Booking
  now: number
  isStudent: boolean
  onDispute: (session: BookingSession) => void
  /** Hành động thêm cho từng buổi (gia sư: chốt hoàn thành/vắng mặt). */
  sessionAction?: (session: BookingSession) => ReactNode
}) {
  const policy = usePolicy()
  const nextId = nextSessionId(booking, now)
  const sessions = [...booking.sessions].sort(
    (a, b) => new Date(a.startsAt).getTime() - new Date(b.startsAt).getTime(),
  )

  return (
    <ol aria-label={d.sessionsLabel} className="relative flex flex-col">
      {sessions.map((s, i) => {
        const phase = sessionPhase(s, nextId, now)
        const joinable = canJoin(booking, s, now, policy)
        const done = phase === 'done'
        const highlight = phase === 'upcoming' || phase === 'live'
        const opensAt = policy ? joinWindow(s, policy).from : null
        const last = i === sessions.length - 1
        return (
          <li key={s.id} className="relative flex gap-4 pb-6 last:pb-0">
            {!last && (
              <span
                aria-hidden="true"
                className="absolute top-5 bottom-0 left-[7px] w-px bg-border"
              />
            )}
            <span
              aria-hidden="true"
              className={cn(
                'relative mt-1.5 size-[15px] shrink-0 rounded-full border-2',
                done && s.status === 'Completed' && 'border-success bg-success',
                done && s.status !== 'Completed' && 'border-muted-foreground bg-muted-foreground',
                !done && highlight && 'border-primary bg-primary-soft',
                !done && !highlight && 'border-border bg-surface',
              )}
            />
            <div className="flex min-w-0 flex-1 flex-col gap-2 sm:flex-row sm:items-start sm:justify-between">
              <div className="min-w-0">
                <p
                  className={cn(
                    'font-medium tabular-nums',
                    s.status === 'Cancelled'
                      ? 'text-muted-foreground line-through'
                      : 'text-foreground',
                  )}
                >
                  {formatSlot(new Date(s.startsAt), Number(s.durationMinutes))}
                </p>
                <p className="mt-0.5 text-sm text-muted-foreground">
                  {statusText(s, phase)}
                  {s.payoutStatus !== 'Unpaid' && <> · {t.payoutStatus[s.payoutStatus]}</>}
                  {' · '}
                  <Money value={isStudent ? sessionPaid(s) : s.amount} />
                </p>
                {s.payoutStatus === 'Disputed' && (
                  <p className="mt-1 flex items-center gap-1.5 text-sm text-foreground">
                    <WarningIcon size={16} aria-hidden="true" className="text-danger" />
                    {d.disputeOpen}
                  </p>
                )}
                {isStudent && canDispute(s, now) && s.releaseAfter && (
                  <p className="mt-1 text-sm text-muted-foreground">
                    <Button
                      variant="link"
                      size="sm"
                      className="h-auto text-sm md:h-auto"
                      onClick={() => onDispute(s)}
                    >
                      {d.reportIssue}
                    </Button>
                    {' · '}
                    {d.disputeUntil}
                    <DateTime value={s.releaseAfter} />
                  </p>
                )}
              </div>
              <div className="flex flex-col items-start gap-2 sm:items-end">
                {joinable ? (
                  <Button asChild size="sm">
                    <Link to={`/phong-hoc/${s.id}`}>
                      <VideoCameraIcon aria-hidden="true" />
                      {t.bookings.join}
                    </Link>
                  </Button>
                ) : (
                  booking.status === 'Confirmed' &&
                  booking.mode === 'Online' &&
                  phase === 'upcoming' &&
                  opensAt !== null &&
                  opensAt - now < OPENS_SOON_HINT_MS && (
                    <span className="text-sm text-muted-foreground tabular-nums">
                      {format(t.bookings.joinOpensAt, { time: formatTime(opensAt) })}
                    </span>
                  )
                )}
                {sessionAction?.(s)}
              </div>
            </div>
          </li>
        )
      })}
    </ol>
  )
}
