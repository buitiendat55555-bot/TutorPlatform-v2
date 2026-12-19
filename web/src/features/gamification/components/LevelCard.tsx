import { Skeleton } from '@/components/ui/skeleton'
import { formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { LevelProgress } from '../queries'

const t = strings.gamification.level

export function LevelCardSkeleton() {
  return (
    <div className="overflow-hidden rounded-card border border-border bg-surface">
      <div className="h-1 bg-border" />
      <div className="flex flex-col gap-4 p-6">
        <Skeleton className="h-3 w-32" />
        <Skeleton className="h-10 w-40" />
        <Skeleton className="h-3 w-full" />
        <Skeleton className="h-4 w-64 max-w-full" />
      </div>
    </div>
  )
}

/**
 * Thẻ cấp độ: cùng ngôn ngữ với thẻ số dư ví (vạch `primary` 4px, số lớn đậm `font-display`). Thanh tiến độ là
 * `role="progressbar"` với giá trị XP thật trong cấp (không phải %), để trình đọc màn hình đọc đúng.
 */
export function LevelCard({ progress: p }: { progress: LevelProgress }) {
  const next = p.level + 1
  const progressLabel = format(t.progressLabel, { next })
  const valueText = format(t.progressValue, {
    into: formatNumber(p.into),
    width: formatNumber(p.width),
  })
  return (
    <section
      aria-labelledby="level-title"
      className="overflow-hidden rounded-card border border-border bg-surface"
    >
      <div aria-hidden="true" className="h-1 bg-primary" />
      <div className="flex flex-col gap-5 p-5 sm:p-6">
        <div className="flex flex-wrap items-end justify-between gap-x-8 gap-y-3">
          <div>
            <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
              {t.label}
            </p>
            <h2
              id="level-title"
              className="mt-2 font-display text-3xl font-extrabold text-foreground md:text-4xl"
            >
              {format(t.value, { level: p.level })}
            </h2>
          </div>
          <dl className="text-left sm:text-right">
            <dt className="text-sm text-muted-foreground">{t.totalXpLabel}</dt>
            <dd className="text-xl font-semibold text-foreground tabular-nums">
              {format(t.totalXp, { xp: formatNumber(p.totalXp) })}
            </dd>
          </dl>
        </div>

        <div className="flex flex-col gap-2 border-t border-border pt-4">
          <div className="flex items-baseline justify-between gap-3 text-sm">
            <span id="level-progress-label" className="font-medium text-foreground">
              {progressLabel}
            </span>
            <span className="text-muted-foreground tabular-nums">{valueText}</span>
          </div>
          <div
            role="progressbar"
            aria-labelledby="level-progress-label"
            aria-valuemin={0}
            aria-valuemax={p.width}
            aria-valuenow={p.into}
            aria-valuetext={valueText}
            className="h-2.5 overflow-hidden rounded-full bg-primary-soft"
          >
            <div
              className="h-full rounded-full bg-primary transition-[width] duration-200 ease-[cubic-bezier(0.2,0.8,0.2,1)] motion-reduce:transition-none"
              style={{ width: `${p.percent}%` }}
            />
          </div>
          <p className="text-sm text-muted-foreground">
            {format(t.remaining, { remaining: formatNumber(p.remaining), next })}{' '}
            {p.totalXp === 0 && t.howTo}
          </p>
        </div>
      </div>
    </section>
  )
}
