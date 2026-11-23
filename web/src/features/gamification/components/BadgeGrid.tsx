import {
  ChalkboardTeacherIcon,
  ChatTextIcon,
  FileArrowUpIcon,
  FlagIcon,
  LockSimpleIcon,
  MedalIcon,
  StackIcon,
  SwordIcon,
  TrophyIcon,
  type Icon,
} from '@phosphor-icons/react'

import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { Badge } from '../queries'

const t = strings.gamification.badges

/** Biểu tượng theo mã trong `BadgeCatalog` (backend); mã lạ dùng huy chương chung. */
const BADGE_ICONS: Record<string, Icon> = {
  first_session: FlagIcon,
  five_sessions: StackIcon,
  first_review: ChatTextIcon,
  first_submission: FileArrowUpIcon,
  high_scorer: TrophyIcon,
  tutor_first_session: ChalkboardTeacherIcon,
  tutor_ten_sessions: MedalIcon,
  first_battle_win: SwordIcon,
}

function badgeIcon(code: string): Icon {
  return BADGE_ICONS[code] ?? MedalIcon
}

export function BadgeGridSkeleton() {
  return (
    <ul className="grid gap-3 sm:grid-cols-2">
      {[0, 1, 2, 3].map((i) => (
        <li key={i} className="flex gap-4 rounded-card border border-border bg-surface p-4">
          <Skeleton className="size-11 shrink-0 rounded-full" />
          <div className="flex flex-1 flex-col gap-2">
            <Skeleton className="h-5 w-36" />
            <Skeleton className="h-4 w-full" />
          </div>
        </li>
      ))}
    </ul>
  )
}

/**
 * Lưới huy hiệu: đã đạt ⇒ viền + biểu tượng `primary`, nền `primary-soft`, ngày đạt; chưa đạt ⇒
 * viền đứt nét, biểu tượng mờ, mô tả cách đạt. Chữ không giảm độ mờ để vẫn đạt tương phản AA.
 */
export function BadgeGrid({ badges }: { badges: Badge[] }) {
  return (
    <ul className="grid gap-3 sm:grid-cols-2">
      {badges.map((b) => {
        const BadgeIcon = badgeIcon(b.code)
        return (
          <li
            key={b.code}
            className={cn(
              'flex gap-4 rounded-card border p-4',
              b.earned ? 'border-primary/50 bg-surface' : 'border-dashed border-border bg-surface',
            )}
          >
            <span
              aria-hidden="true"
              className={cn(
                'relative flex size-11 shrink-0 items-center justify-center rounded-full',
                b.earned ? 'bg-primary-soft text-primary' : 'bg-muted text-muted-foreground',
              )}
            >
              <BadgeIcon
                size={24}
                weight={b.earned ? 'duotone' : 'regular'}
                className={b.earned ? undefined : 'opacity-60'}
              />
              {!b.earned && (
                <LockSimpleIcon
                  size={14}
                  weight="bold"
                  className="absolute -right-0.5 -bottom-0.5 rounded-full bg-surface p-0.5 text-muted-foreground"
                />
              )}
            </span>
            <div className="flex min-w-0 flex-1 flex-col gap-1">
              <h3 className="font-sans text-base font-semibold tracking-normal text-foreground">
                {b.name}
              </h3>
              <p className="text-sm text-muted-foreground">{b.description}</p>
              <p
                className={cn(
                  'mt-1 text-xs font-medium tabular-nums',
                  b.earned ? 'text-primary' : 'text-muted-foreground',
                )}
              >
                {b.earned
                  ? b.awardedAt
                    ? format(t.earnedOn, { date: formatDate(b.awardedAt) })
                    : t.earnedLabel
                  : t.notEarned}
              </p>
            </div>
          </li>
        )
      })}
    </ul>
  )
}
