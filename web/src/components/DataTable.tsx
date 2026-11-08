import type { KeyboardEvent, ReactNode } from 'react'

import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { useMediaQuery } from '@/lib/hooks'
import { strings } from '@/lib/i18n/vi'

/**
 * Vai trò của cột khi bảng thành thẻ xếp chồng (< 768px, thiết kế §3.1): `title` dòng 1 đậm,
 * `badge` bên phải dòng 1, `meta` dòng 2 chữ phụ, `amount` căn phải dòng 3, `hide` bỏ.
 */
export type MobileSlot = 'title' | 'badge' | 'meta' | 'amount' | 'hide'

export interface Column<T> {
  key: string
  header: string
  cell: (row: T) => ReactNode
  /** Cột tiền/số: căn phải, `tabular-nums`. */
  numeric?: boolean
  mobile?: MobileSlot
  className?: string
}

interface DataTableProps<T> {
  /** Mô tả bảng cho trình đọc màn hình (`<caption>` ẩn). */
  caption: string
  columns: Column<T>[]
  rows: T[]
  rowKey: (row: T) => string
  /** Bấm cả dòng (hoặc Enter khi dòng được focus) — vd. mở chi tiết. */
  onRowClick?: (row: T) => void
  /** Hành động cuối dòng; phần tử bên trong không lan sự kiện bấm dòng. */
  actions?: (row: T) => ReactNode
  actionsHeader?: string
  className?: string
}

const stop = (e: { stopPropagation: () => void }) => e.stopPropagation()

/**
 * Bảng dữ liệu admin (thiết kế §3.1): đầu bảng chữ hoa nhỏ, dòng 56px, viền dưới 1px, hover nền
 * `muted`, không sọc. Dưới 768px mỗi dòng thành một thẻ để không cuộn ngang.
 */
export function DataTable<T>({
  caption,
  columns,
  rows,
  rowKey,
  onRowClick,
  actions,
  actionsHeader,
  className,
}: DataTableProps<T>) {
  const desktop = useMediaQuery('(min-width: 768px)')
  const onKey = (row: T) => (e: KeyboardEvent) => {
    if (onRowClick && e.key === 'Enter' && e.target === e.currentTarget) onRowClick(row)
  }

  if (!desktop) {
    const slot = (c: Column<T>) => c.mobile ?? 'meta'
    const title = columns.find((c) => slot(c) === 'title') ?? columns[0]!
    const badges = columns.filter((c) => slot(c) === 'badge')
    const metas = columns.filter((c) => slot(c) === 'meta' && c !== title)
    const amounts = columns.filter((c) => slot(c) === 'amount')
    return (
      <ul aria-label={caption} className={cn('flex flex-col gap-3', className)}>
        {rows.map((row) => (
          <li
            key={rowKey(row)}
            tabIndex={onRowClick ? 0 : undefined}
            onClick={onRowClick ? () => onRowClick(row) : undefined}
            onKeyDown={onKey(row)}
            className={cn(
              'flex flex-col gap-2 rounded-card border border-border bg-surface p-4',
              onRowClick &&
                'cursor-pointer hover:border-primary focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
            )}
          >
            <div className="flex items-start justify-between gap-3">
              <div className="min-w-0 font-medium break-words text-foreground">
                {title.cell(row)}
              </div>
              <div className="flex shrink-0 flex-wrap items-center justify-end gap-2">
                {badges.map((c) => (
                  <span key={c.key}>{c.cell(row)}</span>
                ))}
              </div>
            </div>
            {metas.length > 0 && (
              <dl className="grid gap-1 text-sm">
                {metas.map((c) => (
                  <div key={c.key} className="flex flex-wrap gap-x-2">
                    <dt className="text-muted-foreground">{c.header}:</dt>
                    <dd className="min-w-0 break-words text-foreground">{c.cell(row)}</dd>
                  </div>
                ))}
              </dl>
            )}
            {amounts.map((c) => (
              <p key={c.key} className="text-right font-semibold text-foreground tabular-nums">
                {c.cell(row)}
              </p>
            ))}
            {actions && (
              <div onClick={stop} onKeyDown={stop} className="flex flex-wrap gap-2 pt-1">
                {actions(row)}
              </div>
            )}
          </li>
        ))}
      </ul>
    )
  }

  return (
    <div className={cn('overflow-hidden rounded-card border border-border bg-surface', className)}>
      <table className="w-full text-sm">
        <caption className="sr-only">{caption}</caption>
        <thead>
          <tr className="h-10 border-b border-border">
            {columns.map((c) => (
              <th
                key={c.key}
                scope="col"
                className={cn(
                  'px-4 text-left text-xs font-medium tracking-wide whitespace-nowrap text-muted-foreground uppercase',
                  c.numeric && 'text-right',
                  c.className,
                )}
              >
                {c.header}
              </th>
            ))}
            {actions && (
              <th scope="col" className="px-4 text-right">
                <span className="sr-only">{actionsHeader ?? strings.common.table.actions}</span>
              </th>
            )}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr
              key={rowKey(row)}
              tabIndex={onRowClick ? 0 : undefined}
              onClick={onRowClick ? () => onRowClick(row) : undefined}
              onKeyDown={onKey(row)}
              className={cn(
                'h-14 border-b border-border transition-colors last:border-b-0 hover:bg-muted',
                onRowClick &&
                  'cursor-pointer focus-visible:bg-muted focus-visible:outline-2 focus-visible:-outline-offset-2 focus-visible:outline-primary/40',
              )}
            >
              {columns.map((c) => (
                <td
                  key={c.key}
                  className={cn(
                    'px-4 py-2 align-middle text-foreground',
                    c.numeric && 'text-right tabular-nums',
                    c.className,
                  )}
                >
                  {c.cell(row)}
                </td>
              ))}
              {actions && (
                <td className="px-4 py-2 text-right" onClick={stop} onKeyDown={stop}>
                  <div className="flex justify-end gap-2">{actions(row)}</div>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** Skeleton bảng: 6 dòng giữ đúng hình dạng (thiết kế §3.1). */
export function TableSkeleton({ label, rows = 6 }: { label: string; rows?: number }) {
  return (
    <div role="status" aria-live="polite" className="rounded-card border border-border bg-surface">
      <span className="sr-only">{label}</span>
      {Array.from({ length: rows }, (_, i) => (
        <div
          key={i}
          className="flex h-14 items-center gap-6 border-b border-border px-4 last:border-b-0"
        >
          <Skeleton className="h-4 w-48 max-w-[40%]" />
          <Skeleton className="h-4 w-24" />
          <Skeleton className="ml-auto h-4 w-20" />
        </div>
      ))}
    </div>
  )
}
