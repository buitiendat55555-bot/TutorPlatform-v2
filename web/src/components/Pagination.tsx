import { CaretLeftIcon, CaretRightIcon } from '@phosphor-icons/react'

import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { pageItems } from './pageItems'

const t = strings.common.pagination

interface PaginationProps {
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
  className?: string
}

/** Phân trang (W12): "Hiển thị 1–12 trên 37" + Trước/Sau + số trang, `aria-current="page"`. */
export function Pagination({
  page,
  pageSize,
  totalCount,
  onPageChange,
  className,
}: PaginationProps) {
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))
  const from = totalCount === 0 ? 0 : (page - 1) * pageSize + 1
  const to = Math.min(page * pageSize, totalCount)

  return (
    <div
      className={cn(
        'flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between',
        className,
      )}
    >
      <p className="text-sm text-muted-foreground tabular-nums" aria-live="polite">
        {totalCount === 0 ? t.empty : format(t.summary, { from, to, total: totalCount })}
      </p>
      {totalPages > 1 && (
        <nav aria-label={t.label}>
          <ul className="flex items-center gap-1">
            <li>
              <Button
                variant="ghost"
                size="sm"
                disabled={page <= 1}
                onClick={() => onPageChange(page - 1)}
              >
                <CaretLeftIcon aria-hidden="true" />
                <span className="max-sm:sr-only">{t.previous}</span>
              </Button>
            </li>
            {pageItems(page, totalPages).map((item) =>
              typeof item === 'number' ? (
                <li key={item} className={item === page ? undefined : 'max-sm:hidden'}>
                  <Button
                    variant={item === page ? 'secondary' : 'ghost'}
                    size="icon-sm"
                    aria-label={format(t.page, { page: item })}
                    aria-current={item === page ? 'page' : undefined}
                    onClick={() => item !== page && onPageChange(item)}
                    className={cn(
                      'text-sm tabular-nums',
                      item === page && 'border-primary font-semibold text-primary',
                    )}
                  >
                    {item}
                  </Button>
                </li>
              ) : (
                <li
                  key={item}
                  aria-hidden="true"
                  className="px-1 text-muted-foreground max-sm:hidden"
                >
                  …
                </li>
              ),
            )}
            <li>
              <Button
                variant="ghost"
                size="sm"
                disabled={page >= totalPages}
                onClick={() => onPageChange(page + 1)}
              >
                <span className="max-sm:sr-only">{t.next}</span>
                <CaretRightIcon aria-hidden="true" />
              </Button>
            </li>
          </ul>
        </nav>
      )}
    </div>
  )
}
