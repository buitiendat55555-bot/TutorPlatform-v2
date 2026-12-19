import { ArrowRightIcon, WarningCircleIcon } from '@phosphor-icons/react'
import type { UseQueryResult } from '@tanstack/react-query'
import { Link } from 'react-router'

import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { FinanceTrendChart } from '../components/FinanceTrendChart'
import { StatTiles } from '../components/StatTiles'
import {
  useAdminDisputes,
  useAdminTutors,
  useAdminWithdrawals,
  useFinanceSummary,
} from '../queries'

const t = strings.admin.home

interface Todo {
  label: string
  to: string
  query: UseQueryResult<{ totalCount: number | string }>
}

/** Một việc: cả hàng là link (vùng bấm lớn); số đếm đậm `font-display` cột trái, 0 thì chìm xuống. */
function TodoRow({ label, to, query }: Todo) {
  const count = query.data ? Number(query.data.totalCount) : null
  return (
    <li className="border-b border-border last:border-b-0">
      <Link
        to={to}
        className="group flex min-h-16 items-center gap-4 px-4 py-3 transition-colors duration-150 ease-standard hover:bg-muted/40 focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none focus-visible:ring-inset sm:px-5"
      >
        <span className="flex w-10 shrink-0 justify-end">
          {query.isPending ? (
            <Skeleton className="h-7 w-8" />
          ) : query.isError ? (
            <WarningCircleIcon size={20} aria-hidden="true" className="text-danger" />
          ) : (
            <span
              className={cn(
                'font-display text-2xl leading-none font-extrabold tabular-nums',
                count ? 'text-foreground' : 'text-muted-foreground',
              )}
            >
              {count}
            </span>
          )}
        </span>
        <span className="flex min-w-0 flex-1 flex-col">
          <span className="text-sm font-medium text-foreground">{label}</span>
          <span className={cn('text-xs', query.isError ? 'text-danger' : 'text-muted-foreground')}>
            {query.isError ? t.todoError : count ? t.todoPending : t.todoClear}
          </span>
        </span>
        <span className="inline-flex items-center gap-1 text-sm font-medium text-primary">
          {t.open}
          <ArrowRightIcon
            size={14}
            aria-hidden="true"
            className="transition-transform duration-150 ease-standard group-hover:translate-x-0.5"
          />
        </span>
      </Link>
    </li>
  )
}

/** Tổng quan admin `/quan-tri`: 4 số liệu 30 ngày (finance/summary) + việc cần làm. */
export function AdminHomePage() {
  const summary = useFinanceSummary({ from: '', to: '' })
  const tutors = useAdminTutors({ status: 'Pending', page: 1, pageSize: 1 })
  const disputes = useAdminDisputes({ status: 'Open', page: 1, pageSize: 1 })
  const withdrawals = useAdminWithdrawals({ status: 'Requested', page: 1, pageSize: 1 })

  const todos: Todo[] = [
    { label: t.todo.tutors, to: '/quan-tri/gia-su', query: tutors },
    { label: t.todo.disputes, to: '/quan-tri/khieu-nai', query: disputes },
    { label: t.todo.withdrawals, to: '/quan-tri/rut-tien', query: withdrawals },
  ]

  return (
    <div className="flex flex-col gap-8">
      <PageHeader title={t.title} description={t.description} />
      {summary.isError ? (
        <ErrorState error={summary.error} title={t.errorTitle} onRetry={() => summary.refetch()} />
      ) : (
        <div className="flex flex-col gap-2">
          <StatTiles summary={summary.data} />
          <Link
            to="/quan-tri/tai-chinh"
            className="inline-flex min-h-11 items-center gap-1 self-end text-sm font-medium text-primary underline-offset-4 hover:underline md:min-h-0"
          >
            {t.allFinance}
            <ArrowRightIcon size={14} aria-hidden="true" />
          </Link>
        </div>
      )}
      <FinanceTrendChart />
      <section aria-labelledby="todo-title" className="flex max-w-2xl flex-col gap-3">
        <h2 id="todo-title" className="text-xl font-semibold text-foreground">
          {t.todoTitle}
        </h2>
        <ul className="stagger-in rounded-card border border-border bg-surface">
          {todos.map((todo) => (
            <TodoRow key={todo.to} {...todo} />
          ))}
        </ul>
      </section>
    </div>
  )
}
