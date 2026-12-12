import { Link } from 'react-router'

import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

/**
 * Biểu tượng Gia Sư Việt (nhận diện "Vở ô li", ADR 0026): ô vuông bo xanh bảng có mép dày, trang vở
 * gấp góc với ba dòng kẻ và dấu tích viết tay, chấm vàng mai ở góc. Cùng hình học (khung 48×48) với
 * `BrandMark` của app (mobile/lib/core/widgets/ds/brand_logo.dart) và `public/logo.svg`. Màu logo cố
 * định ở cả hai chế độ (token `--brand-*`), riêng chấm vàng theo `--highlight`. Chỉ trang trí.
 */
export function BrandMark({ size = 32, className }: { size?: number; className?: string }) {
  return (
    <svg
      viewBox="0 0 48 48"
      width={size}
      height={size}
      aria-hidden="true"
      focusable="false"
      className={cn('shrink-0', className)}
    >
      <rect width="48" height="48" rx="13" fill="var(--brand-edge)" />
      <rect width="48" height="45" rx="13" fill="var(--brand-bg)" />
      <path d="M12 10H29L36 17V37Q36 38 35 38H13Q12 38 12 37Z" fill="var(--brand-page)" />
      <path d="M29 10V17H36Z" fill="var(--brand-rule)" />
      <path d="M15 21H33M15 26H33M15 31H33" stroke="var(--brand-rule)" strokeWidth="1" />
      <path
        d="M16.5 24.5Q19 27 21.5 30.5Q25.5 21 32.5 16.5"
        fill="none"
        stroke="var(--brand-tick)"
        strokeWidth="3.4"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
      <circle cx="38.5" cy="9.5" r="4.5" fill="var(--highlight)" />
    </svg>
  )
}

/** Logo (biểu tượng + chữ "Gia Sư Việt"): link về trang chủ. */
export function Brand({ to = '/', className }: { to?: string; className?: string }) {
  return (
    <Link
      to={to}
      aria-label={strings.shell.header.homeLabel}
      className={cn(
        'inline-flex min-h-11 items-center gap-2.5 rounded-control font-display text-lg font-extrabold text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
        className,
      )}
    >
      <BrandMark size={32} />
      <span>{strings.app.name}</span>
    </Link>
  )
}
