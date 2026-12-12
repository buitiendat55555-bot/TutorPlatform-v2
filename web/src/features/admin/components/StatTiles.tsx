import { Money } from '@/components/Money'
import { Skeleton } from '@/components/ui/skeleton'
import { strings } from '@/lib/i18n/vi'

import type { FinanceSummary } from '../queries'

const t = strings.admin.stats
const KEYS = ['gatewayInflow', 'platformFees', 'escrowHeld', 'releasedToTutors'] as const

/**
 * 4 ô số liệu (thiết kế §4.13): nhãn chữ nhỏ, số đậm `font-display` `tabular-nums`, không icon trong ô màu.
 * Lưới chặt, viền ngăn giữa các ô như một bảng số.
 */
export function StatTiles({ summary }: { summary: FinanceSummary | undefined }) {
  return (
    <dl
      aria-label={t.label}
      aria-busy={!summary}
      className="grid grid-cols-2 overflow-hidden rounded-card border border-border bg-surface lg:grid-cols-4"
    >
      {KEYS.map((k, i) => (
        <div
          key={k}
          className={
            'flex flex-col gap-2 border-border p-4 sm:p-5 ' +
            (i % 2 === 1 ? 'border-l ' : '') +
            (i >= 2 ? 'border-t lg:border-t-0 ' : '') +
            (i === 2 ? 'lg:border-l' : '')
          }
        >
          <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
            {t[k]}
          </dt>
          <dd className="font-display text-xl font-extrabold text-foreground sm:text-2xl">
            {summary ? <Money value={summary[k]} /> : <Skeleton className="h-8 w-28" />}
          </dd>
        </div>
      ))}
    </dl>
  )
}
