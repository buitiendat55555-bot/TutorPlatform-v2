import { DateTime } from '@/components/DateTime'
import { Skeleton } from '@/components/ui/skeleton'
import { formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { xpKindLabel } from '../labels'
import type { RecentXp } from '../queries'

const t = strings.gamification.recent

export function RecentXpSkeleton() {
  return (
    <div className="rounded-card border border-border bg-surface">
      {[0, 1, 2].map((i) => (
        <div
          key={i}
          className="flex justify-between gap-4 border-b border-border p-4 last:border-0"
        >
          <div className="flex flex-col gap-2">
            <Skeleton className="h-5 w-40" />
            <Skeleton className="h-4 w-28" />
          </div>
          <Skeleton className="h-5 w-16" />
        </div>
      ))}
    </div>
  )
}

/** Dòng cộng điểm: nhãn hoạt động, ngày giờ VN, số điểm `primary` căn phải. */
export function RecentXpList({ items }: { items: RecentXp[] }) {
  return (
    <ul className="rounded-card border border-border bg-surface">
      {items.map((r, i) => (
        <li
          key={`${r.createdAt}-${i}`}
          className="flex items-center justify-between gap-4 border-b border-border px-4 py-3 last:border-0"
        >
          <div className="flex min-w-0 flex-col gap-0.5">
            <span className="text-sm font-medium text-foreground">{xpKindLabel(r.kind)}</span>
            <DateTime value={r.createdAt} className="text-xs text-muted-foreground tabular-nums" />
          </div>
          <span className="shrink-0 text-sm font-semibold text-primary tabular-nums">
            {format(t.points, { points: formatNumber(Number(r.points)) })}
          </span>
        </li>
      ))}
    </ul>
  )
}
