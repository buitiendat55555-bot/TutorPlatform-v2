import { Link } from 'react-router'

import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

/** Logo chữ serif (không biểu tượng): link về trang chủ. */
export function Brand({ to = '/', className }: { to?: string; className?: string }) {
  return (
    <Link
      to={to}
      aria-label={strings.shell.header.homeLabel}
      className={cn(
        'inline-flex min-h-11 items-center rounded-control font-serif text-lg font-semibold tracking-tight text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
        className,
      )}
    >
      {strings.app.name}
    </Link>
  )
}
