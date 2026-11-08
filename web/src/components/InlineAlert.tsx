import { WarningCircleIcon } from '@phosphor-icons/react'
import type { ReactNode } from 'react'

import { cn } from '@/lib/cn'

/** Lỗi chung của form/hộp thoại (thiết kế §3.2): khung viền `danger`, `role="alert"`. */
export function InlineAlert({ children, className }: { children: ReactNode; className?: string }) {
  return (
    <div
      role="alert"
      className={cn(
        'flex gap-3 rounded-card border border-danger bg-surface p-4 text-sm text-foreground',
        className,
      )}
    >
      <WarningCircleIcon size={20} aria-hidden="true" className="shrink-0 text-danger" />
      <div className="min-w-0">{children}</div>
    </div>
  )
}
