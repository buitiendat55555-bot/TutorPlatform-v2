import { ArrowLeftIcon, CalendarBlankIcon, WarningIcon } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { Link, useParams } from 'react-router'

import { isApiError } from '@/api/problem'
import { NotFoundPage } from '@/app/NotFoundPage'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { formatDateTime, formatDecimal, formatLongDate, formatTime } from '@/lib/format'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import { AiGradePanel } from '../components/AiGradePanel'
import { AssignmentStatusBadge } from '../components/AssignmentStatusBadge'
import { GradeForm } from '../components/GradeForm'
import { SubmissionForm } from '../components/SubmissionForm'
import { assignmentsPath, useRouteRole } from '../paths'
import { useAssignment, type Assignment } from '../queries'
import { canGrade, canSubmit, isPastDue, timeLeftParts, toScore } from '../rules'

const t = strings.assignments.detail

function DetailSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-8">
      <span className="sr-only">{t.loading}</span>
      <div className="flex flex-col gap-3">
        <Skeleton className="h-4 w-24" />
        <Skeleton className="h-9 w-96 max-w-full" />
        <Skeleton className="h-5 w-56 max-w-full" />
      </div>
      <div className="grid gap-6 lg:grid-cols-12">
        <div className="flex flex-col gap-4 rounded-card border border-border bg-surface p-5 lg:col-span-8">
          <Skeleton className="h-5 w-32" />
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-4 w-5/6" />
          <Skeleton className="h-40 w-full" />
        </div>
        <div className="flex flex-col gap-6 lg:col-span-4">
          <Skeleton className="h-32 rounded-card" />
          <Skeleton className="h-48 rounded-card" />
        </div>
      </div>
    </div>
  )
}

function Card({ title, id, children }: { title: string; id: string; children: ReactNode }) {
  return (
    <section aria-labelledby={id} className="rounded-card border border-border bg-surface p-5">
      <h2
        id={id}
        className="mb-3 font-sans text-base font-semibold tracking-normal text-foreground"
      >
        {title}
      </h2>
      {children}
    </section>
  )
}

function Warning({ children }: { children: ReactNode }) {
  return (
    <div className="flex gap-3 rounded-control border border-l-2 border-border border-l-danger bg-surface px-4 py-3 text-sm text-foreground">
      <WarningIcon size={20} aria-hidden="true" className="shrink-0 text-danger" />
      <p className="min-w-0">{children}</p>
    </div>
  )
}

function timeLeftText(dueAt: string, now: number): string {
  const { d, h, m } = timeLeftParts(dueAt, now)
  if (d > 0) return format(t.timeLeft.days, { d, h })
  if (h > 0) return format(t.timeLeft.hours, { h, m })
  return format(t.timeLeft.minutes, { m: Math.max(1, m) })
}

function DueCard({ a, now, isTutor }: { a: Assignment; now: number; isTutor: boolean }) {
  const past = isPastDue(a, now)
  let note: ReactNode = null
  if (past && a.status === 'Open')
    note = <Warning>{isTutor ? t.overdueTutor : t.overdueStudent}</Warning>
  else if (past && a.status === 'Submitted' && isTutor)
    note = <p className="text-sm text-muted-foreground">{t.overdueSubmittedTutor}</p>
  return (
    <Card title={t.dueTitle} id="due-title">
      <div className="flex gap-3">
        <CalendarBlankIcon size={20} aria-hidden="true" className="mt-0.5 shrink-0 text-primary" />
        <div className="flex flex-col gap-1">
          <time dateTime={new Date(a.dueAt).toISOString()} className="text-foreground">
            <span className="block text-lg font-semibold tabular-nums">{formatTime(a.dueAt)}</span>
            <span className="block text-sm">{formatLongDate(a.dueAt)}</span>
          </time>
          {!past && a.status !== 'Graded' && (
            <p className="text-sm text-muted-foreground tabular-nums">
              {format(t.dueLeft, { time: timeLeftText(a.dueAt, now) })}
            </p>
          )}
        </div>
      </div>
      {note && <div className="mt-4">{note}</div>}
    </Card>
  )
}

