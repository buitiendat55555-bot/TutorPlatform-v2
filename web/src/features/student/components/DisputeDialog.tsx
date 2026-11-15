import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Textarea } from '@/components/ui/textarea'
import { useOpenDispute, type BookingSession } from '@/features/booking/queries'
import { formatSlot } from '@/features/booking/format'
import { formatDateTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { disputeSchema, type DisputeValues } from '../schemas'

const t = strings.student.dispute

/** Khiếu nại một buổi (trước `releaseAfter`): dừng giải ngân tới khi admin xử lý. */
export function DisputeDialog({
  bookingId,
  session,
  onOpenChange,
}: {
  bookingId: string
  /** Buổi đang khiếu nại; `null` ⇒ đóng. */
  session: BookingSession | null
  onOpenChange: (open: boolean) => void
}) {
  const dispute = useOpenDispute(bookingId)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<DisputeValues>({
    resolver: zodResolver(disputeSchema),
    defaultValues: { reason: '' },
  })

  const change = (next: boolean) => {
    if (!next) {
      reset()
      dispute.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) => {
    if (!session) return
    dispute.mutate(
      { sessionId: session.id, reason: values.reason },
      {
        onSuccess: () => {
          toast.success(t.success)
          change(false)
        },
      },
    )
  })

  const when = session
    ? formatSlot(new Date(session.startsAt), Number(session.durationMinutes))
    : ''

  return (
    <Dialog open={session !== null} onOpenChange={change}>
      <DialogContent>
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{t.title}</DialogTitle>
            <DialogDescription>
              {format(t.description, { when })}
              {session?.releaseAfter &&
                ` ${format(t.deadline, { deadline: formatDateTime(session.releaseAfter) })}`}
            </DialogDescription>
          </DialogHeader>
          {dispute.isError && <InlineAlert>{getErrorMessage(dispute.error)}</InlineAlert>}
          <FormField label={t.reason} error={errors.reason?.message}>
            <Textarea rows={4} placeholder={t.reasonPlaceholder} {...register('reason')} />
          </FormField>
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" variant="danger" disabled={dispute.isPending}>
              {dispute.isPending ? t.submitting : t.submit}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
