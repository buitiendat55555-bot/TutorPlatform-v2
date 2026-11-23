import { Link } from 'react-router'

import { cn } from '@/lib/cn'

import { blogListPath } from '../paths'

interface TagChipProps {
  tag: string
  active?: boolean
  className?: string
}

/** Chủ đề dạng chip viền; bấm để lọc danh sách theo chủ đề. */
export function TagChip({ tag, active = false, className }: TagChipProps) {
  return (
    <Link
      to={blogListPath({ tag })}
      aria-current={active ? 'true' : undefined}
      className={cn(
        'inline-flex min-h-10 items-center rounded-full border px-3 text-sm transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-8',
        active
          ? 'border-primary bg-primary-soft text-foreground'
          : 'border-border text-muted-foreground hover:border-primary hover:text-foreground',
        className,
      )}
    >
      {tag}
    </Link>
  )
}
