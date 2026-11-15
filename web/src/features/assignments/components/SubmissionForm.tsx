import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Textarea } from '@/components/ui/textarea'
import { applyServerErrors } from '@/lib/forms'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { useSubmitAssignment, type Assignment } from '../queries'
import { LIMITS } from '../rules'
import { submissionSchema, type SubmissionValues } from '../schemas'

const t = strings.assignments.submit

/**
 * Ô nộp bài của học viên: textarea đếm ký tự (tối đa 8000), nộp lại thay bài cũ. Lỗi theo trường
 * (`text`) đổ vào ô; lỗi nghiệp vụ (quá hạn, đã chấm) hiện khung cảnh báo phía trên.
 */
export function SubmissionForm({ assignment }: { assignment: Assignment }) {
  const submit = useSubmitAssignment(assignment.id)
  const resubmit = Boolean(assignment.submissionText)
  const {
    register,
    handleSubmit,
    control,
    setError,
    reset,
    formState: { errors },
  } = useForm<SubmissionValues>({
    resolver: zodResolver(submissionSchema),
    defaultValues: { text: assignment.submissionText ?? '' },
  })
  const length = useWatch({ control, name: 'text' })?.length ?? 0
  const over = length > LIMITS.submission

  const onSubmit = handleSubmit((values) =>
    submit.mutate(values.text, {
      onSuccess: (a) => {
        reset({ text: a.submissionText ?? values.text })
        toast.success(t.success)
      },
      onError: (error) => applyServerErrors(error, setError, ['text']),
    }),
  )

  const serverFieldError = isApiError(submit.error) && Boolean(submit.error.errors)
  return (
    <form noValidate onSubmit={onSubmit} className="flex flex-col gap-4">
      {submit.isError && !serverFieldError && (
        <InlineAlert>{getErrorMessage(submit.error)}</InlineAlert>
      )}
      <FormField
        label={t.label}
        error={errors.text?.message}
        labelAside={
          <span
            className={cn(
              'text-xs tabular-nums',
              over ? 'font-medium text-danger' : 'text-muted-foreground',
            )}
          >
            {format(t.counter, { count: length, max: LIMITS.submission })}
          </span>
        }
        hint={resubmit ? t.resubmitHint : t.xpHint}
      >
        <Textarea
          rows={10}
          placeholder={t.placeholder}
          className="min-h-56 leading-relaxed"
          {...register('text')}
        />
      </FormField>
      <Button type="submit" disabled={submit.isPending} className="self-start">
        {submit.isPending ? t.submitting : resubmit ? t.resubmit : t.submit}
      </Button>
    </form>
  )
}
