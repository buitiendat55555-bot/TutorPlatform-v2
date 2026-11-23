import { useQuery } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type GamificationSummary = components['schemas']['GamificationSummaryDto']
export type Badge = components['schemas']['BadgeDto']
export type RecentXp = components['schemas']['RecentXpDto']
export type XpKind = components['schemas']['XpKind']

export const gamificationKeys = {
  all: ['gamification'] as const,
  me: ['gamification', 'me'] as const,
}

/** `GET /api/gamification/me`: chỉ dữ liệu của chính người đăng nhập. */
export function useMyGamification(enabled = true) {
  return useQuery({
    queryKey: gamificationKeys.me,
    queryFn: async ({ signal }) => (await api.GET('/api/gamification/me', { signal })).data!,
    enabled,
  })
}

export interface LevelProgress {
  level: number
  totalXp: number
  into: number
  /** Độ rộng của cấp hiện tại (API gọi là `xpForNextLevel`). */
  width: number
  remaining: number
  /** 0–100, làm tròn xuống để không báo "100%" khi chưa lên cấp. */
  percent: number
}

/** Tiến độ trong cấp: `xpIntoLevel / xpForNextLevel`; còn thiếu = độ rộng − đã có. */
export function levelProgress(s: GamificationSummary): LevelProgress {
  const into = Math.max(0, Number(s.xpIntoLevel))
  const width = Math.max(1, Number(s.xpForNextLevel))
  return {
    level: Number(s.level),
    totalXp: Number(s.totalXp),
    into,
    width,
    remaining: Math.max(0, width - into),
    percent: Math.min(100, Math.floor((into / width) * 100)),
  }
}
