import { useState } from 'react'

import { DataTable, TableSkeleton, type Column } from '@/components/DataTable'
import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { cn } from '@/lib/cn'
import { formatDateTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { useCouponRedemptions, type Coupon, type CouponRedemption } from '../queries'

const t = strings.coupons.admin.redemptionsDialog

/** Lượt dùng một mã (quản trị), phân trang; lượt đã trả (`releasedAt`) ghi rõ thời điểm. */
export function RedemptionsDialog({
  coupon,
  onOpenChange,
}: {
  coupon: Coupon | null
  onOpenChange: (open: boolean) => void
}) {
  const [page, setPage] = useState(1)
  const query = useCouponRedemptions(coupon?.id ?? null, page)

  const columns: Column<CouponRedemption>[] = [
    {
      key: 'user',
      header: t.columns.user,
      mobile: 'title',
      cell: (r) => <span className="font-medium text-foreground">{r.userName}</span>,
    },
    {
      key: 'booking',
      header: t.columns.booking,
      cell: (r) => (
        <span className="text-sm text-muted-foreground tabular-nums" title={r.bookingId}>
          {r.bookingId.slice(0, 8)}
        </span>
      ),
    },
    {
      key: 'created',
      header: t.columns.createdAt,
      cell: (r) => <DateTime value={r.createdAt} />,
    },
    {
      key: 'discount',
      header: t.columns.discount,
      numeric: true,
      mobile: 'amount',
      cell: (r) => <Money value={r.discountAmount} />,
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (r) =>
        r.releasedAt ? (
          <span className="flex flex-col items-start gap-1">
            <StatusBadge tone="muted">{t.released}</StatusBadge>
            <span className="text-xs text-muted-foreground tabular-nums">
              {format(t.releasedAt, { time: formatDateTime(r.releasedAt) })}
            </span>
          </span>
        ) : (
          <StatusBadge tone="success">{t.held}</StatusBadge>
        ),
    },
  ]

  let body
  if (query.isPending) body = <TableSkeleton label={t.loading} />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = <p className="py-6 text-center text-muted-foreground">{t.empty}</p>
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <DataTable
          caption={t.caption}
          columns={columns}
          rows={query.data.items}
          rowKey={(r) => r.id}
        />
        <Pagination
          page={Number(query.data.page)}
          pageSize={Number(query.data.pageSize)}
          totalCount={Number(query.data.totalCount)}
          onPageChange={setPage}
        />
      </div>
    )

  return (
    <Dialog
      open={coupon !== null}
      onOpenChange={(o) => {
        if (!o) setPage(1)
        onOpenChange(o)
      }}
    >
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-3xl">
        <DialogHeader>
          <DialogTitle>{coupon && format(t.title, { code: coupon.code })}</DialogTitle>
          <DialogDescription>{t.description}</DialogDescription>
        </DialogHeader>
        {body}
      </DialogContent>
    </Dialog>
  )
}
