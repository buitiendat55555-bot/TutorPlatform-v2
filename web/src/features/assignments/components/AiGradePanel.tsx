import { PlugsConnectedIcon, SparkleIcon } from '@phosphor-icons/react'
import { toast } from 'sonner'

import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { LocalBadge } from '@/features/ai/components/AiStatusParts'
import { formatDateTime, formatDecimal } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { aiFailure } from '../aiErrors'
import { useAiGradeAssignment, type Assignment } from '../queries'
import { canAiGrade, toScore } from '../rules'

const t = strings.assignments.ai

/**
 * Khối "AI chấm sơ bộ" kiểu trang sổ (viền trái `primary`): nhãn "Chỉ tham khảo",
 * nhãn chạy trên máy, nút chấm, điểm gợi ý + nhận xét. Không đổi trạng thái bài, không thay điểm
 * cuối của gia sư.
 */
export function AiGradePanel({ assignment: a }: { assignment: Assignment }) {
  const grade = useAiGradeAssignment(a.id)
  const score = toScore(a.aiScore)
  const max = toScore(a.maxScore) ?? 10
  const allowed = canAiGrade(a)
  const failure = grade.isError ? aiFailure(grade.error) : null

  const run = () =>
    grade.mutate(undefined, {
      onSuccess: () => toast.success(t.success),
    })

  return (
    <section
      aria-labelledby="ai-grade-title"
      aria-busy={grade.isPending || undefined}
      className="flex flex-col gap-4 rounded-card border border-l-2 border-border border-l-primary bg-surface p-5"
    >
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2
          id="ai-grade-title"
          className="inline-flex items-center gap-2 font-sans text-base font-semibold tracking-normal text-foreground"
        >
          <SparkleIcon size={20} weight="duotone" aria-hidden="true" className="text-primary" />
          {t.title}
        </h2>
        <span className="rounded-control border border-border px-2 py-0.5 text-xs font-medium text-foreground">
          {t.referenceOnly}
        </span>
      </div>
      <p className="text-sm text-muted-foreground">{t.disclaimer}</p>

      {score !== null && (
        <div className="flex flex-col gap-3 border-t border-border pt-4">
          <p
            data-testid="ai-score"
            className="flex items-baseline gap-2 text-foreground tabular-nums"
          >
            <span className="text-sm text-muted-foreground">{t.scoreLabel}</span>
            <span className="font-display text-3xl font-extrabold">{formatDecimal(score)}</span>
            <span className="text-sm text-muted-foreground">{format(t.scoreOutOf, { max })}</span>
          </p>
          {a.aiFeedback && (
            <div>
              <h3 className="mb-1 font-sans text-sm font-medium tracking-normal text-muted-foreground">
                {t.feedback}
              </h3>
              <p className="text-sm leading-relaxed whitespace-pre-wrap text-foreground">
                {a.aiFeedback}
              </p>
            </div>
          )}
          {a.aiGradedAt && (
            <p className="text-xs text-muted-foreground tabular-nums">
              {format(t.gradedAt, { date: formatDateTime(a.aiGradedAt) })}
            </p>
          )}
        </div>
      )}

      {failure &&
        (failure.kind === 'error' ? (
          <InlineAlert>{failure.message}</InlineAlert>
        ) : (
          <div
            role="status"
            className="flex gap-3 rounded-control border border-l-2 border-border border-l-warning bg-surface px-4 py-3 text-sm text-foreground"
          >
            <PlugsConnectedIcon size={20} aria-hidden="true" className="shrink-0 text-warning" />
            <div className="min-w-0">
              {failure.kind === 'offline' && <p className="font-medium">{t.offlineTitle}</p>}
              <p>{failure.message}</p>
            </div>
          </div>
        ))}

      {a.status !== 'Graded' &&
        (allowed ? (
          <div className="flex flex-col gap-2">
            {score === null && !grade.isPending && (
              <p className="text-sm text-muted-foreground">{t.intro}</p>
            )}
            <Button
              variant="secondary"
              onClick={run}
              disabled={grade.isPending}
              className="self-start"
            >
              <SparkleIcon aria-hidden="true" />
              {grade.isPending ? t.running : score === null ? t.run : t.rerun}
            </Button>
            {grade.isPending && (
              <p role="status" className="text-xs text-muted-foreground">
                {t.runningHint}
              </p>
            )}
          </div>
        ) : (
          score === null && <p className="text-sm text-muted-foreground">{t.notSubmitted}</p>
        ))}

      <LocalBadge />
    </section>
  )
}
