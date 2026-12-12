import { CircleNotchIcon } from '@phosphor-icons/react'
import { Link, useSearchParams } from 'react-router'

import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { discountOf } from '@/features/booking/format'
import { formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { PaymentOutcome } from '../components/PaymentOutcome'
import { isPaymentExpired, usePaymentStatus } from '../queries'

const t = strings.booking.result
const BOOKINGS = '/hoc-vien/lich-hoc'

/** "Đặt lại" về đúng gia sư của lịch cũ (`tutorId` trong PaymentDto); không có ⇒ trang tìm gia sư. */
function RebookLink({ tutorId }: { tutorId: string | null | undefined }) {
  const to = tutorId ? `/dat-lich/${tutorId}` : '/tim-gia-su'
  return (
    <Button asChild>
      <Link to={to}>{t.rebook}</Link>
    </Button>
  )
}

/**
 * Kết quả thanh toán `/payments/result?txnRef=&status=` (thiết kế §4.6, W11). Bỏ qua `status`
 * trên URL (ai cũng sửa được) — chỉ tin trạng thái từ API, có được sau IPN.
 */
export function PaymentResultPage() {
  const [params] = useSearchParams()
  const txnRef = params.get('txnRef')?.trim() || null
  const query = usePaymentStatus(txnRef)

  const viewBookings = (primary: boolean) => (
    <Button asChild variant={primary ? 'primary' : 'secondary'}>
      <Link to={BOOKINGS}>{t.viewBookings}</Link>
    </Button>
  )

  let content
  if (!txnRef) {
    content = (
      <PaymentOutcome
        tone="waiting"
        title={t.invalidTitle}
        body={t.invalidBody}
        actions={viewBookings(true)}
      />
    )
  } else if (query.isError) {
    content = (
      <div className="flex max-w-xl flex-col gap-4">
        <h1 className="text-2xl font-extrabold text-foreground">{t.errorTitle}</h1>
        <ErrorState error={query.error} onRetry={() => query.refetch()} />
      </div>
    )
  } else if (
    !query.data ||
    (query.data.status === 'Pending' && !query.timedOut && !isPaymentExpired(query.data))
  ) {
    content = (
      <section role="status" aria-live="polite" className="flex max-w-xl flex-col gap-4">
        <CircleNotchIcon
          size={32}
          aria-hidden="true"
          className="text-primary motion-safe:animate-spin"
        />
        <h1 className="text-2xl font-extrabold text-foreground">{t.pendingTitle}</h1>
        <p className="text-muted-foreground">{t.pendingBody}</p>
      </section>
    )
  } else {
    const p = query.data
    const retry = (
      <Button asChild>
        <Link to={`/bookings/${p.bookingId}/thanh-toan`}>{t.retry}</Link>
      </Button>
    )
    if (p.status === 'Succeeded' && p.outcome === 'CreditedToWallet') {
      // Tiền về sau khi chỗ giữ đã mất (C1): đã cộng vào ví, lịch KHÔNG được thanh toán.
      const status = p.bookingStatus ? strings.student.status[p.bookingStatus] : null
      content = (
        <PaymentOutcome
          tone="waiting"
          title={t.creditedTitle}
          body={
            <>
              {format(t.creditedBody, { amount: formatVnd(p.amount) })}
              {status && (
                <span className="mt-2 block text-sm text-muted-foreground">
                  {format(t.creditedStatus, { status })}
                </span>
              )}
            </>
          }
          txnRef={p.txnRef}
          actions={
            <>
              <RebookLink tutorId={p.tutorId} />
              <Button asChild variant="secondary">
                <Link to="/vi">{t.viewWallet}</Link>
              </Button>
            </>
          }
        />
      )
    } else if (p.status === 'Succeeded') {
      content = (
        <PaymentOutcome
          tone="success"
          title={t.successTitle}
          body={
            <>
              {format(t.successBody, { amount: formatVnd(p.amount) })}
              {discountOf(p) > 0 && p.couponCode && (
                <span className="mt-2 block text-sm text-muted-foreground">
                  {format(t.couponSaved, { code: p.couponCode, amount: formatVnd(discountOf(p)) })}
                </span>
              )}
            </>
          }
          txnRef={p.txnRef}
          actions={
            <>
              <Button asChild>
                <Link to={`/bookings/${p.bookingId}`}>{t.viewBooking}</Link>
              </Button>
              {viewBookings(false)}
            </>
          }
        />
      )
    } else if (p.status === 'Failed') {
      const reason = p.responseCode ? t.responseCodes[p.responseCode] : undefined
      content = (
        <PaymentOutcome
          tone="failed"
          title={t.failedTitle}
          body={reason ? `${reason} ${t.failedBody}` : t.failedBody}
          txnRef={p.txnRef}
          actions={
            <>
              {retry}
              {viewBookings(false)}
            </>
          }
        />
      )
    } else if (isPaymentExpired(p)) {
      content = (
        <PaymentOutcome
          tone="waiting"
          title={t.expiredTitle}
          body={t.expiredBody}
          txnRef={p.txnRef}
          actions={
            <>
              {retry}
              {viewBookings(false)}
            </>
          }
        />
      )
    } else {
      content = (
        <PaymentOutcome
          tone="waiting"
          title={t.timeoutTitle}
          body={t.timeoutBody}
          txnRef={p.txnRef}
          actions={viewBookings(true)}
        />
      )
    }
  }

  return <div className="py-4 md:py-8">{content}</div>
}
