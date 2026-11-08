import type { ReactNode } from 'react'

import { DeskIllustration } from '@/components/Illustrations'
import { strings } from '@/lib/i18n/vi'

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
