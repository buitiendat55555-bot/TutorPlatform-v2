import { ArrowLeftIcon, InfoIcon } from '@phosphor-icons/react'
import { useState, type ReactNode } from 'react'
import { Link, useParams, useSearchParams } from 'react-router'

import { isApiError } from '@/api/problem'
import { NotFoundPage } from '@/app/NotFoundPage'
import { Avatar } from '@/components/Avatar'
import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { StartChatButton } from '@/features/chat'
import { StatusBadge } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { BookingAiPanel } from '@/features/ai'
import { AssignmentBookingCard } from '@/features/assignments'
import { useAuthState } from '@/features/auth'
import { useBooking, type Booking, type BookingSession } from '@/features/booking/queries'
import { ConfirmRejectBar, SessionActions } from '@/features/tutor-dashboard'
import { formatVnd } from '@/lib/format'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import { CancelDialog } from '../components/CancelDialog'
import { DisputeDialog } from '../components/DisputeDialog'
import { ReviewDialog } from '../components/ReviewDialog'
import { SessionTimeline } from '../components/SessionTimeline'
import {
  BOOKING_TONE,
  canReview,
  cancelQuote,
  hasCompletedSession,
  paymentBreakdown,
} from '../rules'

const t = strings.student
const d = t.detail

function DetailSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-8">
      <span className="sr-only">{d.loading}</span>
      <div className="flex flex-col gap-3">
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-9 w-80 max-w-full" />
        <Skeleton className="h-5 w-48" />
      </div>
      <div className="grid gap-6 lg:grid-cols-12">
        <div className="flex flex-col gap-5 rounded-card border border-border bg-surface p-5 lg:col-span-8">
          {[0, 1, 2].map((i) => (
            <div key={i} className="flex gap-4">
              <Skeleton className="size-4 rounded-full" />
              <div className="flex flex-1 flex-col gap-2">
                <Skeleton className="h-5 w-56 max-w-full" />
                <Skeleton className="h-4 w-40" />
              </div>
            </div>
          ))}
        </div>
        <Skeleton className="h-64 rounded-card lg:col-span-4" />
      </div>
    </div>
  )
}

function Card({ title, children }: { title: string; children: ReactNode }) {
  return (
    <section className="rounded-card border border-border bg-surface p-5">
      <h2 className="mb-4 font-sans text-base font-semibold tracking-normal text-foreground">
        {title}
      </h2>
      {children}
    </section>
  )
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="flex items-baseline justify-between gap-4 py-1.5">
      <dt className="shrink-0 text-sm text-muted-foreground">{label}</dt>
      <dd className="text-right text-sm text-foreground">{children}</dd>
    </div>
  )
}

/** Dải thông tin trạng thái ở đầu cột buổi học. */
function StatusNote({ booking, isStudent }: { booking: Booking; isStudent: boolean }) {
  let text: ReactNode
  switch (booking.status) {
    case 'AwaitingPayment':
      text = isStudent ? d.awaitingPaymentInfo : d.awaitingPaymentInfoTutor
      break
    case 'Pending':
      // Gia sư thấy thanh Xác nhận/Từ chối thay cho ghi chú này.
      if (!isStudent) return null
      text = d.pendingInfo
      break
    case 'Rejected':
      text = (
        <>
          {isStudent ? d.rejectedInfo : d.rejectedInfoTutor}
          {booking.rejectionReason && (
            <span className="mt-1 block whitespace-pre-wrap">
              {format(d.cancelReason, { reason: booking.rejectionReason })}
            </span>
          )}
        </>
      )
      break
    case 'Expired':
      text = d.expiredInfo
      break
    case 'Cancelled':
      text = (
        <>
          {booking.cancelledBy === 'Tutor'
            ? d.cancelledByTutor
            : booking.cancelledBy === 'Student' && isStudent
              ? d.cancelledByStudent
              : null}{' '}
          {booking.cancelledAt && (
            <>
              {d.cancelledInfo} <DateTime value={booking.cancelledAt} />.
            </>
          )}
          {booking.cancelReason && (
            <span className="mt-1 block whitespace-pre-wrap">
              {format(d.cancelReason, { reason: booking.cancelReason })}
            </span>
          )}
        </>
      )
      break
    default:
      return null
  }
  return (
    <div className="flex gap-3 rounded-card border border-border bg-muted p-4 text-sm text-foreground">
      <InfoIcon size={20} aria-hidden="true" className="shrink-0 text-primary" />
      <p className="min-w-0">{text}</p>
    </div>
  )
}

