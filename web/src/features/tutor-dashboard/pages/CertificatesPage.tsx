import { zodResolver } from '@hookform/resolvers/zod'
import { FileIcon, FilePdfIcon, TrashIcon, UploadSimpleIcon } from '@phosphor-icons/react'
import { useId, useState, type DragEvent } from 'react'
import { useForm } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { DateTime } from '@/components/DateTime'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import {
  fetchCertificateBlob,
  useDeleteCertificate,
  useUploadCertificate,
  type MyTutorProfile,
  type TutorCertificate,
} from '../queries'
import {
  certificateTitleSchema,
  MAX_CERTS,
  validateCertificateFile,
  type CertificateTitleValues,
} from '../schemas'

const t = strings.tutor.certificates

function formatSize(bytes: number) {
  return bytes >= 1024 * 1024
    ? `${(bytes / 1024 / 1024).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} MB`
    : `${Math.max(1, Math.round(bytes / 1024))} KB`
}

/** Mở tệp qua blob có token (W13): mở tab trước (tránh chặn popup) rồi gán object URL. */
async function openCertificate(cert: TutorCertificate) {
  const win = window.open('', '_blank')
  try {
    const blob = await fetchCertificateBlob(cert.id)
    const url = URL.createObjectURL(blob)
    if (win) win.location.href = url
    else window.location.assign(url)
    window.setTimeout(() => URL.revokeObjectURL(url), 60_000)
  } catch (error) {
    win?.close()
    toast.error(getErrorMessage(error))
  }
}

/**
 * Bằng cấp (upload kéo-thả PDF/JPEG/PNG ≤ 5 MB, ≤ 10 tệp, xem/xoá). Chặn sai loại/quá cỡ phía
 * client cho nhanh; máy chủ vẫn kiểm nội dung tệp và là nguồn sự thật.
 */
