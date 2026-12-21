import { ArrowRightIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { Pagination } from '@/components/Pagination'
import { StatusBadge, type StatusTone } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatDateTime, formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { matchPath } from '../paths'
import { useMyMatches } from '../queries'
import type { MyMatch } from '../types'

const t = strings.quizBattle.history

function badge(m: MyMatch): { tone: StatusTone; label: string } {
  if (m.status === 'Waiting') return { tone: 'warning', label: t.status.Waiting }
  if (m.status === 'InProgress') return { tone: 'primary', label: t.status.InProgress }
  if (m.outcome === 'Win') return { tone: 'success', label: t.outcome.Win }
  if (m.outcome === 'Loss') return { tone: 'danger', label: t.outcome.Loss }
  if (m.outcome === 'Draw') return { tone: 'muted', label: t.outcome.Draw }
  if (m.endReason === 'Expired') return { tone: 'muted', label: t.status.Expired }
  if (m.endReason === 'ServerError') return { tone: 'muted', label: t.status.ServerError }
  return { tone: 'muted', label: t.status.Abandoned }
}

/** "Trận của tôi": mới nhất trước; phòng đang chờ/đang đấu có nút "Vào lại". */
export function MatchHistory({ subjectName }: { subjectName: (key: string | null) => string }) {
  const [page, setPage] = useState(1)
  const q = useMyMatches(page)

  let body
  if (q.isPending)
    body = (
      <div role="status" aria-live="polite">
        <span className="sr-only">{t.loading}</span>
        {[0, 1, 2].map((i) => (
          <div key={i} className="flex flex-col gap-2 border-b border-border py-4 last:border-b-0">
            <Skeleton className="h-5 w-48" />
            <Skeleton className="h-4 w-32" />
          </div>
        ))}
      </div>
    )
  else if (q.isError)
    body = <ErrorState error={q.error} title={t.errorTitle} onRetry={() => q.refetch()} />
  else if (q.data.items.length === 0)
    body = (
      <EmptyState title={t.emptyTitle} description={t.emptyBody} className="border-0 px-0 py-6" />
    )
  else
    body = (
      <div className={cn('flex flex-col gap-4', q.isPlaceholderData && 'opacity-60')}>
        <ul>
          {q.data.items.map((m) => {
            const b = badge(m)
            const open = m.status === 'Waiting' || m.status === 'InProgress'
            const theirs = m.opponentScore === null ? null : Number(m.opponentScore)
            return (
              <li
                key={m.matchId}
                className="flex flex-wrap items-center gap-x-4 gap-y-2 border-b border-border py-4 last:border-b-0"
              >
                <div className="min-w-0 flex-1">
                  <p className="flex flex-wrap items-center gap-2">
                    <span className="truncate font-medium text-foreground">
                      {m.opponent ? format(t.vs, { name: m.opponent.displayName }) : t.noOpponent}
                    </span>
                    <StatusBadge tone={b.tone}>{b.label}</StatusBadge>
                  </p>
                  <p className="mt-0.5 text-sm text-muted-foreground">
                    {subjectName(m.subjectKey)} · {formatDateTime(m.finishedAt ?? m.createdAt)}
                  </p>
                </div>
                {open ? (
                  <Button size="sm" variant="secondary" asChild>
                    <Link
                      to={matchPath(m.matchId)}
                      aria-label={format(t.resumeLabel, { code: m.code })}
                    >
                      {t.resume}
                      <ArrowRightIcon aria-hidden="true" />
                    </Link>
                  </Button>
                ) : m.outcome === null ? null : (
                  <span className="font-display text-lg font-bold text-foreground tabular-nums">
                    {theirs === null
                      ? format(t.scoreAlone, { mine: formatNumber(Number(m.myScore)) })
                      : format(t.score, {
                          mine: formatNumber(Number(m.myScore)),
                          theirs: formatNumber(theirs),
                        })}
                  </span>
                )}
              </li>
            )
          })}
        </ul>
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
      aria-labelledby="qb-history"
      className="rounded-card border border-border bg-surface p-5"
    >
      <h2 id="qb-history" className="font-display text-xl font-extrabold text-foreground">
        {t.title}
      </h2>
      <div className="mt-2">{body}</div>
    </section>
  )
}
