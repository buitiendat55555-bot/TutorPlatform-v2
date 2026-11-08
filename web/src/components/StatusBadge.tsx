import type { ReactNode } from 'react'

import { cn } from '@/lib/cn'

export type StatusTone = 'warning' | 'primary' | 'success' | 'muted' | 'danger'

const tones: Record<StatusTone, { bg: string; dot: string }> = {
  warning: { bg: 'bg-warning/12', dot: 'bg-warning' },
  primary: { bg: 'bg-primary-soft', dot: 'bg-primary' },
  success: { bg: 'bg-success/12', dot: 'bg-success' },
  muted: { bg: 'bg-muted', dot: 'bg-muted-foreground' },
  danger: { bg: 'bg-danger/12', dot: 'bg-danger' },
}

/**
 * Trạng thái nghiệp vụ (thiết kế §1): chữ + chấm màu trên nền nhạt — chữ luôn màu `foreground`
 * để đủ tương phản, ý nghĩa nằm ở chữ chứ không chỉ ở màu.
 */
export function StatusBadge({
  tone,
  children,
  className,
}: {
  tone: StatusTone
  children: ReactNode
  className?: string
}) {
  const t = tones[tone]
  return (
    <span
      data-tone={tone}
      className={cn(
        'inline-flex w-fit shrink-0 items-center gap-1.5 rounded-control px-2 py-0.5 text-xs font-medium whitespace-nowrap text-foreground',
        t.bg,
        className,
      )}
    >
      <span aria-hidden="true" className={cn('size-1.5 rounded-full', t.dot)} />
      {children}
    </span>
  )
}
