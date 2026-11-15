import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Textarea } from '@/components/ui/textarea'
import { applyServerErrors } from '@/lib/forms'
import { formatDecimal } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { useGradeAssignment, type Assignment } from '../queries'
import { parseScoreInput, toScore } from '../rules'
import { gradeSchema, type GradeValues } from '../schemas'

const t = strings.assignments.grade

/**
 * Form chấm điểm cuối của gia sư: điểm 0–10 bước 0,5 (nhận cả "8,5" và "8.5") + nhận xét tuỳ chọn.
 * Có nút điền nhanh điểm AI gợi ý — gia sư vẫn tự quyết.
 */
export function GradeForm({ assignment: a }: { assignment: Assignment }) {
  const grade = useGradeAssignment(a.id)
  const max = toScore(a.maxScore) ?? 10
  const aiScore = toScore(a.aiScore)
  const schema = useMemo(() => gradeSchema(max), [max])
  const {
    register,
    handleSubmit,
    setValue,
    setError,
    formState: { errors },
  } = useForm<GradeValues>({
    resolver: zodResolver(schema),
    defaultValues: { score: '', feedback: '' },
  })

  const onSubmit = handleSubmit((values) =>
    grade.mutate(
      { score: parseScoreInput(values.score), feedback: values.feedback || null },
      {
        onSuccess: () => toast.success(t.success),
        onError: (error) => applyServerErrors(error, setError, ['score', 'feedback']),
      },
    ),
  )

  const fieldError = isApiError(grade.error) && Boolean(grade.error.errors)
  return (
    <section
      aria-labelledby="grade-title"
      className="flex flex-col gap-4 rounded-card border border-border bg-surface p-5"
    >
      <div>
        <h2
          id="grade-title"
          className="font-sans text-base font-semibold tracking-normal text-foreground"
        >
          {t.title}
        </h2>
        <p className="mt-1 text-sm text-muted-foreground">{format(t.description, { max })}</p>
      </div>
      <form noValidate onSubmit={onSubmit} className="flex flex-col gap-4">
        {grade.isError && !fieldError && <InlineAlert>{getErrorMessage(grade.error)}</InlineAlert>}
        <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
          <FormField label={t.score} error={errors.score?.message} hint={t.scoreHint}>
            <Input
              inputMode="decimal"
              autoComplete="off"
              className="w-full tabular-nums sm:w-32"
              {...register('score')}
            />
          </FormField>
          {aiScore !== null && (
            <Button
              type="button"
              variant="ghost"
              size="sm"
              className="self-start sm:mb-7 sm:self-end"
              onClick={() =>
                setValue('score', formatDecimal(aiScore), {
                  shouldValidate: true,
                })
              }
            >
              {format(t.useAi, { score: formatDecimal(aiScore) })}
            </Button>
          )}
        </div>
        <FormField label={t.feedback} error={errors.feedback?.message}>
          <Textarea rows={4} placeholder={t.feedbackPlaceholder} {...register('feedback')} />
        </FormField>
        <Button type="submit" disabled={grade.isPending} className="self-start">
          {grade.isPending ? t.submitting : t.submit}
        </Button>
      </form>
    </section>
  )
}
