import { CreditCardIcon, WalletIcon, WarningCircleIcon } from '@phosphor-icons/react'
import { useCallback, useState } from 'react'
import { Link, useParams } from 'react-router'

import { getErrorMessage, isApiError } from '@/api/problem'
import { NotFoundPage } from '@/app/NotFoundPage'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'
import { Skeleton } from '@/components/ui/skeleton'
import { BookingSummary } from '@/features/booking/components/BookingSummary'
import { HoldCountdown } from '@/features/booking/components/HoldCountdown'
import { discountOf, payableOf } from '@/features/booking/format'
import { useBooking, type Booking } from '@/features/booking/queries'
import { usePolicy } from '@/features/config/policy'
import { useWallet } from '@/features/wallet/queries'
import { redirectTo } from '@/lib/browser'
import { formatVnd, toMoney } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { PaymentOutcome } from '../components/PaymentOutcome'
import { useCreatePayment, usePayWithWallet } from '../queries'
import { isSafePaymentUrl } from '../safeUrl'

const t = strings.booking.checkout
const r = strings.booking.result
type Method = 'vnpay' | 'wallet'

const cardClass =
  'flex cursor-pointer items-start gap-3 rounded-card border border-border bg-surface p-4 transition-colors has-[[data-state=checked]]:border-2 has-[[data-state=checked]]:border-primary has-[[data-state=checked]]:bg-primary-soft has-[[data-state=checked]]:p-[15px] has-[:disabled]:cursor-not-allowed'

/** Hạn giữ chỗ do backend tính (`paymentExpiresAt`); `null` khi lịch không còn chờ thanh toán. */
function holdExpiresAt(booking: Booking): Date | null {
  return booking.paymentExpiresAt ? new Date(booking.paymentExpiresAt) : null
}

function Summary({ booking }: { booking: Booking }) {
  const first = booking.sessions[0]
  return (
    <BookingSummary
      tutorId={booking.tutorId}
      tutorName={booking.tutorName}
      tutorAvatarUrl={booking.tutorAvatarUrl}
      subjectName={booking.subjectName}
      gradeName={booking.gradeLevelName}
      mode={booking.mode}
      startsAt={first ? new Date(first.startsAt) : null}
      durationMinutes={first ? Number(first.durationMinutes) : 60}
      weeks={booking.sessions.length}
      hourlyRate={toMoney(booking.hourlyRate)}
      totalAmount={toMoney(booking.totalAmount)}
      discountAmount={discountOf(booking)}
      couponCode={booking.couponCode}
    />
  )
}

