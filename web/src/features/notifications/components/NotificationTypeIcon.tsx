import { cn } from '@/lib/cn'

import type { Notification } from '../queries'
import { TYPE_ICONS } from '../typeIcons'

/** Biểu tượng theo loại thông báo (xem `TYPE_ICONS`); loại không có biểu tượng ⇒ `null`. */
export function NotificationTypeIcon({
  type,
  className,
}: {
  type: Notification['type']
  className?: string
}) {
  const TypeIcon = TYPE_ICONS[type]
  if (!TypeIcon) return null
  return (
    <TypeIcon
      size={16}
      weight="duotone"
      aria-hidden="true"
      data-testid={`notification-icon-${type}`}
      className={cn('shrink-0 text-primary', className)}
    />
  )
}
