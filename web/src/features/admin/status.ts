import type { StatusTone } from '@/components/StatusBadge'

import type { TutorStatus } from './queries'

/** Số trang từ `?trang=` (≥ 1). */
export function pageFrom(params: URLSearchParams): number {
  return Math.max(1, Number.parseInt(params.get('trang') ?? '1', 10) || 1)
}

/** Chọn giá trị theo slug trên URL (W18: tiếng Việt không dấu), mặc định phần tử đầu. */
export function fromSlug<K extends string>(
  slugs: Record<K, string>,
  slug: string | null,
  fallback: K,
): K {
  return (Object.keys(slugs) as K[]).find((k) => slugs[k] === slug) ?? fallback
}

export const TUTOR_STATUS_SLUG: Record<TutorStatus, string> = {
  Pending: 'cho-duyet',
  Approved: 'da-duyet',
  Rejected: 'tu-choi',
}

export function tutorStatusFrom(slug: string | null): TutorStatus {
  return fromSlug(TUTOR_STATUS_SLUG, slug, 'Pending')
}

export const TUTOR_TONE: Record<TutorStatus, StatusTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'muted',
}
