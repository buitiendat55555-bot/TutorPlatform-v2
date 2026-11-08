import { TimerIcon } from '@phosphor-icons/react'
import { useEffect } from 'react'

import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

const t = strings.booking.checkout
const WARNING_MS = 3 * 60_000

function remainingMs(expiresAt: Date, now: number) {
  return Math.max(0, expiresAt.getTime() - now)
}

function mmss(ms: number) {
  const total = Math.ceil(ms / 1000)
  return `${String(Math.floor(total / 60)).padStart(2, '0')}:${String(total % 60).padStart(2, '0')}`
}

/**
 * Đồng hồ giữ chỗ (thiết kế §4.5): `mm:ss`, chuyển màu `warning` khi còn dưới 3 phút; hết giờ ⇒
 * gọi `onExpire`. Không đọc từng giây cho trình đọc màn hình (`role="timer"` mặc định off).
 */
export function HoldCountdown({ expiresAt, onExpire }: { expiresAt: Date; onExpire: () => void }) {
  const now = useNow(1000)
  const left = remainingMs(expiresAt, now)
  useEffect(() => {
    if (left === 0) onExpire()
  }, [left, onExpire])

  return (
    <p
      role="timer"
      aria-label={t.holdLabel}
      className={cn(
        'inline-flex items-center gap-2 rounded-control border px-3 py-1.5 text-sm font-medium tabular-nums',
        left < WARNING_MS
          ? 'border-warning bg-warning/12 text-foreground'
          : 'border-border text-foreground',
      )}
    >
      <TimerIcon
        size={18}
        aria-hidden="true"
        className={left < WARNING_MS ? 'text-warning' : 'text-muted-foreground'}
      />
      {format(t.hold, { time: mmss(left) })}
    </p>
  )
}
