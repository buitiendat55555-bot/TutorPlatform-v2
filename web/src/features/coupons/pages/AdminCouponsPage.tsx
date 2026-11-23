import {
  ListBulletsIcon,
  MagnifyingGlassIcon,
  PencilSimpleIcon,
  PlusIcon,
} from '@phosphor-icons/react'
import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { DataTable, TableSkeleton, type Column } from '@/components/DataTable'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { StatusBadge, type StatusTone } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { Switch } from '@/components/ui/switch'
import { pageFrom } from '@/features/admin/status'
import { cn } from '@/lib/cn'
import { formatDate, formatNumber, formatVnd } from '@/lib/format'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import { CouponFormDialog } from '../components/CouponFormDialog'
import { RedemptionsDialog } from '../components/RedemptionsDialog'
import { toRequest, useAdminCoupons, useUpdateCoupon, type Coupon } from '../queries'
import { couponPhase, optionalMoney, type CouponPhase } from '../rules'

const t = strings.coupons.admin
const STATUS_SLUG = { active: 'dang-bat', inactive: 'dang-tat' } as const
type StatusFilter = keyof typeof STATUS_SLUG | ''

const PHASE: Record<CouponPhase, { tone: StatusTone; label: string }> = {
  active: { tone: 'success', label: t.active },
  inactive: { tone: 'muted', label: t.inactive },
  expired: { tone: 'danger', label: t.expired },
  upcoming: { tone: 'warning', label: t.upcoming },
}

function discountLabel(c: Coupon): string {
  if (c.kind === 'Fixed') return format(t.fixed, { amount: formatVnd(c.value) })
  const cap = optionalMoney(c.maxDiscount)
  return cap === null
    ? format(t.percent, { value: Number(c.value) })
    : format(t.percentCap, { value: Number(c.value), cap: formatVnd(cap) })
}

/**
 * Mã giảm giá `/quan-tri/ma-giam-gia`: tìm theo mã + lọc bật/tắt trên URL, phân trang; tạo/sửa
 * trong hộp thoại, bật/tắt nhanh bằng công tắc, xem lượt dùng từng mã.
 */
