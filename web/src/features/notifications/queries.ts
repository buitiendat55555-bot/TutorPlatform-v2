import {
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
  type InfiniteData,
  type QueryClient,
} from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type Notification = components['schemas']['NotificationDto']
type Page = components['schemas']['PagedResultOfNotificationDto']
export type NotificationPages = InfiniteData<Page, number>

export const NOTIFICATION_PAGE_SIZE = 20

export const notificationKeys = {
  all: ['notifications'] as const,
  lists: () => ['notifications', 'list'] as const,
  list: (unreadOnly: boolean) => ['notifications', 'list', { unreadOnly }] as const,
  unreadCount: () => ['notifications', 'unread-count'] as const,
}

/** Danh sách thông báo theo trang 20 mục + "Xem thêm" (W12). Popover dùng chung cache trang đầu. */
export function useNotifications(unreadOnly = false, enabled = true) {
  return useInfiniteQuery({
    enabled,
    queryKey: notificationKeys.list(unreadOnly),
    initialPageParam: 1,
    queryFn: async ({ pageParam, signal }) =>
      (
        await api.GET('/api/notifications', {
          params: {
            query: {
              unreadOnly: unreadOnly || undefined,
              page: pageParam,
              pageSize: NOTIFICATION_PAGE_SIZE,
            },
          },
          signal,
        })
      ).data!,
    getNextPageParam: (last) =>
      Number(last.page) < Number(last.totalPages ?? 0) ? Number(last.page) + 1 : undefined,
  })
}

export function useUnreadCount() {
  return useQuery({
    queryKey: notificationKeys.unreadCount(),
    queryFn: async ({ signal }) =>
      Number((await api.GET('/api/notifications/unread-count', { signal })).data!.count),
  })
}

const time = (iso: string) => Date.parse(iso) || 0

/**
 * Upsert thông báo vào mọi danh sách đang có (hợp đồng realtime §Chống trùng): cùng `id` ⇒ thay
 * khi `updatedAt` mới hơn hoặc bằng, bỏ qua bản cũ hơn. Bản thay được đưa lên đầu (thông báo gộp
 * `NewMessage` đẩy `createdAt` lên). Danh sách "chỉ chưa đọc" bỏ thông báo đã đọc.
 * Trả `false` nếu bản đến cũ hơn bản đang có (bị bỏ qua).
 */
export function upsertNotification(queryClient: QueryClient, incoming: Notification): boolean {
  let accepted = true
  const entries = queryClient.getQueriesData<NotificationPages>({
    queryKey: notificationKeys.lists(),
  })
  for (const [key, data] of entries) {
    if (!data) continue
    const existing = data.pages.flatMap((p) => p.items).find((n) => n.id === incoming.id)
    if (existing && time(incoming.updatedAt) < time(existing.updatedAt)) {
      accepted = false
      continue
    }
    const unreadOnly = (key[2] as { unreadOnly?: boolean } | undefined)?.unreadOnly === true
    const keep = !unreadOnly || !isRead(incoming)
    const pages = data.pages.map((page, index) => {
      const items = page.items.filter((n) => n.id !== incoming.id)
      if (index === 0 && keep) items.unshift(incoming)
      const delta = (keep ? 1 : 0) - (existing ? 1 : 0)
      return { ...page, items, totalCount: Number(page.totalCount) + delta }
    })
    queryClient.setQueryData<NotificationPages>(key, { ...data, pages })
  }
  return accepted
}

export function isRead(n: Notification): boolean {
  return n.isRead ?? n.readAt !== null
}

function markReadLocally(queryClient: QueryClient, id: string | 'all') {
  const now = new Date().toISOString()
  const entries = queryClient.getQueriesData<NotificationPages>({
    queryKey: notificationKeys.lists(),
  })
  for (const [key, data] of entries) {
    if (!data) continue
    queryClient.setQueryData<NotificationPages>(key, {
      ...data,
      pages: data.pages.map((p) => ({
        ...p,
        items: p.items.map((n) =>
          (id === 'all' || n.id === id) && !isRead(n) ? { ...n, isRead: true, readAt: now } : n,
        ),
      })),
    })
  }
}

export function useMarkNotificationRead() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.POST('/api/notifications/{id}/read', { params: { path: { id } } })
    },
    onMutate: (id) => markReadLocally(queryClient, id),
    // Số chưa đọc chính xác đến qua `UnreadCountChanged`; làm mới phòng khi hub đang rớt.
    onSettled: () => queryClient.invalidateQueries({ queryKey: notificationKeys.unreadCount() }),
    meta: { silent: true },
  })
}

export function useMarkAllNotificationsRead() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async () => Number((await api.POST('/api/notifications/read-all')).data!.count),
    onSuccess: (count) => {
      markReadLocally(queryClient, 'all')
      queryClient.setQueryData(notificationKeys.unreadCount(), count)
      void queryClient.invalidateQueries({ queryKey: notificationKeys.list(true) })
    },
  })
}
