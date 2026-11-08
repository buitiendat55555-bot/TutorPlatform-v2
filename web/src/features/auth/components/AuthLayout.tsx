import type { ReactNode } from 'react'

import { strings } from '@/lib/i18n/vi'

/** Minh hoạ nét đơn sắc: bàn học với đèn, chồng sách và vở mở (thay ảnh chụp tới GĐ8). */
function DeskIllustration() {
  return (
    <svg
      viewBox="0 0 480 320"
      className="h-auto w-full max-w-md text-primary"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      {/* mặt bàn */}
      <path d="M24 250h432M60 250v52M420 250v52" />
      {/* đèn bàn */}
      <path d="M96 250h56M124 250V158l38-46" />
      <path d="M140 92l46 22-22 42-46-22z" fill="currentColor" fillOpacity=".12" />
      <path d="M170 152c10 18 6 40-6 54" opacity=".35" strokeDasharray="4 8" />
      {/* chồng sách */}
      <rect x="300" y="222" width="120" height="28" rx="3" />
      <rect x="310" y="196" width="104" height="26" rx="3" fill="currentColor" fillOpacity=".12" />
      <rect x="296" y="172" width="112" height="24" rx="3" />
      <path d="M320 230h70M326 205h50M312 180h60" opacity=".45" />
      {/* vở mở */}
      <path d="M186 248c22-10 46-12 66-4 20-8 44-6 66 4" />
      <path d="M186 248l8-46c20-8 40-8 58 2 18-10 38-10 58-2l8 46" />
      <path d="M252 204v40" />
      <path
        d="M204 216c12-4 24-4 36 0M206 228c10-3 20-3 30 0M266 216c12-4 24-4 36 0"
        opacity=".5"
      />
      {/* cốc */}
      <path d="M410 150h28v30c0 8-6 14-14 14s-14-6-14-14z" />
      <path d="M438 158c8 0 12 4 12 9s-4 9-12 9" />
    </svg>
  )
}

/**
 * Bố cục trang xác thực (thiết kế §4.9): 1440 hai cột 5/7 — trái form (max-w-sm), phải minh hoạ
 * + trích dẫn serif nghiêng; 390 một cột, ẩn minh hoạ.
 */
export function AuthLayout({ children }: { children: ReactNode }) {
  const a = strings.auth.aside
  return (
    <div className="mx-auto grid max-w-6xl gap-12 px-4 py-10 sm:px-6 md:py-16 lg:grid-cols-12 lg:gap-16 lg:px-8 lg:py-20">
      <div className="w-full max-w-sm lg:col-span-5">{children}</div>
      <aside className="hidden flex-col justify-between gap-10 rounded-card bg-primary-soft p-10 lg:col-span-7 lg:flex">
        <DeskIllustration />
        <figure className="max-w-[46ch]">
          <blockquote className="font-serif text-xl leading-snug text-foreground italic">
            {a.quote}
          </blockquote>
          <figcaption className="mt-4 text-sm text-muted-foreground">{a.caption}</figcaption>
        </figure>
      </aside>
    </div>
  )
}

export function AuthHeading({ title, description }: { title: string; description?: string }) {
  return (
    <div>
      <h1 className="text-3xl font-semibold text-foreground">{title}</h1>
      {description && <p className="mt-3 text-base text-muted-foreground">{description}</p>}
    </div>
  )
}

/** Khối lỗi chung của form: `role="alert"`, viền `danger` (không xoá dữ liệu đã nhập). */
export function FormAlert({ children }: { children: ReactNode }) {
  return (
    <div
      role="alert"
      className="rounded-card border border-danger bg-surface p-4 text-sm text-foreground"
    >
      {children}
    </div>
  )
}
