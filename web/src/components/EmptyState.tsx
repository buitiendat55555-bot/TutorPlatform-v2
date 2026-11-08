import type { ReactNode } from 'react'

import { cn } from '@/lib/cn'

/** Minh hoạ nét đơn sắc `primary`: trang sổ mở và kính lúp (dùng chung cho trạng thái rỗng). */
function EmptyIllustration() {
  return (
    <svg
      viewBox="0 0 160 120"
      className="h-auto w-36 text-primary"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <path d="M22 30c18-6 38-6 56 4v66c-18-10-38-10-56-4z" />
      <path d="M78 34c18-10 38-10 56-4v66c-18-6-38-6-56 4" />
      <path d="M34 46c10-2 22-1 32 3M34 58c10-2 22-1 32 3M34 70c8-1 16-1 24 1" opacity=".5" />
      <circle cx="108" cy="62" r="14" />
      <path d="M118 72l14 14" />
    </svg>
  )
}

interface EmptyStateProps {
  title: string
  description?: string
  action?: ReactNode
  illustration?: ReactNode
  className?: string
}

/** Trạng thái rỗng: minh hoạ ≤ 160px + 1 câu + 1 hành động, căn giữa (ngoại lệ duy nhất). */
export function EmptyState({
  title,
  description,
  action,
  illustration,
  className,
}: EmptyStateProps) {
  return (
    <div
      className={cn(
        'flex flex-col items-center gap-4 rounded-card border border-border bg-surface px-6 py-12 text-center',
        className,
      )}
    >
      {illustration ?? <EmptyIllustration />}
      <div className="max-w-[48ch]">
        <h2 className="font-sans text-lg font-semibold tracking-normal text-foreground">{title}</h2>
        {description && <p className="mt-1 text-sm text-muted-foreground">{description}</p>}
      </div>
      {action}
    </div>
  )
}