/** Xác nhận & thanh toán `/bookings/:id/thanh-toan` (thiết kế §4.5, W11). */
export function CheckoutPage() {
  const { id = '' } = useParams()
  const booking = useBooking(id)
  const wallet = useWallet()
  const policy = usePolicy()
  const createPayment = useCreatePayment(id)
  const payWallet = usePayWithWallet(id)
  const [method, setMethod] = useState<Method>('vnpay')
  const [expired, setExpired] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [paidWithWallet, setPaidWithWallet] = useState(false)
  const [mountedAt] = useState(() => Date.now())
  const onExpire = useCallback(() => setExpired(true), [])

  if (booking.isPending) {
    return (
      <div role="status" aria-live="polite" className="flex flex-col gap-6">
        <span className="sr-only">{strings.common.states.loading}</span>
        <Skeleton className="h-9 w-72 max-w-full" />
        <div className="grid gap-8 lg:grid-cols-12">
          <div className="flex flex-col gap-3 lg:col-span-7">
            <Skeleton className="h-24 rounded-card" />
            <Skeleton className="h-24 rounded-card" />
          </div>
          <Skeleton className="h-64 rounded-card lg:col-span-5" />
        </div>
      </div>
    )
  }
  if (booking.isError) {
    if (isApiError(booking.error) && booking.error.status === 404) return <NotFoundPage />
    return (
      <ErrorState error={booking.error} title={t.errorTitle} onRetry={() => booking.refetch()} />
    )
  }

  const b = booking.data
  // Học viên trả số sau giảm giá (ADR 0016); `totalAmount` là giá gốc.
  const total = payableOf(b)
  const available = wallet.data ? toMoney(wallet.data.available) : null
  const walletEnough = available !== null && available >= total
  const viewBookings = (
    <Button asChild variant="secondary">
      <Link to="/hoc-vien/lich-hoc">{r.viewBookings}</Link>
    </Button>
  )

  if (paidWithWallet) {
    return (
      <div className="py-4 md:py-8">
        <PaymentOutcome
          tone="success"
          title={r.successTitle}
          body={format(r.successBody, { amount: formatVnd(total) })}
          actions={
            <>
              <Button asChild>
                <Link to={`/bookings/${b.id}`}>{r.viewBooking}</Link>
              </Button>
              {viewBookings}
            </>
          }
        />
      </div>
    )
  }

  const holdUntil = holdExpiresAt(b)
  const isExpired =
    b.status === 'Expired' ||
    (b.status === 'AwaitingPayment' &&
      (expired || (holdUntil !== null && holdUntil.getTime() <= mountedAt)))
  if (isExpired) {
    return (
      <div className="py-4 md:py-8">
        <PaymentOutcome
          tone="waiting"
          title={t.expiredTitle}
          body={t.expiredBody}
          actions={
            <>
              <Button asChild>
                <Link to={`/dat-lich/${b.tutorId}`}>{t.rebook}</Link>
              </Button>
              {viewBookings}
            </>
          }
        />
      </div>
    )
  }
  if (b.status !== 'AwaitingPayment') {
    const paid = b.status === 'Pending' || b.status === 'Confirmed' || b.status === 'Completed'
    return (
      <div className="py-4 md:py-8">
        <PaymentOutcome
          tone={paid ? 'success' : 'waiting'}
          title={paid ? t.alreadyPaidTitle : t.notPayableTitle}
          body={paid ? t.alreadyPaidBody : t.notPayableBody}
          actions={viewBookings}
        />
      </div>
    )
  }

  const busy = createPayment.isPending || payWallet.isPending || createPayment.isSuccess
  const pay = () => {
    setError(null)
    const onError = (err: unknown) => {
      if (
        isApiError(err) &&
        (err.code === 'payment.booking_expired' || err.code === 'booking.expired')
      ) {
        setExpired(true)
        return
      }
      setError(getErrorMessage(err))
    }
    if (method === 'wallet') {
      payWallet.mutate(undefined, { onSuccess: () => setPaidWithWallet(true), onError })
      return
    }
    createPayment.mutate(undefined, {
      onSuccess: (res) => {
        if (!isSafePaymentUrl(res.paymentUrl)) {
          createPayment.reset()
          setError(t.unsafeUrl)
          return
        }
        redirectTo(res.paymentUrl)
      },
      onError,
    })
  }

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        title={t.title}
        actions={
          holdUntil ? <HoldCountdown expiresAt={holdUntil} onExpire={onExpire} /> : undefined
        }
      />
      <div className="grid gap-8 lg:grid-cols-12">
        <div className="flex min-w-0 flex-col gap-5 lg:col-span-7">
          {error && (
            <div
              role="alert"
              className="flex gap-3 rounded-card border border-danger bg-surface p-4 text-sm text-foreground"
            >
              <WarningCircleIcon size={20} aria-hidden="true" className="shrink-0 text-danger" />
              <p>{error}</p>
            </div>
          )}
          <fieldset className="flex flex-col gap-3">
            <legend className="mb-3 font-display text-xl font-extrabold text-foreground">
              {t.methodLegend}
            </legend>
            <RadioGroup
              value={method}
              onValueChange={(v) => setMethod(v as Method)}
              className="gap-3"
            >
              <Label htmlFor="pay-vnpay" className={cardClass}>
                <RadioGroupItem id="pay-vnpay" value="vnpay" className="mt-0.5" />
                <span className="flex flex-1 flex-col gap-1">
                  <span className="flex items-center gap-2 font-semibold text-foreground">
                    <CreditCardIcon
                      size={20}
                      aria-hidden="true"
                      className="text-muted-foreground"
                    />
                    {t.vnpay}
                  </span>
                  <span className="text-sm font-normal text-muted-foreground">{t.vnpayHint}</span>
                </span>
              </Label>
              <Label htmlFor="pay-wallet" className={cardClass}>
                <RadioGroupItem
                  id="pay-wallet"
                  value="wallet"
                  disabled={!walletEnough}
                  aria-describedby="pay-wallet-note"
                  className="mt-0.5"
                />
                <span className="flex flex-1 flex-col gap-1">
                  <span
                    className={
                      walletEnough
                        ? 'flex items-center gap-2 font-semibold text-foreground'
                        : 'flex items-center gap-2 font-semibold text-muted-foreground'
                    }
                  >
                    <WalletIcon size={20} aria-hidden="true" className="text-muted-foreground" />
                    {available === null
                      ? strings.shell.app.nav.wallet
                      : format(t.wallet, { balance: formatVnd(available) })}
                  </span>
                  <span id="pay-wallet-note" className="text-sm font-normal text-muted-foreground">
                    {wallet.isError
                      ? t.walletUnavailable
                      : available !== null && !walletEnough
                        ? format(t.walletInsufficient, { missing: formatVnd(total - available) })
                        : t.walletHint}
                  </span>
                </span>
              </Label>
            </RadioGroup>
          </fieldset>
          {policy && (
            <p className="text-sm text-muted-foreground">
              {format(t.policy, { hours: policy.freeCancellationHours })}
            </p>
          )}
          <div className="sticky bottom-[calc(4rem+env(safe-area-inset-bottom))] z-20 -mx-4 border-t border-border bg-surface px-4 py-3 sm:-mx-6 sm:px-6 md:static md:mx-0 md:border-0 md:bg-transparent md:p-0">
            <Button onClick={pay} disabled={busy} className="w-full md:ml-auto md:flex md:w-auto">
              {createPayment.isSuccess
                ? t.redirecting
                : busy
                  ? t.paying
                  : format(t.pay, { amount: formatVnd(total) })}
            </Button>
          </div>
        </div>
        <aside className="max-lg:order-first lg:col-span-5">
          <div className="lg:sticky lg:top-20">
            <Summary booking={b} />
          </div>
        </aside>
      </div>
    </div>
  )
}
