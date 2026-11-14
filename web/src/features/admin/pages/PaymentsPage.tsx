import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'

import { DataTable, TableSkeleton, type Column } from '@/components/DataTable'
import { DateTime } from '@/components/DateTime'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { InlineAlert } from '@/components/InlineAlert'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { isValidRange } from '../dates'
import { useAdminPayments, type AdminPayment, type PaymentStatus } from '../queries'
import { fromSlug, pageFrom, PAYMENT_TONE } from '../status'

const t = strings.admin.payments
const STATUS_SLUG: Record<PaymentStatus | '', string> = {
  '': '',
  Pending: 'dang-cho',
  Succeeded: 'thanh-cong',
  Failed: 'that-bai',
}
const STATUSES: readonly PaymentStatus[] = ['Succeeded', 'Pending', 'Failed']
const DATE_RE = /^\d{4}-\d{2}-\d{2}$/

/** Giao dịch cổng `/quan-tri/thanh-toan`: lọc trạng thái + khoảng ngày (giờ VN) trên URL. */
export function PaymentsPage() {
  const [params, setParams] = useSearchParams()
  const status = fromSlug(STATUS_SLUG, params.get('trang-thai'), '')
  const fromParam = params.get('tu') ?? ''
  const toParam = params.get('den') ?? ''
  const from = DATE_RE.test(fromParam) ? fromParam : ''
  const to = DATE_RE.test(toParam) ? toParam : ''
  const page = pageFrom(params)
  const [draft, setDraft] = useState({ from, to })
  const [rangeError, setRangeError] = useState(false)
  const query = useAdminPayments({ status, from, to, page })

  const update = (next: {
    status?: PaymentStatus | ''
    from?: string
    to?: string
    page?: number
  }) => {
    const p = new URLSearchParams()
    const s = next.status ?? status
    if (s) p.set('trang-thai', STATUS_SLUG[s])
    const f = next.from ?? from
    const tt = next.to ?? to
    if (f) p.set('tu', f)
    if (tt) p.set('den', tt)
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }

  const applyRange = (e: FormEvent) => {
    e.preventDefault()
    const bad = Boolean(draft.from && draft.to && !isValidRange(draft.from, draft.to))
    setRangeError(bad)
    if (!bad) update({ from: draft.from, to: draft.to })
  }

  const columns: Column<AdminPayment>[] = [
    {
      key: 'ref',
      header: t.columns.txnRef,
      cell: (p) => <span className="font-mono text-xs break-all">{p.txnRef}</span>,
    },
    {
      key: 'parties',
      header: t.columns.parties,
      // Thẻ mobile lấy tên hai bên làm tiêu đề; mã 32 ký tự hex làm tiêu đề thì vỡ 2 dòng, khó đọc.
      mobile: 'title',
      cell: (p) => (
        <span>
          {p.studentName} → {p.tutorName}
        </span>
      ),
    },
    { key: 'provider', header: t.columns.provider, cell: (p) => t.providers[p.provider] },
    { key: 'created', header: t.columns.createdAt, cell: (p) => <DateTime value={p.createdAt} /> },
    {
      key: 'amount',
      header: t.columns.amount,
      numeric: true,
      mobile: 'amount',
      cell: (p) => <Money value={p.amount} />,
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (p) => <StatusBadge tone={PAYMENT_TONE[p.status]}>{t.statuses[p.status]}</StatusBadge>,
    },
  ]

  const filtered = Boolean(status || from || to)
  let body
  if (query.isPending) body = <TableSkeleton label={t.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = filtered ? (
      <EmptyState
        title={strings.common.table.noMatch}
        description={strings.common.table.noMatchBody}
        action={
          <Button
            variant="secondary"
            onClick={() => {
              setDraft({ from: '', to: '' })
              setParams(new URLSearchParams())
            }}
          >
            {strings.common.table.clearFilters}
          </Button>
        }
      />
    ) : (
      <EmptyState title={t.empty} description={t.emptyBody} />
    )
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <DataTable
          caption={t.caption}
          columns={columns}
          rows={query.data.items}
          rowKey={(p) => p.id}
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
      <div className="flex flex-col gap-3 lg:flex-row lg:items-end">
        <div className="flex flex-col gap-2 lg:w-56">
          <Label htmlFor="pay-status">{t.status}</Label>
          <NativeSelect
            id="pay-status"
            value={status}
            onChange={(e) => update({ status: e.target.value as PaymentStatus | '' })}
          >
            <option value="">{t.allStatuses}</option>
            {STATUSES.map((s) => (
              <option key={s} value={s}>
                {t.statuses[s]}
              </option>
            ))}
          </NativeSelect>
        </div>
        <form
          noValidate
          onSubmit={applyRange}
          className="grid grid-cols-2 gap-3 sm:flex sm:items-end"
        >
          <div className="flex flex-col gap-2">
            <Label htmlFor="pay-from">{t.from}</Label>
            <Input
              id="pay-from"
              type="date"
              value={draft.from}
              onChange={(e) => setDraft((d) => ({ ...d, from: e.target.value }))}
            />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="pay-to">{t.to}</Label>
            <Input
              id="pay-to"
              type="date"
              value={draft.to}
              onChange={(e) => setDraft((d) => ({ ...d, to: e.target.value }))}
            />
          </div>
          <Button type="submit" variant="secondary" className="col-span-2 sm:col-span-1">
            {t.apply}
          </Button>
        </form>
      </div>
      {rangeError && <InlineAlert>{t.rangeInvalid}</InlineAlert>}
      {body}
    </div>
  )
}
