import { ChalkboardTeacherIcon } from '@phosphor-icons/react'
import { Link, useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { strings } from '@/lib/i18n/vi'

import { AssignmentList, AssignmentListSkeleton } from '../components/AssignmentList'
import { useRouteRole } from '../paths'
import { useAssignments, type AssignmentStatus } from '../queries'
import { ASSIGNMENT_STATUSES, STATUS_SLUG, statusFromSlug } from '../rules'

const t = strings.assignments.list
const PAGE_SIZE = 10
const KEYS = { status: 'trang-thai', page: 'trang' } as const

type Filter = AssignmentStatus | 'all'
const FILTERS: readonly Filter[] = ['all', ...ASSIGNMENT_STATUSES]

/**
 * `/bai-tap` (học viên) và `/gia-su-cua-toi/bai-tap` (gia sư): cùng một trang, API tự lọc theo vai
 * trò người đăng nhập. Bộ lọc trạng thái + trang ghi vào URL (W12).
 */
export function AssignmentsPage() {
  const role = useRouteRole()
  const [params, setParams] = useSearchParams()
  const status = statusFromSlug(params.get(KEYS.status))
  const filter: Filter = status ?? 'all'
  const page = Math.max(1, Number.parseInt(params.get(KEYS.page) ?? '1', 10) || 1)
  const now = useNow(60_000)

  const query = useAssignments({ status, page, pageSize: PAGE_SIZE })

  const update = (patch: { filter?: Filter; page?: number }) => {
    const next = new URLSearchParams()
    const f = patch.filter ?? filter
    if (f !== 'all') next.set(KEYS.status, STATUS_SLUG[f])
    const p = patch.page ?? 1
    if (p > 1) next.set(KEYS.page, String(p))
    setParams(next)
  }

  const empty = role === 'Tutor' ? t.emptyTutor[filter] : t.emptyStudent[filter]

  let body
  if (query.isPending) body = <AssignmentListSkeleton />
  else if (query.isError)
    body = <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
  else if (query.data.items.length === 0)
    body = (
      <EmptyState
        title={empty.title}
        description={empty.body}
        action={
          role === 'Tutor' && filter === 'all' ? (
            <Button asChild variant="secondary">
              <Link to="/gia-su-cua-toi/lich-day">
                <ChalkboardTeacherIcon aria-hidden="true" />
                {t.toTeaching}
              </Link>
            </Button>
          ) : undefined
        }
      />
    )
  else
    body = (
      <div className={cn('flex flex-col gap-4', query.isPlaceholderData && 'opacity-60')}>
        <AssignmentList items={query.data.items} role={role} now={now} />
        <Pagination
          page={Number(query.data.page)}
          pageSize={Number(query.data.pageSize)}
          totalCount={Number(query.data.totalCount)}
          onPageChange={(p) => update({ page: p })}
        />
      </div>
    )

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        title={role === 'Tutor' ? t.titleTutor : t.titleStudent}
        description={role === 'Tutor' ? t.descriptionTutor : t.descriptionStudent}
      />
      <div className="flex flex-col gap-6">
        <div role="radiogroup" aria-label={t.filterLabel} className="flex flex-wrap gap-2">
          {FILTERS.map((f) => (
            <button
              key={f}
              type="button"
              role="radio"
              aria-checked={filter === f}
              onClick={() => update({ filter: f })}
              className={cn(
                'min-h-11 rounded-control border px-3 text-sm font-medium transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-9',
                filter === f
                  ? 'border-primary bg-primary-soft text-foreground'
                  : 'border-border bg-surface text-muted-foreground hover:border-primary hover:text-foreground',
              )}
            >
              {t.filters[f]}
            </button>
          ))}
        </div>
        {body}
      </div>
    </div>
  )
}