export function AdminCouponsPage() {
  const [params, setParams] = useSearchParams()
  const search = params.get('q') ?? ''
  const slug = params.get('trang-thai')
  const status: StatusFilter =
    slug === STATUS_SLUG.active ? 'active' : slug === STATUS_SLUG.inactive ? 'inactive' : ''
  const page = pageFrom(params)
  const [draft, setDraft] = useState(search)
  const query = useAdminCoupons({
    search,
    isActive: status === '' ? undefined : status === 'active',
    page,
  })
  const now = useNow(60_000)
  const toggle = useUpdateCoupon()
  const [toggling, setToggling] = useState<string | null>(null)
  const [editing, setEditing] = useState<Coupon | null>(null)
  const [formOpen, setFormOpen] = useState(false)
  const [viewing, setViewing] = useState<Coupon | null>(null)

  const update = (next: { search?: string; status?: StatusFilter; page?: number }) => {
    const p = new URLSearchParams()
    const s = (next.search ?? search).trim()
    const st = next.status ?? status
    if (s) p.set('q', s)
    if (st) p.set('trang-thai', STATUS_SLUG[st])
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }
  const onSearch = (e: FormEvent) => {
    e.preventDefault()
    update({ search: draft })
  }

  const openForm = (c: Coupon | null) => {
    setEditing(c)
    setFormOpen(true)
  }

  const setActive = (c: Coupon, isActive: boolean) => {
    setToggling(c.id)
    toggle.mutate(
      { id: c.id, body: toRequest(c, { isActive }) },
      {
        onSuccess: () =>
          toast.success(format(isActive ? t.toggledOn : t.toggledOff, { code: c.code })),
        onError: (err) => toast.error(getErrorMessage(err)),
        onSettled: () => setToggling(null),
      },
    )
  }

  const columns: Column<Coupon>[] = [
    {
      key: 'code',
      header: t.columns.code,
      mobile: 'title',
      cell: (c) => {
        const min = optionalMoney(c.minOrderAmount)
        return (
          <div className="min-w-0">
            <p className="font-semibold tracking-wide text-foreground tabular-nums">{c.code}</p>
            <p className="text-sm font-normal text-muted-foreground">
              {[
                min ? format(t.minOrder, { amount: formatVnd(min) }) : null,
                format(t.perUser, { count: Number(c.perUserLimit) }),
              ]
                .filter(Boolean)
                .join(' · ')}
            </p>
          </div>
        )
      },
    },
    { key: 'discount', header: t.columns.discount, cell: discountLabel },
    {
      key: 'validity',
      header: t.columns.validity,
      cell: (c) => (
        <span className="tabular-nums">
          {format(t.validRange, {
            from: formatDate(c.validFrom),
            to: formatDate(new Date(c.validUntil).getTime() - 1),
          })}
        </span>
      ),
    },
    {
      key: 'usage',
      header: t.columns.usage,
      numeric: true,
      cell: (c) => {
        const used = formatNumber(Number(c.redeemedCount))
        if (c.maxRedemptions !== null)
          return format(t.usage, { used, max: formatNumber(Number(c.maxRedemptions)) })
        return (
          // < 768px là thẻ (nhãn: giá trị) ⇒ căn trái như các dòng khác; bảng thì căn phải cột số.
          <span className="inline-flex flex-col items-start md:items-end">
            {used}
            <span className="text-xs whitespace-nowrap text-muted-foreground">{t.unlimited}</span>
          </span>
        )
      },
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (c) => {
        const p = PHASE[couponPhase(c, now)]
        return <StatusBadge tone={p.tone}>{p.label}</StatusBadge>
      },
    },
  ]

  const actions = (c: Coupon) => (
    <div className="flex items-center justify-end gap-1">
      <span className="inline-flex min-h-11 min-w-11 items-center justify-center md:min-h-9">
        <Switch
          checked={c.isActive}
          disabled={toggling === c.id}
          onCheckedChange={(v) => setActive(c, v)}
          aria-label={format(t.toggleLabel, { code: c.code })}
        />
      </span>
      <Button
        size="sm"
        variant="ghost"
        onClick={() => openForm(c)}
        aria-label={format(t.editLabel, { code: c.code })}
      >
        <PencilSimpleIcon aria-hidden="true" />
        <span className="max-lg:sr-only">{t.edit}</span>
      </Button>
      <Button
        size="sm"
        variant="ghost"
        onClick={() => setViewing(c)}
        aria-label={format(t.redemptionsLabel, { code: c.code })}
      >
        <ListBulletsIcon aria-hidden="true" />
        <span className="max-lg:sr-only">{t.redemptions}</span>
      </Button>
    </div>
  )

  const filtered = Boolean(search || status)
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
              setDraft('')
              setParams(new URLSearchParams())
            }}
          >
            {strings.common.table.clearFilters}
          </Button>
        }
      />
    ) : (
      <EmptyState
        title={t.emptyTitle}
        description={t.emptyBody}
        action={
          <Button onClick={() => openForm(null)}>
            <PlusIcon aria-hidden="true" />
            {t.create}
          </Button>
        }
      />
    )
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <DataTable
          caption={t.caption}
          columns={columns}
          rows={query.data.items}
          rowKey={(c) => c.id}
          actions={actions}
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
      <PageHeader
        title={t.title}
        description={t.description}
        actions={
          <Button onClick={() => openForm(null)}>
            <PlusIcon aria-hidden="true" />
            {t.create}
          </Button>
        }
      />
      <div className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <form role="search" onSubmit={onSearch} className="flex flex-1 gap-2">
          <div className="flex flex-1 flex-col gap-2">
            <Label htmlFor="coupon-search">{t.search}</Label>
            <Input
              id="coupon-search"
              type="search"
              value={draft}
              onChange={(e) => setDraft(e.target.value)}
              placeholder={t.searchPlaceholder}
              autoComplete="off"
            />
          </div>
          <Button type="submit" variant="secondary" className="self-end">
            <MagnifyingGlassIcon aria-hidden="true" />
            <span className="sr-only sm:not-sr-only">{t.searchSubmit}</span>
          </Button>
        </form>
        <div className="flex flex-col gap-2 sm:w-52">
          <Label htmlFor="coupon-status">{t.status}</Label>
          <NativeSelect
            id="coupon-status"
            value={status}
            onChange={(e) => update({ status: e.target.value as StatusFilter })}
          >
            <option value="">{t.statusAll}</option>
            <option value="active">{t.statusActive}</option>
            <option value="inactive">{t.statusInactive}</option>
          </NativeSelect>
        </div>
      </div>
      {body}

      <CouponFormDialog coupon={editing} open={formOpen} onOpenChange={setFormOpen} />
      <RedemptionsDialog coupon={viewing} onOpenChange={(o) => !o && setViewing(null)} />
    </div>
  )
}
