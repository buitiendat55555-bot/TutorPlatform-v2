import { ArrowRightIcon } from '@phosphor-icons/react'
import type { UseQueryResult } from '@tanstack/react-query'
import { Link } from 'react-router'

import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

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

function TodoRow({ label, to, query }: Todo) {
  const count = query.data ? Number(query.data.totalCount) : null
  return (
    <li className="flex min-h-14 items-center justify-between gap-4 border-b border-border px-4 py-3 last:border-b-0 sm:px-5">
      <span className="text-sm text-foreground">{label}</span>
      <span className="flex items-center gap-4">
        {query.isPending ? (
          <Skeleton className="h-6 w-8" />
        ) : query.isError ? (
          <span className="text-sm text-danger">{t.todoError}</span>
        ) : (
          <span
            className={cn(
              'font-serif text-xl font-semibold tabular-nums',
              count ? 'text-foreground' : 'text-muted-foreground',
            )}
          >
            {count}
          </span>
        )}
        <Link
          to={to}
          aria-label={format(t.openLabel, { label })}
          className="inline-flex min-h-11 min-w-11 items-center gap-1 rounded-control text-sm font-medium text-primary underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-0"
        >
          {t.open}
          <ArrowRightIcon size={14} aria-hidden="true" />
        </Link>
      </span>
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
      <section aria-labelledby="todo-title" className="flex max-w-2xl flex-col gap-3">
        <h2 id="todo-title" className="text-xl font-semibold text-foreground">
          {t.todoTitle}
        </h2>
        <ul className="rounded-card border border-border bg-surface">
          {todos.map((todo) => (
            <TodoRow key={todo.to} {...todo} />
          ))}
        </ul>
      </section>
    </div>
  )
}
