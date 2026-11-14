import { zodResolver } from '@hookform/resolvers/zod'
import { EyeIcon, ScalesIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { DataTable, TableSkeleton, type Column } from '@/components/DataTable'
import { DateTime } from '@/components/DateTime'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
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
import { Label } from '@/components/ui/label'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'
import { Textarea } from '@/components/ui/textarea'
import { formatSlot } from '@/features/booking/format'
import { cn } from '@/lib/cn'
import { formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { StatusTabs } from '../components/AdminTabs'
import { useAdminDisputes, useResolveDispute, type Dispute, type DisputeStatus } from '../queries'
import { resolveSchema, type ResolveInput, type ResolveValues } from '../schemas'
import { DISPUTE_STATUS_SLUG, DISPUTE_TONE, fromSlug, pageFrom } from '../status'

const t = strings.admin.disputes
const d = t.dialog
const STATUSES: readonly DisputeStatus[] = ['Open', 'Released', 'Refunded']
const ACTIONS = ['release', 'refund'] as const

function sessionText(x: Dispute) {
  const minutes = Math.round(
    (new Date(x.sessionEndsAt).getTime() - new Date(x.sessionStartsAt).getTime()) / 60_000,
  )
  return formatSlot(new Date(x.sessionStartsAt), minutes)
}

/**
 * Giải quyết khiếu nại: giải ngân cho gia sư hoặc hoàn tiền cho học viên + ghi chú bắt buộc.
 * **Ghi chú (`resolutionNote`) hiển thị cho cả hai bên** — GD4 chưa tách ghi chú nội bộ (backlog),
 * nên cảnh báo đặt ngay trên ô nhập, không chỉ trong tooltip.
 */
function ResolveDialog({ dispute, onClose }: { dispute: Dispute | null; onClose: () => void }) {
  const resolve = useResolveDispute()
  const {
    control,
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ResolveInput, unknown, ResolveValues>({
    resolver: zodResolver(resolveSchema),
    defaultValues: { note: '' },
  })

  const change = (open: boolean) => {
    if (!open) {
      reset({ note: '' })
      resolve.reset()
      onClose()
    }
  }

  const submit = handleSubmit((v) => {
    if (!dispute) return
    resolve.mutate(
      { id: dispute.id, action: v.action, note: v.note },
      {
        onSuccess: () => {
          toast.success(v.action === 'release' ? d.released : d.refunded)
          change(false)
        },
      },
    )
  })

  return (
    <AlertDialog open={dispute !== null} onOpenChange={change}>
      <AlertDialogContent className="max-h-[90dvh] overflow-y-auto">
        {dispute && (
          <form noValidate onSubmit={submit} className="grid gap-5">
            <AlertDialogHeader>
              <AlertDialogTitle>{d.title}</AlertDialogTitle>
              <AlertDialogDescription>
                {format(d.description, {
                  when: sessionText(dispute),
                  amount: formatVnd(dispute.amount),
                  student: dispute.studentName,
                  tutor: dispute.tutorName,
                })}
              </AlertDialogDescription>
            </AlertDialogHeader>
            <div className="rounded-card border border-border bg-muted p-4 text-sm">
              <p className="font-medium text-muted-foreground">{d.reasonLabel}</p>
              <p className="mt-1 whitespace-pre-wrap text-foreground">{dispute.reason}</p>
            </div>
            {resolve.isError && <InlineAlert>{getErrorMessage(resolve.error)}</InlineAlert>}
            <fieldset className="flex flex-col gap-2">
              <legend className="mb-2 text-sm font-medium text-foreground">{d.action}</legend>
              <Controller
                control={control}
                name="action"
                render={({ field }) => (
                  <RadioGroup
                    value={field.value ?? ''}
                    onValueChange={field.onChange}
                    aria-invalid={errors.action ? true : undefined}
                    className="grid gap-2"
                  >
                    {ACTIONS.map((a) => (
                      <Label
                        key={a}
                        htmlFor={`resolve-${a}`}
                        className="flex cursor-pointer items-start gap-3 rounded-card border border-border bg-surface p-3 has-[[data-state=checked]]:border-primary has-[[data-state=checked]]:bg-primary-soft"
                      >
                        <RadioGroupItem id={`resolve-${a}`} value={a} className="mt-0.5" />
                        <span className="flex flex-col gap-0.5">
                          <span className="font-semibold text-foreground">{d[a]}</span>
                          <span className="text-sm font-normal text-muted-foreground">
                            {d[`${a}Hint`]}
                          </span>
                        </span>
                      </Label>
                    ))}
                  </RadioGroup>
                )}
              />
              {errors.action && <p className="text-sm text-danger">{errors.action.message}</p>}
            </fieldset>
            <div
              role="note"
              className="flex gap-3 rounded-card border border-warning bg-warning/12 p-3 text-sm font-medium text-foreground"
            >
              <EyeIcon size={20} aria-hidden="true" className="shrink-0 text-warning" />
              <p>{d.noteWarning}</p>
            </div>
            <FormField label={d.noteLabel} error={errors.note?.message}>
              <Textarea rows={4} placeholder={d.notePlaceholder} {...register('note')} />
            </FormField>
            <AlertDialogFooter>
              <AlertDialogCancel type="button">{strings.common.actions.cancel}</AlertDialogCancel>
              <Button type="submit" disabled={resolve.isPending}>
                {resolve.isPending ? d.submitting : d.submit}
              </Button>
            </AlertDialogFooter>
          </form>
        )}
      </AlertDialogContent>
    </AlertDialog>
  )
}

/** Khiếu nại `/quan-tri/khieu-nai`: tab trạng thái + trang trên URL, giải quyết khiếu nại mở. */
export function DisputesPage() {
  const [params, setParams] = useSearchParams()
  const status = fromSlug(DISPUTE_STATUS_SLUG, params.get('trang-thai'), 'Open')
  const page = pageFrom(params)
  const query = useAdminDisputes({ status, page })
  const [resolving, setResolving] = useState<Dispute | null>(null)

  const update = (next: { status?: DisputeStatus; page?: number }) => {
    const p = new URLSearchParams()
    const s = next.status ?? status
    if (s !== 'Open') p.set('trang-thai', DISPUTE_STATUS_SLUG[s])
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }

  const columns: Column<Dispute>[] = [
    {
      key: 'session',
      header: t.columns.session,
      mobile: 'title',
      cell: (x) => <span className="whitespace-nowrap tabular-nums">{sessionText(x)}</span>,
    },
    {
      key: 'parties',
      header: t.columns.parties,
      cell: (x) => (
        <span>
          {x.studentName} → {x.tutorName}
        </span>
      ),
    },
    {
      key: 'reason',
      header: t.columns.reason,
      className: 'max-w-xs',
      cell: (x) => (
        <span className="line-clamp-2 whitespace-pre-wrap" title={x.reason}>
          {x.resolutionNote ? format(t.note, { note: x.resolutionNote }) : x.reason}
        </span>
      ),
    },
    { key: 'created', header: t.columns.createdAt, cell: (x) => <DateTime value={x.createdAt} /> },
    {
      key: 'amount',
      header: t.columns.amount,
      numeric: true,
      mobile: 'amount',
      cell: (x) => <Money value={x.amount} />,
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (x) => <StatusBadge tone={DISPUTE_TONE[x.status]}>{t.tabs[x.status]}</StatusBadge>,
    },
  ]

  let body
  if (query.isPending) body = <TableSkeleton label={t.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = <EmptyState title={t.empty[status].title} description={t.empty[status].body} />
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <DataTable
          caption={t.caption}
          columns={columns}
          rows={query.data.items}
          rowKey={(x) => x.id}
          actions={(x) =>
            x.status === 'Open' ? (
              <Button
                size="sm"
                onClick={() => setResolving(x)}
                aria-label={format(t.resolveLabel, { name: x.studentName })}
              >
                <ScalesIcon aria-hidden="true" />
                {t.resolve}
              </Button>
            ) : null
          }
        />
        <Pagination
          page={Number(query.data.page)}
          pageSize={Number(query.data.pageSize)}
          totalCount={Number(query.data.totalCount)}
          onPageChange={(pg) => update({ page: pg })}
        />
      </div>
    )

  return (
    <div className="flex flex-col gap-6">
      <PageHeader title={t.title} description={t.description} />
      <StatusTabs
        label={t.tabsLabel}
        value={status}
        options={STATUSES.map((s) => ({ value: s, label: t.tabs[s] }))}
        onChange={(s) => update({ status: s })}
      >
        {body}
      </StatusTabs>
      <ResolveDialog dispute={resolving} onClose={() => setResolving(null)} />
    </div>
  )
}
