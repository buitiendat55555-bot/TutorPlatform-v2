import { ArrowRightIcon, BellIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'

import { Button } from '@/components/ui/button'
import { Popover, PopoverContent, PopoverTrigger } from '@/components/ui/popover'
import { Skeleton } from '@/components/ui/skeleton'
import { ErrorState } from '@/components/ErrorState'
import { format, strings } from '@/lib/i18n/vi'

import { useMarkAllNotificationsRead, useNotifications, useUnreadCount } from '../queries'
import { useOpenNotification } from '../useNotificationsRealtime'

import { NotificationItem } from './NotificationItem'

const t = strings.notifications.bell
const POPOVER_ITEMS = 10

/**
 * Chuông thông báo (thiết kế §2.2, §4.15): số chưa đọc chữ 12px `tabular-nums` cạnh chuông (không
 * huy hiệu đỏ tròn to); popover 380px liệt kê 10 mục mới nhất, đánh dấu đã đọc hết, "Xem tất cả".
 */
export function NotificationBell() {
  const [open, setOpen] = useState(false)
  const unread = useUnreadCount()
  const list = useNotifications(false, open)
  const markAll = useMarkAllNotificationsRead()
  const openNotification = useOpenNotification()
  const count = unread.data ?? 0
  const items = list.data?.pages[0]?.items.slice(0, POPOVER_ITEMS) ?? []

  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <Button
          variant="ghost"
          className="relative min-w-11 gap-1 px-2.5 md:min-w-10"
          aria-label={count > 0 ? format(t.labelUnread, { count }) : t.label}
        >
          <BellIcon size={22} aria-hidden="true" />
          {count > 0 && (
            <span aria-hidden="true" className="flex items-center gap-1">
              <span className="size-1.5 rounded-full bg-highlight" />
              <span className="text-xs font-semibold text-foreground tabular-nums">
                {count > 99 ? '99+' : count}
              </span>
            </span>
          )}
        </Button>
      </PopoverTrigger>
      <PopoverContent
        align="end"
        className="flex max-h-[min(32rem,80dvh)] w-[min(380px,calc(100vw-2rem))] flex-col gap-0 p-0"
      >
        <div className="flex items-center justify-between gap-3 border-b border-border px-4 py-3">
          <h2 className="font-sans text-base font-semibold tracking-normal">{t.title}</h2>
          {count > 0 && (
            <Button
              variant="link"
              size="sm"
              className="h-auto min-h-0 text-sm"
              disabled={markAll.isPending}
              onClick={() => markAll.mutate()}
            >
              {t.markAll}
            </Button>
          )}
        </div>
        <div className="min-h-0 flex-1 overflow-y-auto p-1.5">
          {list.isPending ? (
            <div role="status" className="flex flex-col gap-3 p-3">
              <span className="sr-only">{strings.common.states.loading}</span>
              {[0, 1, 2].map((i) => (
                <div key={i} className="flex gap-3">
                  <Skeleton className="mt-1.5 size-2 rounded-full" />
                  <div className="flex flex-1 flex-col gap-1.5">
                    <Skeleton className="h-4 w-3/4" />
                    <Skeleton className="h-3 w-full" />
                  </div>
                </div>
              ))}
            </div>
          ) : list.isError ? (
            <ErrorState
              error={list.error}
              onRetry={() => list.refetch()}
              className="m-2 border-0 p-3"
            />
          ) : items.length === 0 ? (
            <p className="px-3 py-8 text-center text-sm text-muted-foreground">{t.empty}</p>
          ) : (
            <ul className="flex flex-col">
              {items.map((n) => (
                <li key={n.id}>
                  <NotificationItem
                    compact
                    notification={n}
                    onOpen={(x) => {
                      setOpen(false)
                      openNotification(x)
                    }}
                  />
                </li>
              ))}
            </ul>
          )}
        </div>
        <div className="border-t border-border p-1.5">
          <Link
            to="/thong-bao"
            onClick={() => setOpen(false)}
            className="flex min-h-11 items-center gap-2 rounded-control px-3 text-sm font-medium text-primary hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
          >
            {t.seeAll}
            <ArrowRightIcon size={16} aria-hidden="true" />
          </Link>
        </div>
      </PopoverContent>
    </Popover>
  )
}
