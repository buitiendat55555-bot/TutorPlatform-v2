import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeftIcon, FileIcon, SealCheckIcon } from '@phosphor-icons/react'
import { useEffect, useState, type ReactNode } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { NotFoundPage } from '@/app/NotFoundPage'
import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { PageHeader } from '@/components/PageHeader'
import { StatusBadge } from '@/components/StatusBadge'
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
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
import { Skeleton } from '@/components/ui/skeleton'
import { Textarea } from '@/components/ui/textarea'
import { formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import {
  fetchAdminCertificate,
  useAdminTutor,
  useApproveTutor,
  useRejectTutor,
  type AdminTutorDetail,
  type TutorCertificate,
} from '../queries'
import { reasonSchema, type ReasonValues } from '../schemas'
import { TUTOR_TONE } from '../status'

const t = strings.admin.tutorDetail
const tabs = strings.admin.tutors.tabs

function formatSize(bytes: number) {
  return bytes >= 1024 * 1024
    ? `${(bytes / 1024 / 1024).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} MB`
    : `${Math.max(1, Math.round(bytes / 1024))} KB`
}

function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div className="grid gap-1 py-3 sm:grid-cols-[180px_1fr] sm:gap-4">
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd className="min-w-0 text-sm break-words text-foreground">{children}</dd>
    </div>
  )
}

function DetailSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-8">
      <span className="sr-only">{t.loading}</span>
      <Skeleton className="h-9 w-72 max-w-full" />
      <div className="grid gap-6 lg:grid-cols-12">
        <Skeleton className="h-96 rounded-card lg:col-span-8" />
        <Skeleton className="h-48 rounded-card lg:col-span-4" />
      </div>
    </div>
  )
}

/**
 * Xem bằng cấp (thiết kế §4.12): tải blob qua API có token, hiện trong Dialog 640px — ảnh bằng
 * `<img>`, PDF bằng `<iframe>` của blob URL; thu hồi object URL khi đóng.
 */
