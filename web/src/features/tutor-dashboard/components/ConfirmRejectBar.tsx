import { CheckIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { Button } from '@/components/ui/button'
import { useConfirmBooking } from '@/features/booking/queries'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { RejectDialog } from './RejectDialog'

const t = strings.tutor.decision

interface DecisionProps {
  bookingId: string
  studentName: string
  amount: number | string
  size?: 'sm' | 'default'
}

/** Cặp nút (Từ chối) [Xác nhận] cho một lịch chờ — dùng trong danh sách và thanh hành động. */
export function DecisionButtons({ bookingId, studentName, amount, size = 'sm' }: DecisionProps) {
  const confirm = useConfirmBooking()
  const [rejecting, setRejecting] = useState(false)

  const onConfirm = () =>
    confirm.mutate(bookingId, {
      onSuccess: () => toast.success(t.confirmed),
      onError: (error) => toast.error(getErrorMessage(error)),
    })

  return (
    <>
      <Button
        size={size}
        variant="secondary"
        onClick={() => setRejecting(true)}
        aria-label={format(t.rejectLabel, { name: studentName })}
      >
        {t.reject}
      </Button>
      <Button
        size={size}
        onClick={onConfirm}
        disabled={confirm.isPending}
        aria-label={format(t.confirmLabel, { name: studentName })}
      >
        <CheckIcon aria-hidden="true" />
        {confirm.isPending ? t.confirming : t.confirm}
      </Button>
      <RejectDialog
        bookingId={bookingId}
        studentName={studentName}
        amount={amount}
        open={rejecting}
        onOpenChange={setRejecting}
      />
    </>
  )
}

/**
 * Thanh hành động dính trên trang chi tiết lịch (thiết kế §4.7, phía gia sư): "Học viên đã thanh
 * toán — [Xác nhận] (Từ chối)". Dính đầu vùng nội dung để luôn thấy khi cuộn timeline dài.
 */
export function ConfirmRejectBar({
  className,
  ...props
}: Omit<DecisionProps, 'size'> & { className?: string }) {
  return (
    <div
      role="region"
      aria-label={t.paidBar}
      className={cn(
        'sticky top-16 z-10 flex flex-col gap-3 rounded-card border border-warning/60 bg-surface p-4 shadow-soft sm:flex-row sm:items-center sm:justify-between',
        className,
      )}
    >
      <p className="text-sm text-foreground">{t.paidBar}</p>
      <div className="flex shrink-0 flex-col-reverse gap-2 sm:flex-row [&>*]:w-full sm:[&>*]:w-auto">
        <DecisionButtons {...props} size="default" />
      </div>
    </div>
  )
}
