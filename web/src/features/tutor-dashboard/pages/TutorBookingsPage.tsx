import { useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { useMyBookings, type BookingSummary } from '@/features/booking/queries'
import {
  BookingRow,
  ENDED_STATUSES,
  TAB_SLUG,
  tabStatus,
  type BookingTab,
  type EndedStatus,
} from '@/features/student'
import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { strings } from '@/lib/i18n/vi'

import { DecisionButtons } from '../components/ConfirmRejectBar'

const t = strings.tutor.teaching
const sb = strings.student.bookings
const PAGE_SIZE = 10
const KEYS = { tab: 'tab', page: 'trang', ended: 'loai' } as const
/** Gia sư: yêu cầu chờ xác nhận lên đầu (việc cần làm trước). */
const TABS: readonly BookingTab[] = ['pending', 'upcoming', 'completed', 'cancelled']

function tabFrom(slug: string | null): BookingTab {
  return TABS.find((k) => TAB_SLUG[k] === slug) ?? 'pending'
}

export function ListSkeleton({ label }: { label: string }) {
  return (
    <div role="status" aria-live="polite" className="rounded-card border border-border bg-surface">
      <span className="sr-only">{label}</span>
      {[0, 1, 2].map((i) => (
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

/** Danh sách lịch dạy; lịch chờ có sẵn (Từ chối) [Xác nhận] ngay trên dòng. */
export function TeachingList({ items, now }: { items: BookingSummary[]; now: number }) {
  return (
    <ul className="rounded-card border border-border bg-surface">
      {items.map((b) => (
        <BookingRow
          key={b.id}
          booking={b}
          now={now}
          as="tutor"
          action={
            b.status === 'Pending' ? (
              // Giữ hai nút cạnh nhau: khi hàng chật, cả cụm xuống dòng thay vì tách đôi.
              <span className="flex flex-wrap gap-2">
                <DecisionButtons
                  bookingId={b.id}
                  studentName={b.counterpartName}
                  amount={b.totalAmount}
                />
              </span>
            ) : null
          }
        />
      ))}
    </ul>
  )
}

/** Lịch dạy `/gia-su-cua-toi/lich-day` (`as=tutor`): tab theo trạng thái ghi vào URL (W12). */
export function TutorBookingsPage() {
  const [params, setParams] = useSearchParams()
  const tab = tabFrom(params.get(KEYS.tab))
  const endedParam = params.get(KEYS.ended)
  const ended: EndedStatus = ENDED_STATUSES.find((s) => s === endedParam) ?? 'Cancelled'
  const page = Math.max(1, Number.parseInt(params.get(KEYS.page) ?? '1', 10) || 1)
  const now = useNow(30_000)

  const query = useMyBookings({
    as: 'tutor',
    status: tabStatus(tab, ended),
    page,
    pageSize: PAGE_SIZE,
  })

  const update = (patch: { tab?: BookingTab; page?: number; ended?: EndedStatus }) => {
    const next = new URLSearchParams()
    const nextTab = patch.tab ?? tab
    if (nextTab !== 'pending') next.set(KEYS.tab, TAB_SLUG[nextTab])
    const nextEnded = patch.tab ? 'Cancelled' : (patch.ended ?? ended)
    if (nextTab === 'cancelled' && nextEnded !== 'Cancelled') next.set(KEYS.ended, nextEnded)
    const nextPage = patch.page ?? 1
    if (nextPage > 1) next.set(KEYS.page, String(nextPage))
    setParams(next)
  }

  let body
  if (query.isPending) body = <ListSkeleton label={sb.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={sb.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = <EmptyState title={t.empty[tab].title} description={t.empty[tab].body} />
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <TeachingList items={query.data.items} now={now} />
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
      <PageHeader title={t.title} description={t.description} />
      <Tabs value={tab} onValueChange={(v) => update({ tab: v as BookingTab })}>
        <TabsList aria-label={t.tabsLabel}>
          {TABS.map((key) => (
            <TabsTrigger key={key} value={key}>
              {t.tabs[key]}
            </TabsTrigger>
          ))}
        </TabsList>
        <TabsContent value={tab} className="flex flex-col gap-6">
          {tab === 'cancelled' && (
            <div
              role="radiogroup"
              aria-label={sb.cancelledFilterLabel}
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
                  {sb.cancelledFilters[s]}
                </button>
              ))}
            </div>
          )}
          {body}
        </TabsContent>
      </Tabs>
    </div>
  )
}
