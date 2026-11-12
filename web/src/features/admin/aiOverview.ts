import type { StatusTone } from '@/components/StatusBadge'
import { strings } from '@/lib/i18n/vi'

import type { AiHealth } from './queries'

const h = strings.admin.ai.health

export const AI_PERIODS = [7, 14, 30] as const
export type AiPeriod = (typeof AI_PERIODS)[number]

/** `?ngay=` ⇒ một trong 7/14/30 (giá trị lạ ⇒ 7, mặc định của API). */
export function parsePeriod(value: string | null): AiPeriod {
  const n = Number(value)
  return (AI_PERIODS as readonly number[]).includes(n) ? (n as AiPeriod) : 7
}

/** Một trạng thái tổng cho máy chạy mô hình: ưu tiên lỗi nặng nhất. */
export function healthState(health: AiHealth): { tone: StatusTone; label: string } {
  if (!health.enabled) return { tone: 'muted', label: h.disabled }
  if (!health.reachable) return { tone: 'danger', label: h.unreachable }
  if (health.circuitOpen) return { tone: 'warning', label: h.circuitOpen }
  if (!health.chatModelReady || !health.embeddingModelReady)
    return { tone: 'warning', label: h.modelMissing }
  return { tone: 'success', label: h.ready }
}

/** Số đếm từ API (`number | string` theo OpenAPI int32) ⇒ number. */
export function toCount(v: number | string | null | undefined): number {
  return v == null ? 0 : Number(v) || 0
}

/** Thời gian ms dễ đọc: < 1000 ⇒ `850 ms`, còn lại `2,1 s`. `null` ⇒ `—`. */
export function formatMs(value: number | string | null | undefined): string {
  if (value == null || value === '') return '—'
  const ms = Number(value)
  if (!Number.isFinite(ms)) return '—'
  if (ms < 1000) return `${Math.round(ms)} ms`
  return `${(ms / 1000).toLocaleString('vi-VN', { maximumFractionDigits: 1 })} s`
}

/** Tỉ lệ phần trăm làm tròn, `total` = 0 ⇒ 0. */
export function percent(part: number, total: number): number {
  return total > 0 ? Math.round((part / total) * 100) : 0
}

const WEEKDAY = ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'] as const

/** `2026-11-06` (ngày theo giờ VN từ API) ⇒ `T6 06/11` — không qua múi giờ trình duyệt. */
export function formatDay(day: string): string {
  const [y, m, d] = day.split('-').map(Number)
  if (!y || !m || !d) return day
  const weekday = WEEKDAY[new Date(Date.UTC(y, m - 1, d)).getUTCDay()]
  return `${weekday} ${String(d).padStart(2, '0')}/${String(m).padStart(2, '0')}`
}
