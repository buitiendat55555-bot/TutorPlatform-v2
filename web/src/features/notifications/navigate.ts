import type { QueryKey } from '@tanstack/react-query'

import type { Role } from '@/app/navigation'
import { assignmentPath, assignmentsPath } from '@/features/assignments/paths'
import { ACHIEVEMENTS_PATH } from '@/features/gamification/paths'

import type { Notification } from './queries'

/** Đường dẫn khi bấm một thông báo (thiết kế §4.15): theo `type` + id trong `data`. */
export function notificationPath(n: Notification, role: Role | null): string | null {
  const d = n.data ?? {}
  switch (n.type) {
    case 'NewMessage':
      return d.conversationId ? `/tin-nhan/${d.conversationId}` : '/tin-nhan'
    case 'WithdrawalPaid':
    case 'WithdrawalRejected':
      return '/vi/rut-tien'
    case 'TutorProfileApproved':
    case 'TutorProfileRejected':
      return '/gia-su-cua-toi/ho-so'
    case 'PayoutReleased':
      return d.bookingId ? `/bookings/${d.bookingId}` : '/vi'
    case 'DocumentProcessed':
    case 'DocumentFailed':
      return d.bookingId ? `/bookings/${d.bookingId}?tab=tro-giang` : '/tro-giang/tai-lieu'
    case 'BadgeEarned':
      return ACHIEVEMENTS_PATH
    case 'AssignmentAssigned':
    case 'AssignmentSubmitted':
    case 'AssignmentGraded': {
      // Giao/chấm ⇒ học viên; nộp ⇒ gia sư. Theo vai trò đang dùng để mở đúng khu vực route.
      const r =
        role === 'Tutor' || (role === null && n.type === 'AssignmentSubmitted')
          ? 'Tutor'
          : 'Student'
      return d.assignmentId ? assignmentPath(d.assignmentId, r) : assignmentsPath(r)
    }
    case 'DisputeOpened':
    case 'DisputeResolved':
      if (role === 'Admin') return '/quan-tri/khieu-nai'
      return d.bookingId ? `/bookings/${d.bookingId}` : null
    default:
      // Booking*, SessionReminder, SessionAutoCompleted
      if (d.bookingId) return `/bookings/${d.bookingId}`
      return role === 'Tutor' ? '/gia-su-cua-toi/lich-day' : '/hoc-vien/lich-hoc'
  }
}

/**
 * Cache cần làm mới khi nhận thông báo loại này (W9). `NewMessage` còn làm mới lịch sử của đúng
 * hội thoại: hub chat chỉ mở ở màn tin nhắn nên tin đến khi đang ở trang khác không vào cache.
 */
export function keysToInvalidate(
  type: Notification['type'],
  data?: Notification['data'] | null,
): QueryKey[] {
  if (type.startsWith('Booking') || type.startsWith('Session') || type.startsWith('Dispute'))
    return [['bookings'], ['wallet']]
  // Tài liệu trợ giảng xử lý xong/lỗi ⇒ cập nhật trạng thái trong danh sách tài liệu (GĐ7).
  if (type === 'DocumentProcessed' || type === 'DocumentFailed') return [['ai', 'documents']]
  if (type === 'BadgeEarned') return [['gamification']]
  // Bài tập: danh sách + chi tiết; được chấm ⇒ học viên vừa được cộng XP.
  if (type === 'AssignmentGraded') return [['assignments'], ['gamification']]
  if (type === 'AssignmentAssigned' || type === 'AssignmentSubmitted') return [['assignments']]
  if (type === 'PayoutReleased') return [['bookings'], ['wallet']]
  if (type.startsWith('Withdrawal')) return [['wallet'], ['withdrawals']]
  if (type.startsWith('TutorProfile')) return [['tutor-me']]
  if (type === 'NewMessage') {
    const keys: QueryKey[] = [['conversations', 'list']]
    if (data?.conversationId) keys.push(['conversations', 'messages', data.conversationId])
    return keys
  }
  return []
}
