import {
  CheckSquareOffsetIcon,
  FileArrowUpIcon,
  MedalIcon,
  NotePencilIcon,
  type Icon,
} from '@phosphor-icons/react'

import type { Notification } from './queries'

/**
 * Biểu tượng riêng cho vài loại thông báo cần nổi bật (huy hiệu, bài tập). Các loại khác giữ
 * dòng chữ thuần như trước.
 */
export const TYPE_ICONS: Partial<Record<Notification['type'], Icon>> = {
  BadgeEarned: MedalIcon,
  AssignmentAssigned: NotePencilIcon,
  AssignmentSubmitted: FileArrowUpIcon,
  AssignmentGraded: CheckSquareOffsetIcon,
}

export function hasTypeIcon(type: Notification['type']): boolean {
  return type in TYPE_ICONS
}
