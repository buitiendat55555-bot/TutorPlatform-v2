import { zodResolver } from '@hookform/resolvers/zod'
import { useEffect } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { Textarea } from '@/components/ui/textarea'
import { useGradeLevels, useSubjects } from '@/features/catalog/queries'
import { cn } from '@/lib/cn'
import { applyServerErrors } from '@/lib/forms'
import { format, strings } from '@/lib/i18n/vi'

import { OPTION_KEYS } from '../matchState'
import { useCreateQuestion, useUpdateQuestion } from '../queries'
import {
  EXPLANATION_MAX,
  OPTION_MAX,
  QUESTION_ERROR_FIELD,
  TEXT_MAX,
  defaultQuestionValues,
  questionFormSchema,
  toQuestionRequest,
  type QuestionFormInput,
  type QuestionFormValues,
} from '../schemas'
import type { AdminQuestion } from '../types'

const t = strings.quizBattle.admin.form
const FIELDS = [
  'subjectKey',
  'gradeLevelKey',
  'text',
  'options',
  'correctIndex',
  'explanation',
] as const

interface QuestionFormDialogProps {
  /** `null` ⇒ tạo mới. */
  question: AdminQuestion | null
  open: boolean
  onOpenChange: (open: boolean) => void
  /** Môn đang lọc (gợi ý sẵn cho câu mới). */
  defaultSubject?: string
}

/** Thêm/sửa câu hỏi Đấu trí: 4 đáp án khác nhau + chọn đáp án đúng bằng nút tròn, giải thích. */
export function QuestionFormDialog({
  question,
  open,
  onOpenChange,
  defaultSubject = '',
}: QuestionFormDialogProps) {
  const create = useCreateQuestion()
  const update = useUpdateQuestion()
  const mutation = question ? update : create
  const subjects = useSubjects()
  const grades = useGradeLevels()
  const {
    register,
    handleSubmit,
    reset,
    setError,
    control,
    formState: { errors },
  } = useForm<QuestionFormInput, unknown, QuestionFormValues>({
    resolver: zodResolver(questionFormSchema),
    defaultValues: defaultQuestionValues(question ?? undefined, defaultSubject),
  })

  useEffect(() => {
    if (open) reset(defaultQuestionValues(question ?? undefined, defaultSubject))
  }, [open, question, defaultSubject, reset])

  const change = (next: boolean) => {
    if (!next) {
      create.reset()
      update.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) => {
    const body = toQuestionRequest(values)
    const onError = (error: unknown) => {
      if (isApiError(error) && error.code && QUESTION_ERROR_FIELD[error.code]) {
        const field = QUESTION_ERROR_FIELD[error.code]!
        setError(
          field === 'options' ? 'options.0' : field,
          { type: 'server', message: getErrorMessage(error) },
          { shouldFocus: true },
        )
        return
      }
      applyServerErrors(error, setError, FIELDS)
    }
    const onSuccess = () => {
      toast.success(question ? t.saved : t.created)
      change(false)
    }
    if (question) update.mutate({ id: question.id, body }, { onSuccess, onError })
    else create.mutate(body, { onSuccess, onError })
  })

  const err = mutation.error
  const fieldHandled =
    isApiError(err) &&
    ((err.code !== undefined && QUESTION_ERROR_FIELD[err.code] !== undefined) ||
      (err.errors !== undefined && Object.keys(err.errors).length > 0))

  const optionErrors = errors.options as
    (Array<{ message?: string } | undefined> & { message?: string }) | undefined

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-2xl">
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{question ? t.editTitle : t.createTitle}</DialogTitle>
            <DialogDescription>{t.description}</DialogDescription>
          </DialogHeader>
          {mutation.isError && !fieldHandled && <InlineAlert>{getErrorMessage(err)}</InlineAlert>}

          <div className="grid gap-4 sm:grid-cols-2">
            <FormField label={t.subject} error={errors.subjectKey?.message}>
              <NativeSelect {...register('subjectKey')}>
                <option value="">{t.subjectPlaceholder}</option>
                {(subjects.data ?? []).map((s) => (
                  <option key={s.slug} value={s.slug}>
                    {s.name}
                  </option>
                ))}
                {question && !(subjects.data ?? []).some((s) => s.slug === question.subjectKey) && (
                  <option value={question.subjectKey}>{question.subjectKey}</option>
                )}
              </NativeSelect>
            </FormField>
            <FormField label={t.grade} error={errors.gradeLevelKey?.message}>
              <NativeSelect {...register('gradeLevelKey')}>
                <option value="">{t.gradeNone}</option>
                {(grades.data ?? []).map((g) => (
                  <option key={g.slug} value={g.slug}>
                    {g.name}
                  </option>
                ))}
              </NativeSelect>
            </FormField>
          </div>

          <FormField label={t.text} error={errors.text?.message}>
            <Textarea rows={3} maxLength={TEXT_MAX} {...register('text')} />
          </FormField>

          <fieldset className="flex flex-col gap-3">
            <legend className="text-sm font-medium text-foreground">{t.options}</legend>
            <p className="-mt-1 text-sm text-muted-foreground">{t.optionsHint}</p>
            {errors.correctIndex?.message && (
              <p role="alert" className="text-sm text-danger">
                {errors.correctIndex.message}
              </p>
            )}
            <Controller
              control={control}
              name="correctIndex"
              render={({ field }) => (
                <div className="flex flex-col gap-3">
                  {OPTION_KEYS.map((key, i) => {
                    const optionError = optionErrors?.[i]?.message
                    const inputId = `qb-option-${i}`
                    const errorId = `${inputId}-error`
                    return (
                      <div key={key} className="flex flex-col gap-1.5">
                        <div
                          className={cn(
                            'flex items-center gap-3 rounded-control border bg-surface p-2 pl-3 focus-within:ring-2 focus-within:ring-primary/40',
                            field.value === String(i) ? 'border-success' : 'border-border',
                          )}
                        >
                          <input
                            type="radio"
                            name="qb-correct"
                            value={String(i)}
                            checked={field.value === String(i)}
                            onChange={() => field.onChange(String(i))}
                            aria-label={format(t.correct, { key })}
                            className="size-5 shrink-0 accent-[var(--success)]"
                          />
                          <Label htmlFor={inputId} className="w-14 shrink-0 text-sm">
                            {format(t.option, { key })}
                          </Label>
                          <Input
                            id={inputId}
                            maxLength={OPTION_MAX}
                            aria-invalid={optionError ? true : undefined}
                            aria-describedby={optionError ? errorId : undefined}
                            className="border-0 shadow-none focus-visible:ring-0"
                            {...register(`options.${i as 0 | 1 | 2 | 3}`)}
                          />
                        </div>
                        {optionError && (
                          <p id={errorId} className="text-sm text-danger">
                            {optionError}
                          </p>
                        )}
                      </div>
                    )
                  })}
                </div>
              )}
            />
          </fieldset>

          <FormField label={t.explanation} error={errors.explanation?.message}>
            <Textarea rows={3} maxLength={EXPLANATION_MAX} {...register('explanation')} />
          </FormField>

          <Controller
            control={control}
            name="isActive"
            render={({ field }) => (
              <Label className="flex min-h-11 cursor-pointer items-center gap-3 font-normal">
                <Checkbox
                  checked={field.value}
                  onCheckedChange={(c) => field.onChange(c === true)}
                />
                {t.isActive}
              </Label>
            )}
          />

          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" disabled={mutation.isPending}>
              {mutation.isPending ? t.submitting : question ? t.submitEdit : t.submitCreate}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
