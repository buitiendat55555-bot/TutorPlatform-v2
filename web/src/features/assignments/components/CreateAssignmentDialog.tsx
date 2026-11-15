import { zodResolver } from '@hookform/resolvers/zod'
import { useMemo } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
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
import { Textarea } from '@/components/ui/textarea'
import { applyServerErrors } from '@/lib/forms'
import { strings, format } from '@/lib/i18n/vi'

import { assignmentPath } from '../paths'
import { useCreateAssignment } from '../queries'
import {
  createAssignmentSchema,
  defaultDue,
  vnLocalToDate,
  type CreateAssignmentValues,
} from '../schemas'

const t = strings.assignments.create

interface CreateAssignmentDialogProps {
  bookingId: string
  studentName: string
  subjectName: string
  open: boolean
  onOpenChange: (open: boolean) => void
}

/**
 * Gia sư giao bài cho một lịch học: tên bài, đề, hạn nộp (ngày + giờ theo giờ Việt Nam, gửi API
 * dạng UTC ISO). Giao xong mở trang chi tiết bài vừa tạo.
 */
export function CreateAssignmentDialog({
  bookingId,
  studentName,
  subjectName,
  open,
  onOpenChange,
}: CreateAssignmentDialogProps) {
  const navigate = useNavigate()
  const create = useCreateAssignment(bookingId)
  const schema = useMemo(() => createAssignmentSchema(), [])
  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors },
  } = useForm<CreateAssignmentValues>({
    resolver: zodResolver(schema),
    defaultValues: { title: '', instructions: '', ...defaultDue() },
  })

  const change = (next: boolean) => {
    if (!next) {
      reset({ title: '', instructions: '', ...defaultDue() })
      create.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) => {
    const due = vnLocalToDate(values.dueDate, values.dueTime)
    if (!due) return
    create.mutate(
      { title: values.title, instructions: values.instructions, dueAt: due.toISOString() },
      {
        onSuccess: (a) => {
          toast.success(t.success)
          change(false)
          void navigate(assignmentPath(a.id, 'Tutor'))
        },
        onError: (error) => {
          // Hạn nộp là một trường `dueAt` ở API nhưng hai ô (ngày + giờ) ở form ⇒ gắn vào ô ngày.
          const due = isApiError(error)
            ? Object.entries(error.errors ?? {}).find(([k]) => k.toLowerCase() === 'dueat')
            : undefined
          if (due?.[1][0]) setError('dueDate', { type: 'server', message: due[1][0] })
          applyServerErrors(error, setError, ['title', 'instructions'])
        },
      },
    )
  })

  const fieldError = isApiError(create.error) && Boolean(create.error.errors)
  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-xl">
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{t.title}</DialogTitle>
            <DialogDescription>
              {format(t.description, { name: studentName, subject: subjectName })}
            </DialogDescription>
          </DialogHeader>
          {create.isError && !fieldError && (
            <InlineAlert>{getErrorMessage(create.error)}</InlineAlert>
          )}
          <FormField label={t.fieldTitle} error={errors.title?.message}>
            <Input placeholder={t.fieldTitlePlaceholder} {...register('title')} />
          </FormField>
          <FormField label={t.instructions} error={errors.instructions?.message}>
            <Textarea
              rows={6}
              placeholder={t.instructionsPlaceholder}
              {...register('instructions')}
            />
          </FormField>
          <div className="grid gap-4 sm:grid-cols-[minmax(0,1fr)_9rem]">
            <FormField label={t.dueDate} error={errors.dueDate?.message} hint={t.dueHint}>
              <Input type="date" className="tabular-nums" {...register('dueDate')} />
            </FormField>
            <FormField label={t.dueTime} error={errors.dueTime?.message}>
              <Input type="time" className="tabular-nums" {...register('dueTime')} />
            </FormField>
          </div>
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" disabled={create.isPending}>
              {create.isPending ? t.submitting : t.submit}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
