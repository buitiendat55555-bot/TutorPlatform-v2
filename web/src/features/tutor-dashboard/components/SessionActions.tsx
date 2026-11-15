import { useState } from 'react'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import {
  useCloseSession,
  type Booking,
  type BookingSession,
  type SessionOutcome,
} from '@/features/booking/queries'
import { formatSlot } from '@/features/booking/format'
import { usePolicy } from '@/features/config/policy'
import { formatTime, formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { canCloseSession } from '../rules'

const t = strings.tutor.close

/**
 * Chốt buổi (gia sư): (Hoàn thành) (Học viên vắng) — chỉ hiện sau giờ kết thúc buổi; trong lúc
 * buổi đang diễn ra hiện gợi ý giờ chốt được. Xác nhận qua AlertDialog vì không hoàn tác được.
 */
export function SessionActions({
  booking,
  session,
  now,
}: {
  booking: Booking
  session: BookingSession
  now: number
}) {
  const close = useCloseSession(booking.id)
  const policy = usePolicy()
  const [outcome, setOutcome] = useState<SessionOutcome | null>(null)
  const when = formatSlot(new Date(session.startsAt), Number(session.durationMinutes))

  if (session.status !== 'Scheduled') return null
  if (!canCloseSession(booking, session, now)) {
    const started = now >= new Date(session.startsAt).getTime()
    if (!started || !['Confirmed', 'Cancelled'].includes(booking.status)) return null
    return (
      <span className="text-sm text-muted-foreground tabular-nums">
        {format(t.notEnded, { time: formatTime(session.endsAt) })}
      </span>
    )
  }

  const change = (open: boolean) => {
    if (!open) {
      setOutcome(null)
      close.reset()
    }
  }

  const submit = () => {
    if (!outcome) return
    close.mutate(
      { sessionId: session.id, outcome },
      {
        onSuccess: () => {
          toast.success(outcome === 'completed' ? t.doneCompleted : t.doneNoShow)
          change(false)
        },
      },
    )
  }

  return (
    <div className="flex flex-wrap gap-2 self-start">
      <Button
        size="sm"
        variant="secondary"
        onClick={() => setOutcome('noShow')}
        aria-label={format(t.noShowLabel, { when })}
      >
        {t.noShow}
      </Button>
      <Button
        size="sm"
        onClick={() => setOutcome('completed')}
        aria-label={format(t.completedLabel, { when })}
      >
        {t.completed}
      </Button>
      <AlertDialog open={outcome !== null} onOpenChange={change}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>
              {outcome === 'noShow' ? t.confirmNoShowTitle : t.confirmCompletedTitle}
            </AlertDialogTitle>
            <AlertDialogDescription>
              {outcome === 'noShow'
                ? format(policy ? t.confirmNoShowBody : t.confirmNoShowBodyGeneric, {
                    when,
                    hours: policy?.disputeWindowHours ?? '',
                  })
                : format(policy ? t.confirmBody : t.confirmBodyGeneric, {
                    when,
                    amount: formatVnd(session.amount),
                    hours: policy?.disputeWindowHours ?? '',
                  })}
            </AlertDialogDescription>
          </AlertDialogHeader>
          {close.isError && <InlineAlert>{getErrorMessage(close.error)}</InlineAlert>}
          <AlertDialogFooter>
            <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
            <Button onClick={submit} disabled={close.isPending}>
              {close.isPending ? t.submitting : t.submit}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