function CertificatePreview({
  tutorId,
  cert,
  onClose,
}: {
  tutorId: string
  cert: TutorCertificate | null
  onClose: () => void
}) {
  const [state, setState] = useState<{ url: string; type: string } | { error: unknown } | null>(
    null,
  )
  useEffect(() => {
    if (!cert) return
    let url: string | null = null
    let alive = true
    fetchAdminCertificate(tutorId, cert.id).then(
      (blob) => {
        url = URL.createObjectURL(blob)
        if (alive) setState({ url, type: blob.type || cert.contentType })
      },
      (error: unknown) => alive && setState({ error }),
    )
    return () => {
      alive = false
      if (url) URL.revokeObjectURL(url)
      setState(null)
    }
  }, [tutorId, cert])

  return (
    <Dialog open={cert !== null} onOpenChange={(o) => !o && onClose()}>
      <DialogContent size="lg">
        <DialogHeader>
          <DialogTitle>{cert?.title}</DialogTitle>
          <DialogDescription>{cert?.fileName}</DialogDescription>
        </DialogHeader>
        {!state ? (
          <div role="status" className="flex h-80 items-center justify-center">
            <span className="text-sm text-muted-foreground">{t.previewLoading}</span>
          </div>
        ) : 'error' in state ? (
          <InlineAlert>{getErrorMessage(state.error)}</InlineAlert>
        ) : state.type.startsWith('image/') ? (
          <img
            src={state.url}
            alt={cert?.title ?? ''}
            className="max-h-[60vh] w-full rounded-control border border-border object-contain"
          />
        ) : (
          <iframe
            src={state.url}
            title={cert?.title ?? ''}
            className="h-[60vh] w-full rounded-control border border-border"
          />
        )}
        <DialogFooter>
          {state && 'url' in state && (
            <Button asChild variant="secondary">
              <a href={state.url} target="_blank" rel="noopener noreferrer">
                {t.openNewTab}
              </a>
            </Button>
          )}
          <DialogClose asChild>
            <Button>{strings.common.actions.close}</Button>
          </DialogClose>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function RejectTutorDialog({
  tutor,
  open,
  onOpenChange,
}: {
  tutor: AdminTutorDetail
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const reject = useRejectTutor(tutor.id)
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ReasonValues>({ resolver: zodResolver(reasonSchema), defaultValues: { reason: '' } })

  const change = (next: boolean) => {
    if (!next) {
      reset()
      reject.reset()
    }
    onOpenChange(next)
  }
  const submit = handleSubmit((v) =>
    reject.mutate(v.reason, {
      onSuccess: () => {
        toast.success(format(t.rejected, { name: tutor.fullName }))
        change(false)
      },
    }),
  )

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent>
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{format(t.rejectTitle, { name: tutor.fullName })}</DialogTitle>
            <DialogDescription>{t.rejectBody}</DialogDescription>
          </DialogHeader>
          {reject.isError && <InlineAlert>{getErrorMessage(reject.error)}</InlineAlert>}
          <FormField label={t.reason} error={errors.reason?.message}>
            <Textarea rows={4} placeholder={t.reasonPlaceholder} {...register('reason')} />
          </FormField>
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" variant="danger" disabled={reject.isPending}>
              {reject.isPending ? t.rejecting : t.submitReject}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

/** Chi tiết hồ sơ chờ duyệt `/quan-tri/gia-su/:id` (thiết kế §4.12). */
export function TutorReviewDetailPage() {
  const { id = '' } = useParams()
  const query = useAdminTutor(id)
  const approve = useApproveTutor(id)
  const [viewing, setViewing] = useState<TutorCertificate | null>(null)
  const [approving, setApproving] = useState(false)
  const [rejecting, setRejecting] = useState(false)

  if (query.isPending) return <DetailSkeleton />
  if (query.isError) {
    if (isApiError(query.error) && query.error.status === 404) return <NotFoundPage />
    return <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  }
  const p = query.data
  const pending = p.status === 'Pending'

  const closeApprove = (o: boolean) => {
    if (!o) {
      setApproving(false)
      approve.reset()
    }
  }
  const doApprove = () =>
    approve.mutate(undefined, {
      onSuccess: () => {
        toast.success(format(t.approved, { name: p.fullName }))
        closeApprove(false)
      },
    })

  return (
    <div className={pending ? 'flex flex-col gap-8 pb-28' : 'flex flex-col gap-8'}>
      <PageHeader
        eyebrow={
          <Link
            to="/quan-tri/gia-su"
            className="inline-flex min-h-11 items-center gap-1.5 rounded-control hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-0"
          >
            <ArrowLeftIcon size={16} aria-hidden="true" />
            {t.back}
          </Link>
        }
        title={p.fullName}
        description={
          <span className="flex flex-wrap items-center gap-x-3 gap-y-2">
            <span className="break-all">{p.email}</span>
            <StatusBadge tone={TUTOR_TONE[p.status]}>{tabs[p.status]}</StatusBadge>
          </span>
        }
      />

      {p.rejectionReason && (
        <div className="rounded-card border border-border bg-muted p-4 text-sm">
          <p className="font-semibold text-foreground">{t.rejectionReason}</p>
          <p className="mt-1 whitespace-pre-wrap text-foreground">{p.rejectionReason}</p>
        </div>
      )}
      {!pending && <p className="text-sm text-muted-foreground">{t.alreadyDecided}</p>}

      <div className="grid gap-6 lg:grid-cols-12">
        <section
          aria-labelledby="info-title"
          className="min-w-0 rounded-card border border-border bg-surface p-5 lg:col-span-8"
        >
          <h2
            id="info-title"
            className="font-sans text-base font-semibold tracking-normal text-foreground"
          >
            {t.infoTitle}
          </h2>
          <dl className="mt-2 divide-y divide-border">
            <Row label={t.rate}>
              <span className="tabular-nums">
                {format(t.perHour, { rate: formatVnd(p.hourlyRate) })}
              </span>
            </Row>
            <Row label={t.mode}>{t.modes[p.teachingMode]}</Row>
            {p.area && <Row label={t.area}>{p.area}</Row>}
            <Row label={t.experience}>
              {format(t.years, { count: Number(p.yearsOfExperience) })}
            </Row>
            <Row label={t.subjects}>
              {p.subjects.length === 0 ? (
                <span className="text-muted-foreground">{t.noSubjects}</span>
              ) : (
                <ul className="flex flex-wrap gap-2">
                  {p.subjects.map((s) => (
                    <li
                      key={`${s.subjectId}-${s.gradeLevelId}`}
                      className="rounded-control border border-border px-2 py-0.5"
                    >
                      {s.subjectName} · {s.gradeLevelName}
                    </li>
                  ))}
                </ul>
              )}
            </Row>
            <Row label={t.bio}>
              {p.bio ? (
                <p className="max-w-[70ch] whitespace-pre-wrap">{p.bio}</p>
              ) : (
                <span className="text-muted-foreground">{t.noBio}</span>
              )}
            </Row>
            <Row label={t.video}>
              {p.introVideoUrl && /^https:\/\//.test(p.introVideoUrl) ? (
                <a
                  href={p.introVideoUrl}
                  target="_blank"
                  rel="noopener noreferrer nofollow"
                  className="break-all text-primary underline-offset-4 hover:underline"
                >
                  {p.introVideoUrl}
                </a>
              ) : (
                <span className="text-muted-foreground">{t.noVideo}</span>
              )}
            </Row>
            <Row label={t.availability}>
              {format(t.availabilityCount, { count: p.availability.length })}
            </Row>
            <Row label={t.submitted}>
              <DateTime value={p.createdAt} />
            </Row>
            {p.updatedAt && (
              <Row label={t.updated}>
                <DateTime value={p.updatedAt} />
              </Row>
            )}
          </dl>
        </section>

        <aside
          aria-labelledby="certs-title"
          className="flex flex-col gap-3 self-start rounded-card border border-border bg-surface p-5 lg:col-span-4"
        >
          <h2
            id="certs-title"
            className="font-sans text-base font-semibold tracking-normal text-foreground"
          >
            {t.certificatesTitle}{' '}
            <span className="text-muted-foreground tabular-nums">({p.certificates.length})</span>
          </h2>
          {p.certificates.length === 0 ? (
            <p className="text-sm text-muted-foreground">{t.noCertificates}</p>
          ) : (
            <ul className="divide-y divide-border">
              {p.certificates.map((c) => (
                <li key={c.id} className="flex items-center gap-3 py-2">
                  <FileIcon size={20} aria-hidden="true" className="shrink-0 text-primary" />
                  <div className="min-w-0 flex-1">
                    <p className="truncate text-sm font-medium text-foreground">{c.title}</p>
                    <p className="truncate text-xs text-muted-foreground">
                      {c.fileName} · {formatSize(Number(c.sizeBytes))}
                    </p>
                  </div>
                  <Button
                    size="sm"
                    variant="secondary"
                    onClick={() => setViewing(c)}
                    aria-label={format(t.viewLabel, { name: c.title })}
                  >
                    {t.view}
                  </Button>
                </li>
              ))}
            </ul>
          )}
        </aside>
      </div>

      {pending && (
        <div
          role="region"
          aria-label={t.actionsLabel}
          className="fixed inset-x-0 bottom-0 z-20 border-t border-border bg-surface py-3 shadow-soft md:left-[248px]"
        >
          <div className="grid max-w-7xl grid-cols-2 gap-2 px-4 sm:flex sm:justify-end sm:px-6 lg:px-8">
            <Button variant="secondary" onClick={() => setRejecting(true)}>
              {t.reject}
            </Button>
            <Button onClick={() => setApproving(true)}>
              <SealCheckIcon aria-hidden="true" />
              {t.approve}
            </Button>
          </div>
        </div>
      )}

      <CertificatePreview tutorId={p.id} cert={viewing} onClose={() => setViewing(null)} />
      <RejectTutorDialog tutor={p} open={rejecting} onOpenChange={setRejecting} />
      <AlertDialog open={approving} onOpenChange={closeApprove}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{format(t.approveTitle, { name: p.fullName })}</AlertDialogTitle>
            <AlertDialogDescription>{t.approveBody}</AlertDialogDescription>
          </AlertDialogHeader>
          {approve.isError && <InlineAlert>{getErrorMessage(approve.error)}</InlineAlert>}
          <AlertDialogFooter>
            <AlertDialogCancel>{strings.common.actions.cancel}</AlertDialogCancel>
            <Button onClick={doApprove} disabled={approve.isPending}>
              {approve.isPending ? t.approving : t.approve}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
