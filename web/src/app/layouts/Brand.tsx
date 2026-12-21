import { Link } from 'react-router'

import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

/**
 * Biểu tượng Gia Sư Việt (Đợt 16, `docs/brand/logo-options.html` phương án C): ô vuông bo xanh bảng có
 * mép dày, cuốn vở ô li mở và bóng nói vàng mai có ba chấm "đang trả lời" trỏ xuống gáy vở (trợ giảng AI
 * trả lời từ tài liệu buổi học). Cùng hình học (khung 48×48) với `BrandMark` của app
 * (mobile/lib/core/widgets/ds/brand_logo.dart), `public/logo.svg` và `docs/brand/logo.svg`. Màu cố định ở
 * cả hai chế độ (token `--brand-*`). Chỉ trang trí.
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
      <rect width="48" height="48" rx="12" fill="var(--brand-edge)" />
      <rect width="48" height="45" rx="12" fill="var(--brand-bg)" />
      <path
        d="M23.2 26C19.5 23.6 14 23.2 9 24.4V38.4C14 37.2 19.5 37.6 23.2 40Z"
        fill="var(--brand-page)"
      />
      <path
        d="M24.8 26C28.5 23.6 34 23.2 39 24.4V38.4C34 37.2 28.5 37.6 24.8 40Z"
        fill="var(--brand-page)"
      />
      <path
        d="M12 29.2C15.2 28.6 18.6 28.9 21 30.2M12 33.4C15.2 32.8 18.6 33.1 21 34.4M36 29.2C32.8 28.6 29.4 28.9 27 30.2M36 33.4C32.8 32.8 29.4 33.1 27 34.4"
        fill="none"
        stroke="var(--brand-rule)"
        strokeWidth="1.3"
        strokeLinecap="round"
      />
      <path
        d="M21.5 6H26.5A6.5 6.5 0 0 1 33 12.5A6.5 6.5 0 0 1 26.5 19H26.6L24 22.6L21.4 19H21.5A6.5 6.5 0 0 1 15 12.5A6.5 6.5 0 0 1 21.5 6Z"
        fill="var(--brand-sun)"
      />
      <circle cx="19.6" cy="12.5" r="1.6" fill="var(--brand-dot)" />
      <circle cx="24" cy="12.5" r="1.6" fill="var(--brand-dot)" />
      <circle cx="28.4" cy="12.5" r="1.6" fill="var(--brand-dot)" />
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
