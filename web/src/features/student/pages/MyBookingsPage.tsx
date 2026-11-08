import { MagnifyingGlassIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { useMyBookings, type BookingSummary } from '@/features/booking/queries'
import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { strings } from '@/lib/i18n/vi'

import { BookingRow } from '../components/BookingRow'
import { ReviewDialog } from '../components/ReviewDialog'
import {
  BOOKING_TABS,
  ENDED_STATUSES,
  TAB_SLUG,
  tabFromSlug,
  tabStatus,
  type BookingTab,
  type EndedStatus,
} from '../rules'

const t = strings.student.bookings
const PAGE_SIZE = 10
const KEYS = { tab: 'tab', page: 'trang', ended: 'loai' } as const

function ListSkeleton() {
  return (
    <div role="status" aria-live="polite" className="rounded-card border border-border bg-surface">
      <span className="sr-only">{t.loading}</span>
      {[0, 1, 2, 3].map((i) => (
        <div key={i} className="flex gap-4 border-b border-border px-5 py-4 last:border-b-0">
          <Skeleton className="h-[68px] w-14 rounded-control" />
          <div className="flex flex-1 flex-col gap-2 pt-1">
            <Skeleton className="h-5 w-72 max-w-full" />
            <Skeleton className="h-4 w-52 max-w-full" />
          </div>
        </div>
      ))}
    </div>
  )
}

function BookingList({
  items,
  now,
  onReview,
}: {
  items: BookingSummary[]
  now: number
  onReview: (b: BookingSummary) => void
}) {
  return (
    <ul className="rounded-card border border-border bg-surface">
      {items.map((b) => (
        <BookingRow
          key={b.id}
          booking={b}
          now={now}
          as="student"
          action={
            b.status === 'Completed' ? (
              b.hasReview ? (
                <span className="text-sm text-muted-foreground">{t.reviewed}</span>
              ) : (
                <Button size="sm" variant="secondary" onClick={() => onReview(b)}>
                  {t.review}
                </Button>
              )
            ) : null
          }
        />
      ))}
    </ul>
  )
}

/** Lịch đang giữ chỗ chờ thanh toán — hiện phía trên tab "Chờ xác nhận". */
function AwaitingPayment({ now }: { now: number }) {
  const query = useMyBookings({
    as: 'student',
    status: 'AwaitingPayment',
    page: 1,
    pageSize: PAGE_SIZE,
  })
  const items = query.data?.items ?? []
  if (items.length === 0) return null
  return (
    <section aria-labelledby="awaiting-title" className="flex flex-col gap-3">
      <h2
        id="awaiting-title"
        className="font-sans text-sm font-semibold tracking-normal text-foreground"
      >
        {t.awaitingPaymentTitle}
      </h2>
      <ul className="rounded-card border border-warning/60 bg-surface">
        {items.map((b) => (
          <BookingRow
            key={b.id}
            booking={b}
            now={now}
            as="student"
            action={
              <Button asChild size="sm">
                <Link to={`/bookings/${b.id}/thanh-toan`}>{t.pay}</Link>
              </Button>
            }
          />
        ))}
      </ul>
    </section>
  )
}

/** Lịch học `/hoc-vien/lich-hoc` (thiết kế §4.7): tab theo trạng thái ghi vào URL (W12). */
export function MyBookingsPage() {
  const [params, setParams] = useSearchParams()
  const tab = tabFromSlug(params.get(KEYS.tab))
  const endedParam = params.get(KEYS.ended)
  const ended: EndedStatus = ENDED_STATUSES.find((s) => s === endedParam) ?? 'Cancelled'
  const page = Math.max(1, Number.parseInt(params.get(KEYS.page) ?? '1', 10) || 1)
  const now = useNow(30_000)
  const [reviewing, setReviewing] = useState<BookingSummary | null>(null)

  const query = useMyBookings({
    as: 'student',
    status: tabStatus(tab, ended),
    page,
    pageSize: PAGE_SIZE,
  })

  const update = (patch: { tab?: BookingTab; page?: number; ended?: EndedStatus }) => {
    const next = new URLSearchParams()
    const nextTab = patch.tab ?? tab
    if (nextTab !== 'upcoming') next.set(KEYS.tab, TAB_SLUG[nextTab])
    const nextEnded = patch.tab ? 'Cancelled' : (patch.ended ?? ended)
    if (nextTab === 'cancelled' && nextEnded !== 'Cancelled') next.set(KEYS.ended, nextEnded)
    const nextPage = patch.page ?? 1
    if (nextPage > 1) next.set(KEYS.page, String(nextPage))
    setParams(next)
  }

  const findTutor = (
    <Button asChild>
      <Link to="/tim-gia-su">
        <MagnifyingGlassIcon aria-hidden="true" />
        {t.findTutor}
      </Link>
    </Button>
  )

  let body
  if (query.isPending) body = <ListSkeleton />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = (
      <EmptyState
        title={t.empty[tab].title}
        description={t.empty[tab].body}
        action={tab === 'upcoming' || tab === 'pending' ? findTutor : undefined}
      />
    )
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <BookingList items={query.data.items} now={now} onReview={setReviewing} />
        <Pagination
          page={Number(query.data.page)}
          pageSize={Number(query.data.pageSize)}
          totalCount={Number(query.data.totalCount)}
          onPageChange={(p) => update({ page: p })}
        />
      </div>
    )

  return (
    <div className="flex flex-col gap-8">
      <PageHeader title={t.title} description={t.description} actions={findTutor} />
      <Tabs value={tab} onValueChange={(v) => update({ tab: v as BookingTab })}>
        <TabsList aria-label={t.tabsLabel}>
          {BOOKING_TABS.map((key) => (
            <TabsTrigger key={key} value={key}>
              {t.tabs[key]}
            </TabsTrigger>
          ))}
        </TabsList>
        <TabsContent value={tab} className="flex flex-col gap-6">
          {tab === 'pending' && <AwaitingPayment now={now} />}
          {tab === 'cancelled' && (
            <div
              role="radiogroup"
              aria-label={t.cancelledFilterLabel}
              className="flex flex-wrap gap-2"
            >
              {ENDED_STATUSES.map((s) => (
                <button
                  key={s}
                  type="button"
                  role="radio"
                  aria-checked={ended === s}
                  onClick={() => update({ ended: s })}
                  className={cn(
                    'min-h-11 rounded-control border px-3 text-sm font-medium transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-9',
                    ended === s
                      ? 'border-primary bg-primary-soft text-foreground'
                      : 'border-border bg-surface text-muted-foreground hover:border-primary hover:text-foreground',
                  )}
                >
                  {t.cancelledFilters[s]}
                </button>
              ))}
            </div>
          )}
          {body}
        </TabsContent>
      </Tabs>
      {reviewing && (
        <ReviewDialog
          bookingId={reviewing.id}
          tutorName={reviewing.counterpartName}
          open
          onOpenChange={(open) => !open && setReviewing(null)}
        />
      )}
    </div>
  )
}
