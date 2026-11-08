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
import { useRejectBooking } from '@/features/booking/queries'
import { formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { rejectBookingSchema, type RejectBookingValues } from '../schemas'

const t = strings.tutor.decision

/** Từ chối lịch chờ xác nhận: lý do bắt buộc (gửi kèm thông báo cho học viên), học phí hoàn về ví. */
export function RejectDialog({
  bookingId,
  studentName,
  amount,
  open,
  onOpenChange,
}: {
  bookingId: string
  studentName: string
  amount: number | string
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const reject = useRejectBooking()
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<RejectBookingValues>({
    resolver: zodResolver(rejectBookingSchema),
    defaultValues: { reason: '' },
  })

  const change = (next: boolean) => {
    if (!next) {
      reset()
      reject.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) =>
    reject.mutate(
      { id: bookingId, reason: values.reason },
      {
        onSuccess: () => {
          toast.success(t.rejected)
          change(false)
        },
      },
    ),
  )

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent>
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{t.rejectTitle}</DialogTitle>
            <DialogDescription>
              {format(t.rejectBody, { amount: formatVnd(amount), name: studentName })}
            </DialogDescription>
          </DialogHeader>
          {reject.isError && <InlineAlert>{getErrorMessage(reject.error)}</InlineAlert>}
          <FormField label={t.reason} error={errors.reason?.message}>
            <Textarea rows={4} placeholder={t.reasonPlaceholder} {...register('reason')} />
          </FormField>
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {t.keep}
              </Button>
            </DialogClose>
            <Button type="submit" variant="danger" disabled={reject.isPending}>
              {reject.isPending ? t.rejecting : t.submitReject}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
