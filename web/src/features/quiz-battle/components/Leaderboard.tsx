import { useState } from 'react'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { Pagination } from '@/components/Pagination'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { cn } from '@/lib/cn'
import { formatNumber } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import { useLeaderboard } from '../queries'
import type { LeaderboardPeriod } from '../types'

const t = strings.quizBattle.leaderboard

function LeaderboardSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col">
      <span className="sr-only">{t.loading}</span>
      {[0, 1, 2, 3, 4].map((i) => (
        <div
          key={i}
          className="flex items-center gap-3 border-b border-border py-3 last:border-b-0"
        >
          <Skeleton className="h-6 w-6" />
          <Skeleton className="h-5 flex-1" />
          <Skeleton className="h-5 w-12" />
        </div>
      ))}
    </div>
  )
}

/** Bảng xếp hạng tuần / tất cả; hàng của mình nền `primary-soft` + nhãn "Bạn". */
export function Leaderboard() {
  const [period, setPeriod] = useState<LeaderboardPeriod>('week')
  const [page, setPage] = useState(1)
  const q = useLeaderboard(period, page)

  let body
  if (q.isPending) body = <LeaderboardSkeleton />
  else if (q.isError)
    body = <ErrorState error={q.error} title={t.errorTitle} onRetry={() => q.refetch()} />
  else if (q.data.items.length === 0)
    body = (
      <EmptyState
        title={t.emptyTitle}
        description={t.emptyBody}
        className="border-0 px-0 py-6"
        illustration={<span aria-hidden="true" />}
      />
    )
  else
    body = (
      <div className={cn('flex flex-col gap-4', q.isPlaceholderData && 'opacity-60')}>
        <table className="w-full border-collapse text-left">
          <caption className="sr-only">{t.caption}</caption>
          <thead>
            <tr className="border-b border-border text-xs tracking-wide text-muted-foreground uppercase">
              <th scope="col" className="w-12 py-2 pr-2 font-medium">
                {t.rank}
              </th>
              <th scope="col" className="w-full py-2 pr-2 font-medium">
                {t.player}
              </th>
              <th scope="col" className="py-2 pr-2 text-right font-medium">
                {t.wins}
              </th>
              <th scope="col" className="py-2 pr-2 text-right font-medium max-sm:hidden">
                {t.matches}
              </th>
              <th scope="col" className="py-2 text-right font-medium">
                {t.score}
              </th>
            </tr>
          </thead>
          <tbody>
            {q.data.items.map((e) => (
              <tr
                key={`${e.rank}-${e.displayName}`}
                aria-current={e.isMe ? 'true' : undefined}
                className={cn(
                  'border-b border-border text-sm last:border-b-0',
                  e.isMe && 'bg-primary-soft',
                )}
              >
                <td
                  className={cn(
                    'py-3 pr-2 pl-1 font-display text-lg font-bold tabular-nums',
                    Number(e.rank) <= 3 ? 'text-primary' : 'text-muted-foreground',
                  )}
                >
                  {Number(e.rank)}
                </td>
                <th scope="row" className="max-w-0 py-3 pr-2 font-normal">
                  <span className="block truncate font-medium text-foreground">
                    {e.displayName}
                  </span>
                  {e.isMe && <span className="text-xs font-semibold text-primary">{t.me}</span>}
                </th>
                <td className="py-3 pr-2 text-right text-foreground tabular-nums">
                  {formatNumber(Number(e.wins))}
                </td>
                <td className="py-3 pr-2 text-right text-muted-foreground tabular-nums max-sm:hidden">
                  {formatNumber(Number(e.matches))}
                </td>
                <td className="py-3 pr-1 text-right font-medium text-foreground tabular-nums">
                  {formatNumber(Number(e.totalScore))}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
        <Pagination
          page={Number(q.data.page)}
          pageSize={Number(q.data.pageSize)}
          totalCount={Number(q.data.totalCount)}
          onPageChange={setPage}
        />
      </div>
    )

  return (
    <section
      aria-labelledby="qb-leaderboard"
      className="rounded-card border border-border bg-surface p-5"
    >
      <h2 id="qb-leaderboard" className="font-display text-xl font-extrabold text-foreground">
        {t.title}
      </h2>
      <Tabs
        value={period}
        onValueChange={(v) => {
          setPeriod(v as LeaderboardPeriod)
          setPage(1)
        }}
        className="mt-3 gap-4"
      >
        <TabsList aria-label={t.title}>
          <TabsTrigger value="week">{t.week}</TabsTrigger>
          <TabsTrigger value="all">{t.all}</TabsTrigger>
        </TabsList>
        <TabsContent value="week">{body}</TabsContent>
        <TabsContent value="all">{body}</TabsContent>
      </Tabs>
    </section>
  )
}
