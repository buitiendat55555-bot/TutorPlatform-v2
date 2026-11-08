import { useNotificationsRealtime } from '../useNotificationsRealtime'

import { NotificationBell } from './NotificationBell'

/** Chuông + kết nối hub thông báo; chỉ gắn khi đã đăng nhập (khung ứng dụng, header công khai). */
export function NotificationCenter() {
  useNotificationsRealtime()
  return <NotificationBell />
}
