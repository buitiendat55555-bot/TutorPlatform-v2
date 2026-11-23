import { MedalIcon } from '@phosphor-icons/react'
import { Link } from 'react-router'

import { cn } from '@/lib/cn'
import { formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { ACHIEVEMENTS_PATH } from '../paths'
import { useMyGamification } from '../queries'

const t = strings.gamification.chip

/**
 * Chip nhỏ "Cấp N · X XP" ở chân sidebar, dẫn tới /thanh-tich. Đang tải hoặc lỗi ⇒ không hiện gì
 * (thông tin phụ, không chiếm chỗ hay báo lỗi ở mọi trang).
 */
export function LevelChip({ className }: { className?: string }) {
  const q = useMyGamification()
  if (!q.data) return null
  const vars = { level: Number(q.data.level), xp: formatNumber(Number(q.data.totalXp)) }
  return (
    <Link
      to={ACHIEVEMENTS_PATH}
      aria-label={format(t.label, vars)}
      className={cn(
        'inline-flex min-h-8 items-center gap-1.5 self-start rounded-full border border-border px-2.5 text-xs font-medium text-foreground tabular-nums transition-colors hover:border-primary/50 hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
        className,
      )}
    >
      <MedalIcon size={16} weight="duotone" aria-hidden="true" className="text-primary" />
      {format(t.text, vars)}
    </Link>
  )
}
