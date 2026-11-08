import { ArrowClockwiseIcon, WarningCircleIcon } from '@phosphor-icons/react'

import { getErrorMessage } from '@/api/problem'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

interface ErrorStateProps {
  error: unknown
  onRetry?: () => void
  title?: string
  className?: string
}

/** Lỗi tải dữ liệu: khung viền `danger`, câu dễ hiểu + nút "Thử lại" (gọi `refetch`). */
export function ErrorState({ error, onRetry, title, className }: ErrorStateProps) {
  return (
    <div
      role="alert"
      className={cn(
        'flex flex-col gap-4 rounded-card border border-danger bg-surface p-5 sm:flex-row sm:items-start',
        className,
      )}
    >
      <WarningCircleIcon size={24} aria-hidden="true" className="shrink-0 text-danger" />
      <div className="flex-1">
        <h2 className="font-sans text-base font-semibold tracking-normal text-foreground">
          {title ?? strings.common.states.errorTitle}
        </h2>
        <p className="mt-1 text-sm text-muted-foreground">{getErrorMessage(error)}</p>
      </div>
      {onRetry && (
        <Button variant="secondary" size="sm" onClick={onRetry} className="self-start">
          <ArrowClockwiseIcon aria-hidden="true" />
          {strings.common.actions.retry}
        </Button>
      )}
    </div>
  )
}
