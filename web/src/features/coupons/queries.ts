import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type Coupon = components['schemas']['CouponDto']
export type CouponKind = NonNullable<components['schemas']['CouponKind']>
export type CouponRequest = components['schemas']['CouponRequest']
export type CouponRedemption = components['schemas']['CouponRedemptionDto']
export type CouponValidation = components['schemas']['CouponValidationDto']

export const COUPON_PAGE_SIZE = 20
export const REDEMPTION_PAGE_SIZE = 10

export interface CouponListParams {
  search: string
  /** `undefined` ⇒ mọi trạng thái. */
  isActive: boolean | undefined
  page: number
}

export const couponKeys = {
  all: ['admin', 'coupons'] as const,
  list: (p: CouponListParams) => ['admin', 'coupons', 'list', p] as const,
  redemptions: (id: string, page: number) => ['admin', 'coupons', 'redemptions', id, page] as const,
}

/**
 * Học viên kiểm mã trước khi giữ chỗ (`POST /api/coupons/validate`, 10 lần/phút). Mã không dùng
 * được vẫn trả 200 `valid=false` kèm `reason`; lỗi (429, mạng) hiển thị ngay ở ô mã.
 */
export function useValidateCoupon() {
  return useMutation({
    mutationFn: async (body: { code: string; amount: number }) =>
      (await api.POST('/api/coupons/validate', { body })).data!,
    meta: { silent: true },
  })
}

// ---------- Quản trị ----------

export function useAdminCoupons(params: CouponListParams) {
  const { search, isActive, page } = params
  return useQuery({
    queryKey: couponKeys.list(params),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/coupons', {
          params: {
            query: {
              page,
              pageSize: COUPON_PAGE_SIZE,
              ...(search ? { search } : {}),
              ...(isActive === undefined ? {} : { isActive }),
            },
          },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

export function useCouponRedemptions(id: string | null, page: number) {
  return useQuery({
    queryKey: couponKeys.redemptions(id ?? '', page),
    enabled: id !== null,
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/coupons/{id}/redemptions', {
          params: { path: { id: id! }, query: { page, pageSize: REDEMPTION_PAGE_SIZE } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

function useCouponsChanged() {
  const queryClient = useQueryClient()
  return () => void queryClient.invalidateQueries({ queryKey: couponKeys.all })
}

export function useCreateCoupon() {
  const changed = useCouponsChanged()
  return useMutation({
    mutationFn: async (body: CouponRequest) =>
      (await api.POST('/api/admin/coupons', { body })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useUpdateCoupon() {
  const changed = useCouponsChanged()
  return useMutation({
    mutationFn: async ({ id, body }: { id: string; body: CouponRequest }) =>
      (await api.PUT('/api/admin/coupons/{id}', { params: { path: { id } }, body })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

/** Body PUT đầy đủ từ mã hiện có (bật/tắt nhanh chỉ đổi `isActive`). */
export function toRequest(c: Coupon, patch: Partial<CouponRequest> = {}): CouponRequest {
  return {
    code: c.code,
    kind: c.kind,
    value: c.value,
    maxDiscount: c.maxDiscount,
    minOrderAmount: c.minOrderAmount,
    validFrom: c.validFrom,
    validUntil: c.validUntil,
    maxRedemptions: c.maxRedemptions,
    perUserLimit: c.perUserLimit,
    isActive: c.isActive,
    ...patch,
  }
}
