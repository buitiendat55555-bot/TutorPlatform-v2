import { DateTime } from '@/components/DateTime'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { isRead, type Notification } from '../queries'
import { NotificationTypeIcon } from './NotificationTypeIcon'

interface NotificationItemProps {
  notification: Notification
  onOpen: (n: Notification) => void
  compact?: boolean
}

/**
 * Một dòng thông báo (thiết kế §4.15): chưa đọc ⇒ chấm `highlight` + tiêu đề đậm; đã đọc ⇒ chữ
 * thường, không chấm. Tiêu đề/nội dung là văn bản thuần từ server, render dạng text.
 */
export function NotificationItem({ notification: n, onOpen, compact }: NotificationItemProps) {
  const unread = !isRead(n)
  return (
    <button
      type="button"
      onClick={() => onOpen(n)}
      className={cn(
        'flex w-full items-start gap-3 rounded-control px-3 text-left transition-colors hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
        compact ? 'py-2.5' : 'py-3.5',
      )}
    >
      <span
        aria-hidden="true"
        className={cn(
          'mt-2 size-2 shrink-0 rounded-full',
          unread ? 'bg-highlight' : 'bg-transparent',
        )}
      />
      <span className="flex min-w-0 flex-1 flex-col gap-0.5">
        <span className="flex items-baseline justify-between gap-3">
          <span
            className={cn(
              'min-w-0 text-sm text-foreground',
              unread ? 'font-semibold' : 'font-normal',
            )}
          >
            {unread && <span className="sr-only">{strings.notifications.page.unread}: </span>}
            <NotificationTypeIcon type={n.type} className="mr-1.5 inline-block align-[-3px]" />
            {n.title}
          </span>
          <DateTime
            value={n.createdAt}
            format="relative"
            className="shrink-0 text-xs text-muted-foreground tabular-nums"
          />
        </span>
        <span
          className={cn(
            'text-sm whitespace-pre-wrap text-muted-foreground',
            compact && 'line-clamp-2',
          )}
        >
          {n.body}
        </span>
      </span>
    </button>
  )
}
