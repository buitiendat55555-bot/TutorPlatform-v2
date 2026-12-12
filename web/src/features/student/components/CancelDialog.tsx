import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Money } from '@/components/Money'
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
import { useCancelBooking, type Booking } from '@/features/booking/queries'
import { formatDateTime, formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { cancelQuote } from '../rules'
import { cancelSchema, type CancelValues } from '../schemas'

const t = strings.student.cancel

/** Huỷ lịch (học viên): hiện hạn huỷ miễn phí (`cancellableUntil`) + số tiền hoàn trước khi xác nhận. */
export function CancelDialog({
  booking,
  open,
  onOpenChange,
}: {
  booking: Booking
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const [now] = useState(() => Date.now())
  const quote = cancelQuote(booking, now)
  // Mốc tuyệt đối từ backend (giờ Việt Nam), không tự cộng trừ số giờ ở client.
  const deadline = booking.cancellableUntil ? formatDateTime(booking.cancellableUntil) : null
  const cancel = useCancelBooking(booking.id)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CancelValues>({ resolver: zodResolver(cancelSchema), defaultValues: { reason: '' } })

  const change = (next: boolean) => {
    if (!next) {
      reset()
      cancel.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) =>
    cancel.mutate(values.reason || null, {
      onSuccess: () => {
        toast.success(
          quote.refund > 0
            ? format(t.successRefund, { amount: formatVnd(quote.refund) })
            : t.success,
        )
        change(false)
      },
    }),
  )

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent>
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{t.title}</DialogTitle>
            <DialogDescription>
              {booking.status === 'Confirmed' && deadline
                ? format(t.policyConfirmed, { deadline })
                : t.policy}
            </DialogDescription>
          </DialogHeader>
          {cancel.isError && <InlineAlert>{getErrorMessage(cancel.error)}</InlineAlert>}
          {quote.windowPassed && (
            <InlineAlert>
              {deadline ? format(t.windowPassed, { deadline }) : t.windowPassedGeneric}
            </InlineAlert>
          )}
          <div className="grid gap-1 rounded-card border border-border p-4 text-sm">
            <dl className="flex items-baseline justify-between gap-4">
              <dt className="text-muted-foreground">{t.refund}</dt>
              <dd className="font-display text-xl font-extrabold text-foreground">
                <Money value={quote.refund} />
              </dd>
            </dl>
            <p className="text-muted-foreground">
              {booking.status === 'AwaitingPayment'
                ? t.refundNone
                : format(t.sessionsCancelled, { count: quote.sessions })}
            </p>
          </div>
          <FormField label={t.reason} error={errors.reason?.message}>
            <Textarea rows={3} placeholder={t.reasonPlaceholder} {...register('reason')} />
          </FormField>
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {t.keep}
              </Button>
            </DialogClose>
            <Button type="submit" variant="danger" disabled={!quote.allowed || cancel.isPending}>
              {cancel.isPending ? t.submitting : t.confirm}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
