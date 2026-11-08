import { useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { Switch } from '@/components/ui/switch'
import { strings } from '@/lib/i18n/vi'

import { NotificationItem } from '../components/NotificationItem'
import { useMarkAllNotificationsRead, useNotifications, useUnreadCount } from '../queries'
import { useOpenNotification } from '../useNotificationsRealtime'

const t = strings.notifications.page

function ListSkeleton() {
  return (
    <div role="status" className="flex flex-col gap-5 p-4">
      <span className="sr-only">{strings.common.states.loading}</span>
      {[0, 1, 2, 3, 4].map((i) => (
        <div key={i} className="flex gap-3">
          <Skeleton className="mt-1.5 size-2 rounded-full" />
          <div className="flex flex-1 flex-col gap-2">
            <Skeleton className="h-4 w-1/2" />
            <Skeleton className="h-3 w-5/6" />
          </div>
        </div>
      ))}
    </div>
  )
}

/** Trang `/thong-bao` (thiết kế §4.15): lọc "Chỉ chưa đọc" (lưu trên URL), "Xem thêm" tải trang kế. */
export function NotificationsPage() {
  const [params, setParams] = useSearchParams()
  const unreadOnly = params.get('chua-doc') === '1'
  const list = useNotifications(unreadOnly)
  const unread = useUnreadCount()
  const markAll = useMarkAllNotificationsRead()
  const open = useOpenNotification()
  const items = list.data?.pages.flatMap((p) => p.items) ?? []

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        title={t.title}
        description={t.description}
        actions={
          (unread.data ?? 0) > 0 ? (
            <Button
              variant="secondary"
              disabled={markAll.isPending}
              onClick={() => markAll.mutate()}
            >
              {strings.notifications.bell.markAll}
            </Button>
          ) : undefined
        }
      />

      <div className="flex items-center gap-3">
        <Switch
          id="unread-only"
          checked={unreadOnly}
          onCheckedChange={(v) =>
            setParams(
              (p) => {
                if (v) p.set('chua-doc', '1')
                else p.delete('chua-doc')
                return p
              },
              { replace: true },
            )
          }
        />
        <Label htmlFor="unread-only">{t.unreadOnly}</Label>
      </div>

      {list.isPending ? (
        <div className="rounded-card border border-border bg-surface">
          <ListSkeleton />
        </div>
      ) : list.isError ? (
        <ErrorState error={list.error} title={t.errorTitle} onRetry={() => list.refetch()} />
      ) : items.length === 0 ? (
        <EmptyState
          title={unreadOnly ? t.emptyUnreadTitle : t.emptyTitle}
          description={unreadOnly ? t.emptyUnreadBody : t.emptyBody}
          action={
            unreadOnly ? (
              <Button variant="secondary" onClick={() => setParams({}, { replace: true })}>
                {strings.common.table.clearFilters}
              </Button>
            ) : undefined
          }
        />
      ) : (
        <div className="flex flex-col gap-4">
          <ul className="divide-y divide-border rounded-card border border-border bg-surface p-1.5">
            {items.map((n) => (
              <li key={n.id}>
                <NotificationItem notification={n} onOpen={open} />
              </li>
            ))}
          </ul>
          {list.hasNextPage && (
            <Button
              variant="secondary"
              className="self-start"
              disabled={list.isFetchingNextPage}
              onClick={() => list.fetchNextPage()}
            >
              {list.isFetchingNextPage ? strings.common.states.loading : t.loadMore}
            </Button>
          )}
        </div>
      )}
    </div>
  )
}