export function CertificatesPage({ profile }: { profile: MyTutorProfile }) {
  const id = useId()
  const [inputKey, setInputKey] = useState(0)
  const upload = useUploadCertificate()
  const remove = useDeleteCertificate()
  const [file, setFile] = useState<File | null>(null)
  const [fileError, setFileError] = useState<string | null>(null)
  const [dragging, setDragging] = useState(false)
  const [deleting, setDeleting] = useState<TutorCertificate | null>(null)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CertificateTitleValues>({
    resolver: zodResolver(certificateTitleSchema),
    defaultValues: { title: '' },
  })

  const certs = profile.certificates
  const full = certs.length >= MAX_CERTS

  const pick = (picked: File | undefined) => {
    upload.reset()
    if (!picked) return
    const problem = validateCertificateFile(picked)
    setFileError(problem)
    setFile(problem ? null : picked)
    if (problem) setInputKey((k) => k + 1)
  }

  const onDrop = (e: DragEvent<HTMLLabelElement>) => {
    e.preventDefault()
    setDragging(false)
    if (!full) pick(e.dataTransfer.files[0])
  }

  const submit = handleSubmit((values) => {
    if (!file) return setFileError(t.fileRequired)
    upload.mutate(
      { title: values.title, file },
      {
        onSuccess: () => {
          toast.success(t.uploaded)
          reset()
          setFile(null)
          setInputKey((k) => k + 1)
        },
      },
    )
  })

  return (
    <section aria-labelledby={`${id}-title`} className="flex max-w-2xl flex-col gap-5">
      <div className="flex items-baseline justify-between gap-4">
        <div>
          <h2
            id={`${id}-title`}
            className="font-sans text-base font-semibold tracking-normal text-foreground"
          >
            {t.title}
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">{t.description}</p>
        </div>
        <span className="shrink-0 text-sm text-muted-foreground tabular-nums">
          {format(t.count, { count: certs.length })}
        </span>
      </div>

      {full ? (
        <p className="rounded-card border border-border bg-muted p-4 text-sm text-foreground">
          {t.full}
        </p>
      ) : (
        <form noValidate onSubmit={submit} className="flex flex-col gap-4">
          {upload.isError && <InlineAlert>{getErrorMessage(upload.error)}</InlineAlert>}
          <FormField label={t.titleField} error={errors.title?.message}>
            <Input placeholder={t.titlePlaceholder} {...register('title')} />
          </FormField>
          <div className="flex flex-col gap-2">
            <label
              htmlFor={`${id}-file`}
              onDragOver={(e) => {
                e.preventDefault()
                setDragging(true)
              }}
              onDragLeave={() => setDragging(false)}
              onDrop={onDrop}
              className={cn(
                'flex cursor-pointer flex-col items-center gap-2 rounded-card border border-dashed px-4 py-8 text-center text-sm transition-colors has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-primary/40',
                dragging
                  ? 'border-primary bg-primary-soft'
                  : fileError
                    ? 'border-danger bg-surface'
                    : 'border-border bg-surface hover:border-primary',
              )}
            >
              <UploadSimpleIcon size={28} aria-hidden="true" className="text-primary" />
              <span className="text-foreground">
                {t.drop} <span className="font-semibold text-primary underline">{t.browse}</span>
              </span>
              <span className="text-muted-foreground">PDF · JPEG · PNG · ≤ 5 MB</span>
              <input
                key={inputKey}
                id={`${id}-file`}
                type="file"
                accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png"
                aria-label={t.dropLabel}
                aria-invalid={fileError ? true : undefined}
                aria-describedby={fileError ? `${id}-file-error` : undefined}
                onChange={(e) => pick(e.target.files?.[0])}
                className="sr-only"
              />
            </label>
            {fileError && (
              <p id={`${id}-file-error`} role="alert" className="text-sm text-danger">
                {fileError}
              </p>
            )}
            {file && (
              <p className="text-sm text-foreground">
                {format(t.chosen, { name: file.name, size: formatSize(file.size) })}
              </p>
            )}
          </div>
          <div>
            <Button type="submit" disabled={upload.isPending} className="w-full sm:w-auto">
              {upload.isPending ? t.uploading : t.upload}
            </Button>
          </div>
        </form>
      )}

      {certs.length === 0 ? (
        <p className="rounded-card border border-dashed border-border p-4 text-sm text-muted-foreground">
          {t.empty}
        </p>
      ) : (
        <ul aria-label={t.listLabel} className="rounded-card border border-border bg-surface">
          {certs.map((c) => {
            const Icon = c.contentType === 'application/pdf' ? FilePdfIcon : FileIcon
            return (
              <li
                key={c.id}
                className="flex items-center gap-3 border-b border-border px-4 py-3 last:border-b-0"
              >
                <Icon size={20} aria-hidden="true" className="shrink-0 text-muted-foreground" />
                <div className="min-w-0 flex-1">
                  <p className="truncate font-medium text-foreground">{c.title}</p>
                  <p className="truncate text-xs text-muted-foreground">
                    {c.fileName} · {formatSize(Number(c.sizeBytes))} ·{' '}
                    <DateTime value={c.uploadedAt} format="date" />
                  </p>
                </div>
                <Button
                  variant="ghost"
                  size="sm"
                  aria-label={format(t.viewLabel, { name: c.title })}
                  onClick={() => void openCertificate(c)}
                >
                  {t.view}
                </Button>
                <Button
                  variant="ghost"
                  size="icon-sm"
                  aria-label={format(t.removeLabel, { name: c.title })}
                  onClick={() => setDeleting(c)}
                >
                  <TrashIcon aria-hidden="true" className="text-danger" />
                </Button>
              </li>
            )
          })}
        </ul>
      )}

      <AlertDialog open={deleting !== null} onOpenChange={(o) => !o && setDeleting(null)}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.confirmTitle}</AlertDialogTitle>
            <AlertDialogDescription>
              {format(t.confirmBody, { name: deleting?.fileName ?? '' })}
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
            <AlertDialogAction
              variant="danger"
              onClick={() => {
                if (!deleting) return
                remove.mutate(deleting.id, { onSuccess: () => toast.success(t.removed) })
                setDeleting(null)
              }}
            >
              {t.confirm}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </section>
  )
}
