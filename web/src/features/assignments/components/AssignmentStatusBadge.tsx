import { StatusBadge } from '@/components/StatusBadge'
import { strings } from '@/lib/i18n/vi'

import type { AssignmentSummary } from '../queries'
import { isOverdue, statusTone } from '../rules'

const t = strings.assignments.status

/** Trạng thái bài: chữ + chấm màu; chưa nộp mà quá hạn ⇒ "Quá hạn" (tông `danger`). */
export function AssignmentStatusBadge({
  assignment,
  now,
}: {
  assignment: Pick<AssignmentSummary, 'status' | 'dueAt'>
  now: number
}) {
  return (
    <StatusBadge tone={statusTone(assignment, now)}>
      {isOverdue(assignment, now) ? t.overdue : t[assignment.status]}
    </StatusBadge>
  )
}
