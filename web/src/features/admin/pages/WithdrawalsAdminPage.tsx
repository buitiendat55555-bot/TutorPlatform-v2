import { zodResolver } from '@hookform/resolvers/zod'
import { InfoIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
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
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { Textarea } from '@/components/ui/textarea'
import { WITHDRAWAL_TONE } from '@/features/wallet/status'
import { cn } from '@/lib/cn'
import { formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { StatusTabs } from '../components/AdminTabs'
import {
  useAdminWithdrawal,
  useAdminWithdrawals,
  useApproveWithdrawal,
  useRejectWithdrawal,
  type AdminWithdrawal,
  type WithdrawalStatus,
} from '../queries'
import {
  approveWithdrawalSchema,
  rejectWithdrawalSchema,
  type ApproveWithdrawalValues,
  type RejectWithdrawalValues,
} from '../schemas'
import { fromSlug, pageFrom, WITHDRAWAL_STATUS_SLUG } from '../status'

const t = strings.admin.withdrawals
const ws = strings.wallet.withdrawals.status
const STATUSES: readonly WithdrawalStatus[] = ['Requested', 'Paid', 'Rejected', 'Cancelled']

/**
 * Ghi nhận đã chuyển khoản: tải số tài khoản đầy đủ chỉ khi mở hộp (không giữ trong cache). Cổng
 * `Simulated` ngoài Development ⇒ 409 `withdrawal.simulated_funds`: hiện giải thích riêng.
 */
function ApproveDialog({ w, onClose }: { w: AdminWithdrawal | null; onClose: () => void }) {
  const detail = useAdminWithdrawal(w?.id ?? null)
  const approve = useApproveWithdrawal()
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ApproveWithdrawalValues>({
    resolver: zodResolver(approveWithdrawalSchema),
    defaultValues: { reference: '' },
  })
  const change = (open: boolean) => {
    if (!open) {
      reset()
      approve.reset()
      onClose()
    }
  }
  const submit = handleSubmit((v) => {
    if (!w) return
    approve.mutate(
      { id: w.id, reference: v.reference || null },
      {
        onSuccess: () => {
          toast.success(format(t.approved, { amount: formatVnd(w.amount) }))
          change(false)
        },
      },
    )
  })
  const simulated = isApiError(approve.error) && approve.error.code === 'withdrawal.simulated_funds'

  return (
    <AlertDialog open={w !== null} onOpenChange={change}>
      <AlertDialogContent>
        {w && (
          <form noValidate onSubmit={submit} className="grid gap-5">
            <AlertDialogHeader>
              <AlertDialogTitle>
                {format(t.approveTitle, { amount: formatVnd(w.amount) })}
              </AlertDialogTitle>
              <AlertDialogDescription>{t.approveBody}</AlertDialogDescription>
            </AlertDialogHeader>
            {simulated ? (
              <div
                role="alert"
                className="flex gap-3 rounded-card border border-warning bg-warning/12 p-4 text-sm text-foreground"
              >
                <InfoIcon size={20} aria-hidden="true" className="shrink-0 text-warning" />
                <div>
                  <p className="font-semibold">{t.simulatedTitle}</p>
                  <p className="mt-1">{getErrorMessage(approve.error)}</p>
                  <p className="mt-1 text-muted-foreground">{t.simulatedBody}</p>
                </div>
              </div>
            ) : (
              approve.isError && <InlineAlert>{getErrorMessage(approve.error)}</InlineAlert>
            )}
            <dl className="grid gap-2 rounded-card border border-border p-4 text-sm">
              <div className="flex justify-between gap-4">
                <dt className="text-muted-foreground">{t.bankName}</dt>
                <dd className="text-right text-foreground">{w.bankName}</dd>
              </div>
              <div className="flex justify-between gap-4">
                <dt className="text-muted-foreground">{t.bankAccount}</dt>
                <dd className="text-right font-semibold text-foreground tabular-nums">
                  {detail.data ? (
                    detail.data.bankAccount
                  ) : detail.isError ? (
                    w.maskedBankAccount
                  ) : (
                    <Skeleton className="h-5 w-32">
                      <span className="sr-only">{t.loadingAccount}</span>
                    </Skeleton>
                  )}
                </dd>
              </div>
              <div className="flex justify-between gap-4">
                <dt className="text-muted-foreground">{t.accountHolder}</dt>
                <dd className="text-right text-foreground">{w.accountHolder}</dd>
              </div>
            </dl>
            {detail.isError && <InlineAlert>{getErrorMessage(detail.error)}</InlineAlert>}
            <FormField label={t.reference} error={errors.reference?.message}>
              <Input
                autoComplete="off"
                placeholder={t.referencePlaceholder}
                {...register('reference')}
              />
            </FormField>
            <AlertDialogFooter>
              <AlertDialogCancel type="button">{strings.common.actions.cancel}</AlertDialogCancel>
              <Button type="submit" disabled={approve.isPending || simulated || !detail.data}>
                {approve.isPending ? t.approving : t.approve}
              </Button>
            </AlertDialogFooter>
          </form>
        )}
      </AlertDialogContent>
    </AlertDialog>
  )
}

function RejectDialog({ w, onClose }: { w: AdminWithdrawal | null; onClose: () => void }) {
  const reject = useRejectWithdrawal()
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<RejectWithdrawalValues>({
    resolver: zodResolver(rejectWithdrawalSchema),
    defaultValues: { reason: '' },
  })
  const change = (open: boolean) => {
    if (!open) {
      reset()
      reject.reset()
      onClose()
    }
  }
  const submit = handleSubmit((v) => {
    if (!w) return
    reject.mutate(
      { id: w.id, reason: v.reason },
      {
        onSuccess: () => {
          toast.success(t.rejected)
          change(false)
        },
      },
    )
  })
  return (
    <AlertDialog open={w !== null} onOpenChange={change}>
      <AlertDialogContent>
        {w && (
          <form noValidate onSubmit={submit} className="grid gap-5">
            <AlertDialogHeader>
              <AlertDialogTitle>
                {format(t.rejectTitle, { amount: formatVnd(w.amount) })}
              </AlertDialogTitle>
              <AlertDialogDescription>
                {format(t.rejectBody, { name: w.userName })}
              </AlertDialogDescription>
            </AlertDialogHeader>
            {reject.isError && <InlineAlert>{getErrorMessage(reject.error)}</InlineAlert>}
            <FormField label={t.reason} error={errors.reason?.message}>
              <Textarea rows={3} placeholder={t.reasonPlaceholder} {...register('reason')} />
            </FormField>
            <AlertDialogFooter>
              <AlertDialogCancel type="button">{strings.common.actions.cancel}</AlertDialogCancel>
              <Button type="submit" variant="danger" disabled={reject.isPending}>
                {reject.isPending ? t.rejecting : t.reject}
              </Button>
            </AlertDialogFooter>
          </form>
        )}
      </AlertDialogContent>
    </AlertDialog>
  )
}

/** Rút tiền `/quan-tri/rut-tien`: tab trạng thái + trang trên URL; duyệt/từ chối yêu cầu chờ. */
export function WithdrawalsAdminPage() {
  const [params, setParams] = useSearchParams()
  const status = fromSlug(WITHDRAWAL_STATUS_SLUG, params.get('trang-thai'), 'Requested')
  const page = pageFrom(params)
  const query = useAdminWithdrawals({ status, page })
  const [approving, setApproving] = useState<AdminWithdrawal | null>(null)
  const [rejecting, setRejecting] = useState<AdminWithdrawal | null>(null)

  const update = (next: { status?: WithdrawalStatus; page?: number }) => {
    const p = new URLSearchParams()
    const s = next.status ?? status
    if (s !== 'Requested') p.set('trang-thai', WITHDRAWAL_STATUS_SLUG[s])
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }

  const columns: Column<AdminWithdrawal>[] = [
    {
      key: 'user',
      header: t.columns.user,
      mobile: 'title',
      cell: (w) => (
        <div className="min-w-0">
          <p className="font-medium text-foreground">{w.userName}</p>
          <p className="truncate text-sm font-normal text-muted-foreground">{w.userEmail}</p>
        </div>
      ),
    },
    {
      key: 'bank',
      header: t.columns.bank,
      cell: (w) => (
        <div className="min-w-0">
          {/* Ngân hàng một dòng, số tài khoản riêng một dòng (không tách giữa chừng). */}
          <p className="text-foreground">{w.bankName}</p>
          <p className="font-mono text-sm whitespace-nowrap text-foreground tabular-nums">
            {w.maskedBankAccount}
          </p>
          <p className="text-sm text-muted-foreground">{w.accountHolder}</p>
          {w.rejectionReason && (
            <p className="text-sm whitespace-pre-wrap text-muted-foreground">{w.rejectionReason}</p>
          )}
        </div>
      ),
    },
    {
      key: 'created',
      header: t.columns.createdAt,
      cell: (w) => <DateTime value={w.createdAt} className="whitespace-nowrap" />,
    },
    {
      key: 'amount',
      header: t.columns.amount,
      numeric: true,
      mobile: 'amount',
      cell: (w) => <Money value={w.amount} />,
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (w) => <StatusBadge tone={WITHDRAWAL_TONE[w.status]}>{ws[w.status]}</StatusBadge>,
    },
  ]

  let body
  if (query.isPending) body = <TableSkeleton label={t.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = <EmptyState title={t.empty} description={t.emptyBody} />
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <DataTable
          caption={t.caption}
          columns={columns}
          rows={query.data.items}
          rowKey={(w) => w.id}
          actions={(w) =>
            w.status === 'Requested' ? (
              <>
                <Button
                  size="sm"
                  variant="secondary"
                  onClick={() => setRejecting(w)}
                  aria-label={format(t.rejectLabel, { name: w.userName })}
                >
                  {t.reject}
                </Button>
                <Button
                  size="sm"
                  onClick={() => setApproving(w)}
                  aria-label={format(t.approveLabel, { name: w.userName })}
                >
                  {t.approve}
                </Button>
              </>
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
        options={STATUSES.map((s) => ({ value: s, label: ws[s] }))}
        onChange={(s) => update({ status: s })}
      >
        {body}
      </StatusTabs>
      <ApproveDialog w={approving} onClose={() => setApproving(null)} />
      <RejectDialog w={rejecting} onClose={() => setRejecting(null)} />
    </div>
  )
}
