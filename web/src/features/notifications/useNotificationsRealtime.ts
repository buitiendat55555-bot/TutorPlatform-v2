import { useQueryClient } from '@tanstack/react-query'
import { createElement, useCallback } from 'react'
import { useNavigate } from 'react-router'
import { toast } from 'sonner'

import { useAuthState } from '@/features/auth'
import { strings } from '@/lib/i18n/vi'
import { useHub, useHubEvent, useHubReconnected } from '@/lib/realtime'

import { NotificationTypeIcon } from './components/NotificationTypeIcon'
import { keysToInvalidate, notificationPath } from './navigate'
import {
  isRead,
  notificationKeys,
  upsertNotification,
  useMarkNotificationRead,
  type Notification,
} from './queries'
import { hasTypeIcon } from './typeIcons'

/** Bấm một thông báo: đánh dấu đã đọc (nếu chưa) rồi điều hướng theo loại. */
export function useOpenNotification() {
  const navigate = useNavigate()
  const { activeRole } = useAuthState()
  const markRead = useMarkNotificationRead()
  return useCallback(
    (n: Notification) => {
      if (!isRead(n)) markRead.mutate(n.id)
      const path = notificationPath(n, activeRole)
      if (path) void navigate(path)
    },
    [activeRole, markRead, navigate],
  )
}

/**
 * Hub thông báo (W9): mở khi đã đăng nhập (gắn trong khung ứng dụng). `NotificationReceived` ⇒
 * upsert theo `id` + `updatedAt`, toast ngắn có nút "Xem", làm mới cache nghiệp vụ liên quan;
 * `UnreadCountChanged` ⇒ cập nhật badge; nối lại ⇒ làm mới để lấp khoảng hở.
 */
export function useNotificationsRealtime(enabled = true) {
  const queryClient = useQueryClient()
  const open = useOpenNotification()
  const status = useHub('notifications', enabled)

  useHubEvent<[Notification]>('notifications', 'NotificationReceived', (n) => {
    if (!upsertNotification(queryClient, n)) return
    for (const key of keysToInvalidate(n.type, n.data))
      void queryClient.invalidateQueries({ queryKey: key })
    if (!isRead(n)) {
      toast(n.title, {
        id: `notification-${n.id}`,
        description: n.body,
        icon: hasTypeIcon(n.type)
          ? createElement(NotificationTypeIcon, { type: n.type })
          : undefined,
        action: { label: strings.notifications.toastView, onClick: () => open(n) },
      })
    }
  })

  useHubEvent<[number]>('notifications', 'UnreadCountChanged', (count) => {
    queryClient.setQueryData(notificationKeys.unreadCount(), Number(count))
  })

  useHubReconnected('notifications', () => {
    void queryClient.invalidateQueries({ queryKey: notificationKeys.all })
    void queryClient.invalidateQueries({ queryKey: ['bookings'] })
    void queryClient.invalidateQueries({ queryKey: ['wallet'] })
  })

  return status
}
