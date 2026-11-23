import type { StatusTone } from '@/components/StatusBadge'
import type { BookingStatus } from '@/features/booking/queries'

import type { Assignment, AssignmentStatus, AssignmentSummary } from './queries'

/**
 * Quy tắc hiển thị — **chỉ để ẩn/hiện nút**; điều kiện thật (hạn nộp, quyền, trạng thái) do API kiểm,
 * lỗi trả về vẫn được hiển thị. Giới hạn độ dài khớp validator backend.
 */
export const LIMITS = {
  title: 200,
  instructions: 4000,
  submission: 8000,
  feedback: 2000,
} as const

export const SCORE_STEP = 0.5

export const ASSIGNMENT_STATUSES: readonly AssignmentStatus[] = ['Open', 'Submitted', 'Graded']

/** Slug lọc trên URL (`?trang-thai=`), tiếng Việt không dấu. */
export const STATUS_SLUG: Record<AssignmentStatus, string> = {
  Open: 'chua-nop',
  Submitted: 'cho-cham',
  Graded: 'da-cham',
}

export function statusFromSlug(slug: string | null): AssignmentStatus | undefined {
  return ASSIGNMENT_STATUSES.find((s) => STATUS_SLUG[s] === slug)
}

/** Số thập phân từ API (có thể là chuỗi) ⇒ number; null giữ null. */
export function toScore(value: number | string | null | undefined): number | null {
  if (value === null || value === undefined || value === '') return null
  const n = Number(value)
  return Number.isFinite(n) ? n : null
}

type DueInfo = Pick<AssignmentSummary, 'status' | 'dueAt'>

export function isPastDue(a: Pick<AssignmentSummary, 'dueAt'>, now: number): boolean {
  return new Date(a.dueAt).getTime() <= now
}

/** Bài chưa nộp mà đã quá hạn ⇒ nhãn "Quá hạn". */
export function isOverdue(a: DueInfo, now: number): boolean {
  return a.status === 'Open' && isPastDue(a, now)
}

export function statusTone(a: DueInfo, now: number): StatusTone {
  if (isOverdue(a, now)) return 'danger'
  if (a.status === 'Submitted') return 'warning'
  if (a.status === 'Graded') return 'success'
  return 'primary'
}

/** Học viên nộp/nộp lại được khi chưa chấm cuối và còn hạn. */
export function canSubmit(a: Assignment, now: number): boolean {
  return a.status !== 'Graded' && !isPastDue(a, now)
}

/** AI chấm sơ bộ: cần bài nộp, chưa chấm cuối. */
export function canAiGrade(a: Assignment): boolean {
  return a.status === 'Submitted' && Boolean(a.submissionText)
}

export function canGrade(a: Assignment): boolean {
  return a.status === 'Submitted'
}

/** Lịch còn nhận bài tập (khớp `assignment.booking_not_active` của backend). */
export function bookingAcceptsAssignments(status: BookingStatus): boolean {
  return status === 'Pending' || status === 'Confirmed' || status === 'Completed'
}

/** "8,5" / "8.5" ⇒ 8.5; chuỗi không phải số ⇒ NaN. */
export function parseScoreInput(raw: string): number {
  const s = raw.trim().replace(',', '.')
  if (!/^\d+(\.\d+)?$/.test(s)) return Number.NaN
  return Number(s)
}

export function isValidScore(n: number, max: number): boolean {
  return Number.isFinite(n) && n >= 0 && n <= max && Number.isInteger(n / SCORE_STEP)
}

/** Còn bao lâu tới hạn: "2 ngày 3 giờ", "5 giờ 10 phút", "12 phút". */
export function timeLeftParts(dueAt: string, now: number): { d: number; h: number; m: number } {
  const ms = Math.max(0, new Date(dueAt).getTime() - now)
  const totalMinutes = Math.floor(ms / 60_000)
  return {
    d: Math.floor(totalMinutes / (60 * 24)),
    h: Math.floor((totalMinutes % (60 * 24)) / 60),
    m: totalMinutes % 60,
  }
}
