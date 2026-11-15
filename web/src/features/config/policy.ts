import { queryOptions, useQuery } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type PublicConfig = components['schemas']['PublicConfigDto']

/**
 * Hằng chính sách lấy từ `GET /api/config` (một nguồn với backend, không nhân bản ở client).
 * Chỉ dùng để **hiển thị** (chữ, ẩn/hiện nút); quyền và điều kiện thật do API kiểm.
 * Mốc theo từng lịch (`paymentExpiresAt`, `cancellableUntil`, `releaseAfter`, `canJoinFrom/Until`)
 * vẫn ưu tiên lấy thẳng từ DTO; config chỉ cho những chỗ DTO không có mốc tuyệt đối.
 */
export interface Policy {
  paymentTimeoutMinutes: number
  freeCancellationHours: number
  disputeWindowHours: number
  joinBeforeMinutes: number
  joinAfterMinutes: number
  joinBeforeMs: number
  joinAfterMs: number
  /** Đặt trước tối thiểu / tối đa (lưới đặt lịch khoá ô ngoài cửa sổ; API vẫn kiểm lại). */
  minLeadTimeHours: number
  maxAdvanceDays: number
  minLeadMs: number
  maxAdvanceMs: number
  timeZone: string
}

export function toPolicy(dto: PublicConfig): Policy {
  const joinBefore = Number(dto.classroomJoinBeforeMinutes)
  const joinAfter = Number(dto.classroomJoinAfterMinutes)
  const minLead = Number(dto.minLeadTimeHours)
  const maxAdvance = Number(dto.maxAdvanceDays)
  return {
    paymentTimeoutMinutes: Number(dto.paymentTimeoutMinutes),
    freeCancellationHours: Number(dto.freeCancellationHours),
    disputeWindowHours: Number(dto.disputeWindowHours),
    joinBeforeMinutes: joinBefore,
    joinAfterMinutes: joinAfter,
    joinBeforeMs: joinBefore * 60_000,
    joinAfterMs: joinAfter * 60_000,
    minLeadTimeHours: minLead,
    maxAdvanceDays: maxAdvance,
    minLeadMs: minLead * 60 * 60_000,
    maxAdvanceMs: maxAdvance * 24 * 60 * 60_000,
    timeZone: dto.timeZone,
  }
}

export const policyQueryOptions = queryOptions({
  queryKey: ['config'] as const,
  queryFn: async ({ signal }) => toPolicy((await api.GET('/api/config', { signal })).data!),
  // Cấu hình gần như không đổi trong một phiên.
  staleTime: 60 * 60_000,
  gcTime: Infinity,
})

/** `undefined` khi đang tải/lỗi: nơi dùng ẩn câu chữ/nút phụ thuộc chính sách thay vì đoán số. */
export function usePolicy(): Policy | undefined {
  return useQuery(policyQueryOptions).data
}
