import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { format, strings } from '@/lib/i18n/vi'

import { BadgeGrid, BadgeGridSkeleton } from '../components/BadgeGrid'
import { LevelCard, LevelCardSkeleton } from '../components/LevelCard'
import { RecentXpList, RecentXpSkeleton } from '../components/RecentXpList'
import { levelProgress, useMyGamification } from '../queries'

const t = strings.gamification

/**
 * `/thanh-tich` (học viên + gia sư): thẻ cấp độ + tiến độ XP, lưới huy hiệu (gồm cả chưa đạt) và
 * 10 lần cộng điểm gần nhất. Một truy vấn duy nhất `GET /api/gamification/me`.
 */
export function AchievementsPage() {
  const q = useMyGamification()

  let body
  if (q.isPending)
    body = (
      <div role="status" aria-live="polite" className="flex flex-col gap-8">
        <span className="sr-only">{t.loading}</span>
        <LevelCardSkeleton />
        <div className="grid gap-8 lg:grid-cols-[minmax(0,7fr)_minmax(0,5fr)]">
          <BadgeGridSkeleton />
          <RecentXpSkeleton />
        </div>
      </div>
    )
  else if (q.isError)
    body = <ErrorState error={q.error} title={t.errorTitle} onRetry={() => q.refetch()} />
  else {
    const { badges, recent } = q.data
    const earned = badges.filter((b) => b.earned).length
    body = (
      <div className="flex flex-col gap-8">
        <LevelCard progress={levelProgress(q.data)} />
        <div className="grid gap-8 lg:grid-cols-[minmax(0,7fr)_minmax(0,5fr)] lg:items-start">
          <section aria-labelledby="badges-title" className="flex flex-col gap-4">
            <div className="flex items-baseline justify-between gap-3">
              <h2 id="badges-title" className="text-xl font-semibold text-foreground">
                {t.badges.title}
              </h2>
              {badges.length > 0 && (
                <p className="text-sm text-muted-foreground tabular-nums">
                  {format(t.badges.summary, { earned, total: badges.length })}
                </p>
              )}
            </div>
            {badges.length === 0 ? (
              <EmptyState title={t.badges.emptyTitle} description={t.badges.emptyBody} />
            ) : (
              <BadgeGrid badges={badges} />
            )}
          </section>
          <section aria-labelledby="recent-title" className="flex flex-col gap-4">
            <h2 id="recent-title" className="text-xl font-semibold text-foreground">
              {t.recent.title}
            </h2>
            {recent.length === 0 ? (
              <EmptyState title={t.recent.emptyTitle} description={t.recent.emptyBody} />
            ) : (
              <RecentXpList items={recent} />
            )}
          </section>
        </div>
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-8">
      <PageHeader title={t.title} description={t.description} />
      {body}
    </div>
  )
}