/**
 * Chi tiết lịch đặt `/bookings/:id` (thiết kế §4.7), dùng chung học viên và gia sư: hành động
 * theo vai trò của người xem trong lịch (học viên: huỷ, đánh giá, khiếu nại, thanh toán).
 * Lịch không thuộc mình ⇒ API trả 404 (chống IDOR) ⇒ trang NotFound.
 */
export function BookingDetailPage() {
  const { id = '' } = useParams()
  const { user } = useAuthState()
  const query = useBooking(id)
  const now = useNow(30_000)
  const [cancelOpen, setCancelOpen] = useState(false)
  const [reviewOpen, setReviewOpen] = useState(false)
  const [disputing, setDisputing] = useState<BookingSession | null>(null)
  const [searchParams, setSearchParams] = useSearchParams()
  const tab = searchParams.get('tab') === 'tro-giang' ? 'ai' : 'overview'

  if (query.isPending) return <DetailSkeleton />
  if (query.isError) {
    if (isApiError(query.error) && query.error.status === 404) return <NotFoundPage />
    return <ErrorState error={query.error} title={d.errorTitle} onRetry={() => query.refetch()} />
  }

  const b = query.data
  const isStudent = user?.id === b.studentId
  const quote = cancelQuote(b, now)
  const money = paymentBreakdown(b, isStudent)
  const showCancel = isStudent && (quote.allowed || quote.windowPassed)

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        eyebrow={
          <Link
            to={isStudent ? '/hoc-vien/lich-hoc' : '/gia-su-cua-toi/lich-day'}
            className="inline-flex min-h-11 items-center gap-1.5 rounded-control hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-0"
          >
            <ArrowLeftIcon size={16} aria-hidden="true" />
            {isStudent ? d.back : d.backTutor}
          </Link>
        }
        title={format(d.title, { subject: b.subjectName, grade: b.gradeLevelName })}
        description={
          <span className="flex flex-wrap items-center gap-x-3 gap-y-2">
            <span className="inline-flex items-center gap-2">
              {/* Tên đã hiện ngay cạnh ⇒ ảnh là trang trí (không `name`). */}
              <Avatar
                id={isStudent ? b.tutorId : b.studentId}
                src={isStudent ? b.tutorAvatarUrl : b.studentAvatarUrl}
                size="sm"
                className="size-8 rounded-control"
              />
              {isStudent
                ? format(d.withTutor, { name: b.tutorName })
                : format(d.withStudent, { name: b.studentName })}
            </span>
            <StatusBadge tone={BOOKING_TONE[b.status]}>{t.status[b.status]}</StatusBadge>
          </span>
        }
        actions={
          <>
            {isStudent && b.status === 'AwaitingPayment' && (
              <Button asChild>
                <Link to={`/bookings/${b.id}/thanh-toan`}>{d.pay}</Link>
              </Button>
            )}
            {isStudent ? (
              <StartChatButton tutorId={b.tutorId} label={strings.chat.messageTutor} />
            ) : (
              // Gia sư chỉ nhắn được học viên đã thanh toán ít nhất một lịch (backend kiểm lại).
              b.status !== 'AwaitingPayment' &&
              b.status !== 'Expired' && (
                <StartChatButton studentId={b.studentId} label={strings.chat.messageStudent} />
              )
            )}
            {showCancel && (
              <Button variant="secondary" onClick={() => setCancelOpen(true)}>
                {d.cancelTitle}
              </Button>
            )}
          </>
        }
      />

      {!isStudent && b.status === 'Pending' && (
        <ConfirmRejectBar bookingId={b.id} studentName={b.studentName} amount={b.totalAmount} />
      )}

      <Tabs
        value={tab}
        onValueChange={(v) =>
          setSearchParams(v === 'ai' ? { tab: 'tro-giang' } : {}, { replace: true })
        }
      >
        <TabsList>
          <TabsTrigger value="overview">{strings.ai.booking.tabOverview}</TabsTrigger>
          <TabsTrigger value="ai">{strings.ai.booking.tabAi}</TabsTrigger>
        </TabsList>
        <TabsContent value="ai">
          <BookingAiPanel
            bookingId={b.id}
            isTutor={!isStudent}
            sessions={b.sessions.map((s) => ({ id: s.id, startsAt: s.startsAt }))}
          />
        </TabsContent>
        <TabsContent value="overview">
          <div className="grid gap-6 lg:grid-cols-12">
            <section
              aria-labelledby="sessions-title"
              className="flex min-w-0 flex-col gap-5 rounded-card border border-border bg-surface p-5 lg:col-span-8"
            >
              <h2
                id="sessions-title"
                className="font-sans text-base font-semibold tracking-normal text-foreground"
              >
                {d.sessionsTitle}
              </h2>
              <StatusNote booking={b} isStudent={isStudent} />
              <SessionTimeline
                booking={b}
                now={now}
                isStudent={isStudent}
                onDispute={(s) => setDisputing(s)}
                sessionAction={
                  isStudent
                    ? undefined
                    : (s) => <SessionActions booking={b} session={s} now={now} />
                }
              />
            </section>

            <aside className="flex flex-col gap-6 lg:col-span-4">
              <Card title={d.paymentTitle}>
                <dl className="divide-y divide-border">
                  <div className="flex items-baseline justify-between gap-4 pb-3">
                    <dt className="text-sm text-muted-foreground">
                      {money.discount > 0 ? strings.coupons.summary.payable : d.total}
                    </dt>
                    <dd className="font-display text-2xl font-extrabold text-foreground">
                      <Money value={money.total} />
                    </dd>
                  </div>
                  <div className="py-2">
                    {money.discount > 0 && (
                      <>
                        <Row label={d.grossAmount}>
                          <Money value={money.gross} />
                        </Row>
                        <Row
                          label={
                            b.couponCode
                              ? format(strings.coupons.summary.discount, { code: b.couponCode })
                              : strings.coupons.summary.discountGeneric
                          }
                        >
                          <span className="text-success tabular-nums">
                            −{formatVnd(money.discount)}
                          </span>
                        </Row>
                      </>
                    )}
                    {money.held > 0 && (
                      <Row label={d.held}>
                        <Money value={money.held} />
                      </Row>
                    )}
                    {money.released > 0 && (
                      <Row label={d.released}>
                        <Money value={money.released} />
                      </Row>
                    )}
                    {money.refunded > 0 && (
                      <Row label={d.refunded}>
                        <Money value={money.refunded} />
                      </Row>
                    )}
                    <Row label={d.hourlyRate}>
                      <span className="tabular-nums">
                        {format(d.perHour, { rate: formatVnd(b.hourlyRate) })}
                      </span>
                    </Row>
                    <Row label={d.mode}>
                      {d.modes[b.mode]} · {d.type[b.type]}
                    </Row>
                    <Row label={d.createdAt}>
                      <DateTime value={b.createdAt} />
                    </Row>
                  </div>
                </dl>
              </Card>

              <AssignmentBookingCard booking={b} isTutor={!isStudent} />

              {isStudent && (
                <Card title={d.reviewTitle}>
                  {b.hasReview ? (
                    <p className="text-sm text-muted-foreground">{d.reviewDone}</p>
                  ) : canReview(b) ? (
                    <div className="flex flex-col gap-3">
                      <p className="text-sm text-muted-foreground">{d.reviewHint}</p>
                      <Button onClick={() => setReviewOpen(true)} className="self-start">
                        {t.bookings.review}
                      </Button>
                    </div>
                  ) : (
                    <p className="text-sm text-muted-foreground">
                      {hasCompletedSession(b) ? d.reviewDone : d.reviewLocked}
                    </p>
                  )}
                </Card>
              )}
            </aside>
          </div>
        </TabsContent>
      </Tabs>

      {isStudent && (
        <>
          <CancelDialog booking={b} open={cancelOpen} onOpenChange={setCancelOpen} />
          <ReviewDialog
            bookingId={b.id}
            tutorName={b.tutorName}
            open={reviewOpen}
            onOpenChange={setReviewOpen}
          />
          <DisputeDialog
            bookingId={b.id}
            session={disputing}
            onOpenChange={(open) => !open && setDisputing(null)}
          />
        </>
      )}
    </div>
  )
}
