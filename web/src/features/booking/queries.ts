import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type Booking = components['schemas']['BookingDto']
export type CreateBookingCommand = components['schemas']['CreateBookingCommand']

export const bookingKeys = {
  all: ['bookings'] as const,
  detail: (id: string) => ['bookings', 'detail', id] as const,
}

export function useBooking(id: string) {
  return useQuery({
    queryKey: bookingKeys.detail(id),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/bookings/{id}', { params: { path: { id } }, signal })).data!,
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
      void queryClient.invalidateQueries({ queryKey: ['bookings', 'list'] })
    },
  })
}