/** Điểm cuối của gia sư: số lớn đậm `font-display` kiểu sổ điểm + nhận xét. Chưa chấm ⇒ một dòng chữ phụ. */
function ScoreCard({ a, isTutor }: { a: Assignment; isTutor: boolean }) {
  const final = toScore(a.finalScore)
  const max = toScore(a.maxScore) ?? 10
  return (
    <section
      aria-labelledby="final-score-title"
      className="overflow-hidden rounded-card border border-border bg-surface"
    >
      {final !== null && <div aria-hidden="true" className="h-1 bg-primary" />}
      <div className="flex flex-col gap-3 p-5">
        <h2
          id="final-score-title"
          className="font-sans text-base font-semibold tracking-normal text-foreground"
        >
          {t.scoreTitle}
        </h2>
        {final === null ? (
          <p className="text-sm text-muted-foreground">
            {isTutor ? t.scorePendingTutor : t.scorePending}
          </p>
        ) : (
          <>
            <p className="flex items-baseline gap-1.5 text-foreground tabular-nums">
              <span className="font-display text-4xl font-extrabold">
                {format(t.scoreValue, { score: formatDecimal(final) })}
              </span>
              <span className="text-base text-muted-foreground">
                {format(t.scoreOutOf, { max })}
              </span>
            </p>
            {a.tutorFeedback && (
              <div className="border-t border-border pt-3">
                <h3 className="mb-1 font-sans text-sm font-medium tracking-normal text-muted-foreground">
                  {t.tutorFeedback}
                </h3>
                <p className="text-sm leading-relaxed whitespace-pre-wrap text-foreground">
                  {a.tutorFeedback}
                </p>
              </div>
            )}
            {a.gradedAt && (
              <p className="text-xs text-muted-foreground tabular-nums">
                {format(t.gradedAt, { date: formatDateTime(a.gradedAt) })}
              </p>
            )}
          </>
        )}
      </div>
    </section>
  )
}

function SubmissionText({ a }: { a: Assignment }) {
  return (
    <div className="flex flex-col gap-2">
      {a.submittedAt && (
        <p className="text-xs text-muted-foreground tabular-nums">
          {format(t.submittedAt, { date: formatDateTime(a.submittedAt) })}
        </p>
      )}
      <p className="rounded-control border border-border bg-background p-4 text-base leading-relaxed break-words whitespace-pre-wrap text-foreground">
        {a.submissionText}
      </p>
    </div>
  )
}

/**
 * Chi tiết bài tập: `/bai-tap/:id` (học viên — đề, nộp/nộp lại, AI chấm sơ bộ, điểm cuối) và
 * `/gia-su-cua-toi/bai-tap/:id` (gia sư — xem bài nộp, AI chấm sơ bộ, chốt điểm cuối). Bài không
 * thuộc mình ⇒ API 404 (chống IDOR) ⇒ trang NotFound.
 */
export function AssignmentDetailPage() {
  const { id = '' } = useParams()
  const role = useRouteRole()
  const isTutor = role === 'Tutor'
  const query = useAssignment(id)
  const now = useNow(30_000)

  if (query.isPending) return <DetailSkeleton />
  if (query.isError) {
    if (isApiError(query.error) && query.error.status === 404) return <NotFoundPage />
    return <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  }

  const a = query.data
  const studentCanSubmit = !isTutor && canSubmit(a, now)

  let submission: ReactNode
  if (studentCanSubmit) submission = <SubmissionForm key={a.submittedAt ?? 'new'} assignment={a} />
  else if (a.submissionText) submission = <SubmissionText a={a} />
  else
    submission = (
      <p className="text-sm text-muted-foreground">
        {isTutor ? t.noSubmissionTutor : t.noSubmissionStudentLate}
      </p>
    )

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        eyebrow={
          <Link
            to={assignmentsPath(role)}
            className="inline-flex min-h-11 items-center gap-1.5 rounded-control hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-0"
          >
            <ArrowLeftIcon size={16} aria-hidden="true" />
            {isTutor ? t.backTutor : t.backStudent}
          </Link>
        }
        title={a.title}
        description={
          <span className="flex flex-wrap items-center gap-x-3 gap-y-2">
            <span>
              {format(isTutor ? t.withStudent : t.withTutor, {
                subject: a.subjectName,
                name: isTutor ? a.studentName : a.tutorName,
              })}
            </span>
            <AssignmentStatusBadge assignment={a} now={now} />
            {/* Trên mobile cột hạn nộp nằm dưới đề bài ⇒ nhắc hạn ngay ở tiêu đề. */}
            <span className="text-sm tabular-nums lg:hidden">
              {format(strings.assignments.list.due, { date: formatDateTime(a.dueAt) })}
            </span>
          </span>
        }
        actions={
          <Button asChild variant="secondary">
            <Link to={`/bookings/${a.bookingId}`}>{t.openBooking}</Link>
          </Button>
        }
      />

      <div className="grid gap-6 lg:grid-cols-12 lg:items-start">
        <div className="flex min-w-0 flex-col gap-6 lg:col-span-8">
          <Card title={t.instructionsTitle} id="instructions-title">
            <p className="max-w-[72ch] text-base leading-relaxed break-words whitespace-pre-wrap text-foreground">
              {a.instructions}
            </p>
            <p className="mt-4 text-xs text-muted-foreground tabular-nums">
              {format(t.assignedOn, { date: formatDateTime(a.createdAt) })}
            </p>
          </Card>

          <Card title={t.submissionTitle} id="submission-title">
            {submission}
          </Card>

          {isTutor && canGrade(a) && <GradeForm assignment={a} />}
        </div>

        <aside className="flex flex-col gap-6 lg:col-span-4">
          <DueCard a={a} now={now} isTutor={isTutor} />
          <ScoreCard a={a} isTutor={isTutor} />
          <AiGradePanel assignment={a} />
        </aside>
      </div>
    </div>
  )
}
