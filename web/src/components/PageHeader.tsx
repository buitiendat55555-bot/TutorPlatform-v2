import type { ReactNode } from 'react'

import { cn } from '@/lib/cn'

interface PageHeaderProps {
  title: ReactNode
  description?: ReactNode
  /** Hành động chính bên phải (mobile: xuống dòng, chiếm hết chiều rộng). */
  actions?: ReactNode
  /** Breadcrumb/link quay lại phía trên tiêu đề (chỉ trang chi tiết sâu). */
  eyebrow?: ReactNode
  className?: string
}

/** Tiêu đề trang (thiết kế §1): đậm `font-display` căn trái, mô tả phụ, hành động bên phải. */
export function PageHeader({ title, description, actions, eyebrow, className }: PageHeaderProps) {
  return (
    <header
      className={cn(
        'flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between sm:gap-8',
        className,
      )}
    >
      <div className="min-w-0">
        {eyebrow && <div className="mb-2 text-sm text-muted-foreground">{eyebrow}</div>}
        <h1 className="text-2xl font-extrabold text-foreground md:text-3xl">{title}</h1>
        {description && (
          <p className="mt-2 max-w-[70ch] text-base text-muted-foreground">{description}</p>
        )}
      </div>
      {actions && (
        <div className="flex shrink-0 flex-col gap-2 sm:flex-row sm:items-center [&>*]:w-full sm:[&>*]:w-auto">
          {actions}
        </div>
      )}
    </header>
  )
}
