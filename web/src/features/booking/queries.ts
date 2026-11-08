import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'
import { walletKeys } from '@/features/wallet/queries'

export type Booking = components['schemas']['BookingDto']
export type BookingSession = components['schemas']['BookingSessionDto']
export type BookingSummary = components['schemas']['BookingSummaryDto']
export type BookingStatus = components['schemas']['BookingStatus']
export type CreateBookingCommand = components['schemas']['CreateBookingCommand']

export interface BookingListParams {
  as: 'student' | 'tutor'
  status: BookingStatus
  page: number
  pageSize: number
}

export const bookingKeys = {
  all: ['bookings'] as const,
  lists: ['bookings', 'list'] as const,
  list: (params: BookingListParams) => ['bookings', 'list', params] as const,
  detail: (id: string) => ['bookings', 'detail', id] as const,
}

export function useBooking(id: string) {
  return useQuery({
    queryKey: bookingKeys.detail(id),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/bookings/{id}', { params: { path: { id } }, signal })).data!,
  })
}

/** Lịch đặt của tôi theo vai trò + trạng thái, phân trang (W4, W12). */
export function useMyBookings(params: BookingListParams) {
  return useQuery({
    queryKey: bookingKeys.list(params),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/bookings', { params: { query: params }, signal })).data!,
    placeholderData: keepPreviousData,
  })
}

export function useCreateBooking() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: CreateBookingCommand) =>
      (await api.POST('/api/bookings', { body })).data!,
    // Lỗi hiển thị ngay trong form (thông điệp + làm mới lưới), không bật toast chung.
    meta: { silent: true },
    onSuccess: (booking) => {
      queryClient.setQueryData(bookingKeys.detail(booking.id), booking)
      void queryClient.invalidateQueries({ queryKey: bookingKeys.lists })
    },
  })
}

/** Sau thao tác đổi trạng thái lịch: cập nhật chi tiết, làm mới danh sách và ví (W4). */
function useBookingChanged() {
  const queryClient = useQueryClient()
  return (booking?: Booking) => {
    if (booking) queryClient.setQueryData(bookingKeys.detail(booking.id), booking)
    void queryClient.invalidateQueries({ queryKey: bookingKeys.all })
    void queryClient.invalidateQueries({ queryKey: walletKeys.all })
  }
}

export function useCancelBooking(id: string) {
  const changed = useBookingChanged()
  return useMutation({
    mutationFn: async (reason: string | null) =>
      (
        await api.POST('/api/bookings/{id}/cancel', {
          params: { path: { id } },
          body: { reason },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: (booking) => changed(booking),
  })
}

/** Gia sư xác nhận lịch đang chờ (Pending ⇒ Confirmed). */
export function useConfirmBooking() {
  const changed = useBookingChanged()
  return useMutation({
    mutationFn: async (id: string) =>
      (await api.POST('/api/bookings/{id}/confirm', { params: { path: { id } } })).data!,
    meta: { silent: true },
    onSuccess: (booking) => changed(booking),
  })
}

/** Gia sư từ chối lịch đang chờ — học phí hoàn về ví học viên. */
export function useRejectBooking() {
  const changed = useBookingChanged()
  return useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason: string }) =>
      (
        await api.POST('/api/bookings/{id}/reject', {
          params: { path: { id } },
          body: { reason },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: (booking) => changed(booking),
  })
}

/** Gia sư chốt buổi đã qua giờ: hoàn thành hoặc học viên vắng mặt (bắt đầu cửa sổ khiếu nại 24 giờ). */
export function useCloseSession(id: string) {
  const changed = useBookingChanged()
  return useMutation({
    mutationFn: async ({ sessionId, outcome }: { sessionId: string; outcome: SessionOutcome }) => {
      const path = { id, sessionId }
      const res =
        outcome === 'completed'
          ? await api.POST('/api/bookings/{id}/sessions/{sessionId}/complete', {
              params: { path },
            })
          : await api.POST('/api/bookings/{id}/sessions/{sessionId}/no-show', {
              params: { path },
            })
      return res.data!
    },
    meta: { silent: true },
    onSuccess: (booking) => changed(booking),
  })
}

export type SessionOutcome = 'completed' | 'noShow'

export function useCreateReview(id: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (body: { rating: number; comment: string | null }) =>
      (await api.POST('/api/bookings/{id}/review', { params: { path: { id } }, body })).data!,
    meta: { silent: true },
    onSuccess: (review) => {
      queryClient.setQueryData<Booking>(bookingKeys.detail(id), (old) =>
        old ? { ...old, hasReview: true } : old,
      )
      void queryClient.invalidateQueries({ queryKey: bookingKeys.all })
      void queryClient.invalidateQueries({ queryKey: ['tutors', 'detail', review.tutorId] })
      void queryClient.invalidateQueries({ queryKey: ['tutors', 'reviews', review.tutorId] })
    },
  })
}

export function useOpenDispute(id: string) {
  const changed = useBookingChanged()
  return useMutation({
    mutationFn: async ({ sessionId, reason }: { sessionId: string; reason: string }) =>
      (
        await api.POST('/api/bookings/{id}/sessions/{sessionId}/dispute', {
          params: { path: { id, sessionId } },
          body: { reason },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}
