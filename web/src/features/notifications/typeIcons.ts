import { MedalIcon, type Icon } from '@phosphor-icons/react'

import type { Notification } from './queries'

/**
 * Biểu tượng riêng cho vài loại thông báo cần nổi bật (hiện chỉ `BadgeEarned`). Các loại khác giữ
 * dòng chữ thuần như trước.
 */
export const TYPE_ICONS: Partial<Record<Notification['type'], Icon>> = {
  BadgeEarned: MedalIcon,
}

export function hasTypeIcon(type: Notification['type']): boolean {
  return type in TYPE_ICONS
}
