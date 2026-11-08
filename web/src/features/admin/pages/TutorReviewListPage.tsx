import { useNavigate, useSearchParams } from 'react-router'

import { DataTable, TableSkeleton, type Column } from '@/components/DataTable'
import { DateTime } from '@/components/DateTime'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { StatusTabs } from '../components/AdminTabs'
import { useAdminTutors, type AdminTutorSummary, type TutorStatus } from '../queries'
import { pageFrom, TUTOR_STATUS_SLUG, TUTOR_TONE, tutorStatusFrom } from '../status'

const t = strings.admin.tutors
const STATUSES: readonly TutorStatus[] = ['Pending', 'Approved', 'Rejected']

/** Danh sách hồ sơ gia sư theo trạng thái (thiết kế §4.12); tab + trang ghi vào URL. */
export function TutorReviewListPage() {
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const status = tutorStatusFrom(params.get('trang-thai'))
  const page = pageFrom(params)
  const query = useAdminTutors({ status, page })

  const update = (next: { status?: TutorStatus; page?: number }) => {
    const p = new URLSearchParams()
    const s = next.status ?? status
    if (s !== 'Pending') p.set('trang-thai', TUTOR_STATUS_SLUG[s])
    const pg = next.page ?? 1
    if (pg > 1) p.set('trang', String(pg))
    setParams(p)
  }

  const columns: Column<AdminTutorSummary>[] = [
    {
      key: 'tutor',
      header: t.columns.tutor,
      mobile: 'title',
      cell: (r) => (
        <div className="min-w-0">
          <p className="font-medium text-foreground">{r.fullName}</p>
          <p className="truncate text-sm font-normal text-muted-foreground">{r.email}</p>
        </div>
      ),
    },
    {
      key: 'subjects',
      header: t.columns.subjects,
      cell: (r) => format(t.subjectCount, { count: Number(r.subjectCount) }),
    },
    {
      key: 'certs',
      header: t.columns.certificates,
      cell: (r) => format(t.certificateCount, { count: Number(r.certificateCount) }),
    },
    {
      key: 'submitted',
      header: t.columns.submitted,
      cell: (r) => <DateTime value={r.updatedAt ?? r.createdAt} />,
    },
    {
      key: 'rate',
      header: t.columns.rate,
      numeric: true,
      mobile: 'amount',
      cell: (r) => <Money value={r.hourlyRate} />,
    },
    {
      key: 'status',
      header: t.columns.status,
      mobile: 'badge',
      cell: (r) => <StatusBadge tone={TUTOR_TONE[r.status]}>{t.tabs[r.status]}</StatusBadge>,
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
          rowKey={(r) => r.id}
          onRowClick={(r) => void navigate(`/quan-tri/gia-su/${r.id}`)}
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
    </div>
  )
}
