import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import type { LiveQuizLeader } from '../types'

const t = strings.guest.quiz

/** Bảng xếp hạng trực tiếp: dòng kẻ vở, hạng 1–3 có ô vàng mai, dòng của mình nền nhấn nhẹ. */
export function GuestLeaderboard({
  leaderboard,
  guestId,
  limit = 10,
}: {
  leaderboard: LiveQuizLeader[]
  guestId: string
  limit?: number
}) {
  const rows = leaderboard.slice(0, limit)
  const me = leaderboard.find((e) => e.userId === guestId)
  const meHidden = me && !rows.includes(me)
  return (
    <section aria-labelledby="guest-board" className="flex flex-col gap-2">
      <h2 id="guest-board" className="font-display text-lg font-bold text-foreground">
        {t.leaderboard}
      </h2>
      <ol className="divide-y divide-border overflow-hidden rounded-card border border-border bg-surface">
        {[...rows, ...(meHidden ? [me] : [])].map((e) => {
          const mine = e.userId === guestId
          return (
            <li
              key={e.userId}
              aria-current={mine ? 'true' : undefined}
              className={cn(
                'flex min-h-12 items-center gap-3 px-4 py-2 transition-colors duration-200',
                mine && 'bg-primary-soft',
              )}
            >
              <span
                className={cn(
                  'flex size-8 shrink-0 items-center justify-center rounded-full text-sm font-bold tabular-nums',
                  e.rank <= 3 && e.score > 0
                    ? 'bg-highlight text-highlight-foreground'
                    : 'bg-muted text-muted-foreground',
                )}
              >
                {e.rank}
              </span>
              <span className="flex min-w-0 flex-1 items-center gap-2">
                <span className="truncate font-medium text-foreground">{e.name}</span>
                {mine && (
                  <span className="shrink-0 rounded-full bg-primary px-2 py-0.5 text-xs font-semibold text-primary-foreground">
                    {t.you}
                  </span>
                )}
              </span>
              <span className="shrink-0 font-semibold text-foreground tabular-nums">
                {format(t.points, { score: e.score })}
              </span>
            </li>
          )
        })}
      </ol>
    </section>
  )
}
