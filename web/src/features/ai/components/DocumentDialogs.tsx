import { zodResolver } from '@hookform/resolvers/zod'
import { UploadSimpleIcon } from '@phosphor-icons/react'
import { useId, useRef, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import { Textarea } from '@/components/ui/textarea'
import { formatBytes } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { checkDocumentFile, DOCUMENT_EXTENSIONS } from '../api'
import { useCreateNote, useUploadDocument } from '../queries'
import { noteSchema, uploadSchema, type NoteValues, type UploadValues } from '../schemas'

const t = strings.ai.documents

export interface BookingOption {
  id: string
  label: string
}

/**
 * Hộp tải tài liệu (thiết kế §2.3): kiểm loại/cỡ ở client trước khi gửi (server kiểm lại bằng magic
 * bytes), tiêu đề mặc định tên tệp, gắn buổi học tuỳ chọn ("Gia sư và học viên của buổi này đều xem
 * được"). `bookingId` cố định khi mở từ tab buổi học.
 */
export function UploadDialog({
  open,
  onOpenChange,
  initialFile,
  bookingId,
  bookings = [],
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  initialFile?: File | null
  bookingId?: string
  bookings?: BookingOption[]
}) {
  const upload = useUploadDocument()
  const fileInput = useRef<HTMLInputElement>(null)
  const fileId = useId()
  const [file, setFile] = useState<File | null>(initialFile ?? null)
  const [fileError, setFileError] = useState<string | null>(() => {
    const problem = initialFile ? checkDocumentFile(initialFile) : null
    return problem ? t.uploadDialog[problem] : null
  })
  const form = useForm<UploadValues>({
    resolver: zodResolver(uploadSchema),
    defaultValues: { title: initialFile?.name ?? '', bookingId: bookingId ?? '' },
  })

  function pick(next: File | null) {
    setFile(next)
    upload.reset()
    if (!next) return setFileError(null)
    const problem = checkDocumentFile(next)
    setFileError(problem ? t.uploadDialog[problem] : null)
    if (!form.getValues('title')) form.setValue('title', next.name)
  }

  const submit = form.handleSubmit((values) => {
    if (!file) return setFileError(t.uploadDialog.fileRequired)
    if (fileError) return
    upload.mutate(
      {
        file,
        title: values.title || undefined,
        bookingId: bookingId ?? (values.bookingId || undefined),
      },
      {
        onSuccess: () => {
          toast(t.uploadDialog.success)
          onOpenChange(false)
        },
      },
    )
  })

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent>
        <form className="flex flex-col gap-5" onSubmit={submit} noValidate>
          <DialogHeader>
            <DialogTitle>{t.uploadDialog.title}</DialogTitle>
            <DialogDescription>{t.uploadDialog.description}</DialogDescription>
          </DialogHeader>

          <div className="flex flex-col gap-2">
            <label htmlFor={fileId} className="text-sm font-medium text-foreground">
              {t.uploadDialog.file}
            </label>
            <div className="flex flex-wrap items-center gap-3">
              <Button type="button" variant="secondary" onClick={() => fileInput.current?.click()}>
                <UploadSimpleIcon aria-hidden="true" />
                {t.uploadDialog.chooseFile}
              </Button>
              <span className="min-w-0 text-sm break-all text-muted-foreground">
                {file ? `${file.name} · ${formatBytes(file.size)}` : t.uploadDialog.noFile}
              </span>
            </div>
            <input
              ref={fileInput}
              id={fileId}
              type="file"
              className="sr-only"
              accept={[...DOCUMENT_EXTENSIONS, 'application/pdf'].join(',')}
              aria-invalid={fileError ? true : undefined}
              onChange={(e) => pick(e.target.files?.[0] ?? null)}
            />
            {fileError && <p className="text-sm text-danger">{fileError}</p>}
          </div>

          <FormField label={t.uploadDialog.fileTitle} error={form.formState.errors.title?.message}>
            <Input maxLength={200} {...form.register('title')} />
          </FormField>

          {!bookingId && bookings.length > 0 && (
            <FormField label={t.uploadDialog.booking} hint={t.uploadDialog.bookingHint}>
              <NativeSelect {...form.register('bookingId')}>
                <option value="">{t.uploadDialog.noBooking}</option>
                {bookings.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.label}
                  </option>
                ))}
              </NativeSelect>
            </FormField>
          )}
          {bookingId && (
            <p className="text-sm text-muted-foreground">{t.uploadDialog.bookingHint}</p>
          )}

          {upload.isError && <InlineAlert>{getErrorMessage(upload.error)}</InlineAlert>}

          <DialogFooter showCloseButton>
            <Button type="submit" disabled={upload.isPending}>
              {upload.isPending ? t.uploadDialog.uploading : t.uploadDialog.submit}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

/** Ghi chú mới (Markdown thuần ≤ 20 000 ký tự) — cũng là nguồn trích dẫn. */
export function NoteDialog({
  open,
  onOpenChange,
  bookingId,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  bookingId?: string
}) {
  const create = useCreateNote()
  const form = useForm<NoteValues>({
    resolver: zodResolver(noteSchema),
    defaultValues: { title: '', text: '' },
  })
  const text = useWatch({ control: form.control, name: 'text' })
  const errors = form.formState.errors

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent size="lg">
        <form
          className="flex flex-col gap-5"
          noValidate
          onSubmit={form.handleSubmit((values) =>
            create.mutate(
              { ...values, bookingId },
              {
                onSuccess: () => {
                  toast(t.noteDialog.success)
                  form.reset()
                  onOpenChange(false)
                },
              },
            ),
          )}
        >
          <DialogHeader>
            <DialogTitle>{t.noteDialog.title}</DialogTitle>
            <DialogDescription>{t.noteDialog.description}</DialogDescription>
          </DialogHeader>
          <FormField label={t.noteDialog.noteTitle} error={errors.title?.message}>
            <Input maxLength={200} {...form.register('title')} />
          </FormField>
          <FormField
            label={t.noteDialog.text}
            error={errors.text?.message}
            labelAside={
              <span className="text-xs text-muted-foreground tabular-nums">
                {format(t.noteDialog.counter, { count: text.length })}
              </span>
            }
          >
            <Textarea rows={10} {...form.register('text')} />
          </FormField>
          {create.isError && <InlineAlert>{getErrorMessage(create.error)}</InlineAlert>}
          <DialogFooter showCloseButton>
            <Button type="submit" disabled={create.isPending}>
              {t.noteDialog.submit}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
