import { HardDrivesIcon, PlugsConnectedIcon } from '@phosphor-icons/react'
import type { ReactNode } from 'react'

import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { formatTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { AiStatus } from '../api'
import { quotaState } from '../rules'

const t = strings.ai

/** Nhãn "Chạy trên máy" (thiết kế §1): chữ 12px muted + icon, không nền màu. */
export function LocalBadge({ className }: { className?: string }) {
  return (
    <p className={cn('inline-flex items-center gap-1.5 text-xs text-muted-foreground', className)}>
      <HardDrivesIcon size={16} aria-hidden="true" />
      {t.localBadge}
    </p>
  )
}

/** Dải mảnh khi AI tắt (thiết kế §1 "AI tắt"): viền trái `warning`, nút kiểm tra lại. */
export function AiUnavailableBanner({
  status,
  onRecheck,
  checking,
  extra,
  className,
}: {
  status: AiStatus | undefined
  onRecheck?: () => void
  checking?: boolean
  extra?: ReactNode
  className?: string
}) {
  if (!status || status.available) return null
  return (
    <div
      role="status"
      className={cn(
        'flex flex-col gap-3 rounded-control border border-l-2 border-border border-l-warning bg-surface px-4 py-3 text-sm text-foreground sm:flex-row sm:items-center',
        className,
      )}
    >
      <PlugsConnectedIcon size={20} aria-hidden="true" className="shrink-0 text-warning" />
      <p className="min-w-0 flex-1">
        {status.enabled ? t.unavailable.body : t.unavailable.disabled}
      </p>
      <div className="flex shrink-0 flex-wrap gap-2">
        {extra}
        {onRecheck && status.enabled && (
          <Button variant="secondary" size="sm" onClick={onRecheck} disabled={checking}>
            {t.unavailable.recheck}
          </Button>
        )}
      </div>
    </div>
  )
}

/** "Còn 72/80 câu hỏi hôm nay" — ≤ 10% chữ `warning`; hết ⇒ câu giờ đặt lại. */
export function QuotaMeter({
  status,
  className,
}: {
  status: AiStatus | undefined
  className?: string
}) {
  if (!status) return null
  const q = quotaState(status)
  if (q.exhausted)
    return (
      <p className={cn('text-xs text-warning', className)}>
        {format(t.quota.exhausted, { time: q.resetsAt ? formatTime(q.resetsAt) : '00:00' })}
      </p>
    )
  return (
    <p
      className={cn(
        'text-xs tabular-nums',
        q.low ? 'text-warning' : 'text-muted-foreground',
        className,
      )}
    >
      {format(t.quota.remaining, { remaining: q.remaining, limit: q.limit })}
    </p>
  )
}
