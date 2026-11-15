import { strings } from '@/lib/i18n/vi'

import type { XpKind } from './queries'

const t = strings.gamification.recent

/** Nhãn tiếng Việt cho loại cộng điểm; loại lạ (backend thêm mới) ⇒ nhãn chung. */
export function xpKindLabel(kind: XpKind | string): string {
  return (t.kinds as Record<string, string>)[kind] ?? t.kindFallback
}
