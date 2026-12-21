import { CaretRightIcon } from '@phosphor-icons/react'
import { Link } from 'react-router'

import type { Role } from '@/app/navigation'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatDateTime, formatDecimal } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { assignmentPath } from '../paths'
import type { AssignmentSummary } from '../queries'
import { isOverdue, toScore } from '../rules'
import { AssignmentStatusBadge } from './AssignmentStatusBadge'

const t = strings.assignments.list
const MAX_SCORE = 10

export function AssignmentListSkeleton() {
  return (
    <div role="status" aria-live="polite" className="rounded-card border border-border bg-surface">
      <span className="sr-only">{t.loading}</span>
      {[0, 1, 2, 3].map((i) => (
        <div
          key={i}
          className="flex items-center justify-between gap-4 border-b border-border px-5 py-4 last:border-b-0"
        >
          <div className="flex flex-1 flex-col gap-2">
            <Skeleton className="h-5 w-72 max-w-full" />
            <Skeleton className="h-4 w-52 max-w-full" />
          </div>
          <Skeleton className="h-8 w-14" />
        </div>
      ))}
    </div>
  )
}

/** Điểm bên phải dòng: điểm cuối (đậm) nếu đã chấm, không thì điểm AI gợi ý (chữ phụ). */
function ScoreCell({ a }: { a: AssignmentSummary }) {
  const final = toScore(a.finalScore)
  const ai = toScore(a.aiScore)
  if (final !== null)
    return (
      <div className="text-right">
        <p className="text-xs text-muted-foreground">{t.finalScoreLabel}</p>
        <p className="font-display text-xl font-extrabold text-foreground tabular-nums">
          {format(t.score, { score: formatDecimal(final), max: MAX_SCORE })}
        </p>
      </div>
    )
  if (ai !== null)
    return (
      <div className="text-right">
        <p className="text-xs text-muted-foreground">{t.aiScoreLabel}</p>
        <p className="text-sm font-medium text-muted-foreground tabular-nums">
          {format(t.score, { score: formatDecimal(ai), max: MAX_SCORE })}
        </p>
      </div>
    )
  return null
}

/**
 * Danh sách bài tập dạng sổ: mỗi dòng là một liên kết (cả dòng bấm được), tiêu đề + môn/người,
 * hạn nộp giờ VN (quá hạn ⇒ chữ `danger`), trạng thái, điểm căn phải `tabular-nums`.
 */
export function AssignmentList({
  items,
  role,
  now,
}: {
  items: AssignmentSummary[]
  role: Role
  now: number
}) {
  return (
    <ul className="rounded-card border border-border bg-surface">
      {items.map((a) => {
        const overdue = isOverdue(a, now)
        return (
          <li key={a.id} className="border-b border-border last:border-b-0">
            <Link
              to={assignmentPath(a.id, role)}
              className="group flex items-center gap-4 px-4 py-4 transition-colors hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none focus-visible:ring-inset sm:px-5"
            >
              <div className="flex min-w-0 flex-1 flex-col gap-1.5">
                <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
                  <span className="min-w-0 font-medium break-words text-foreground">{a.title}</span>
                  <AssignmentStatusBadge assignment={a} now={now} />
                </div>
                <p className="text-sm text-muted-foreground">
                  {format(role === 'Tutor' ? t.forStudent : t.fromTutor, {
                    subject: a.subjectName,
                    name: role === 'Tutor' ? a.studentName : a.tutorName,
                  })}
                </p>
                <p
                  className={cn(
                    'text-sm tabular-nums',
                    overdue ? 'font-medium text-danger' : 'text-muted-foreground',
                  )}
                >
                  {format(t.due, { date: formatDateTime(a.dueAt) })}
                  {a.submittedAt && (
                    <span className="text-muted-foreground">
                      {' · '}
                      {format(t.submittedOn, { date: formatDateTime(a.submittedAt) })}
                    </span>
                  )}
                </p>
              </div>
              <ScoreCell a={a} />
              <CaretRightIcon
                size={20}
                aria-hidden="true"
                className="shrink-0 text-muted-foreground group-hover:text-foreground"
              />
            </Link>
          </li>
        )
      })}
    </ul>
  )
}
