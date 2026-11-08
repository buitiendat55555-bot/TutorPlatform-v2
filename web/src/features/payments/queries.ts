import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useEffect, useState } from 'react'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'
import { bookingKeys } from '@/features/booking/queries'
import { walletKeys } from '@/features/wallet/queries'

import { POLL_INTERVAL_MS, POLL_TIMEOUT_MS } from './polling'

export type Payment = components['schemas']['PaymentDto']

export const paymentKeys = {
  detail: (txnRef: string) => ['payments', txnRef] as const,
}

/** Tạo URL thanh toán VNPay (hoặc cổng giả lập) cho lịch đang giữ chỗ. */
export function useCreatePayment(bookingId: string) {
  return useMutation({
    mutationFn: async () =>
      (await api.POST('/api/bookings/{id}/payments', { params: { path: { id: bookingId } } }))
        .data!,
    meta: { silent: true },
  })
}

/** Trả bằng số dư ví: thành công ⇒ lịch chuyển `Pending`, số dư ví đổi. */
export function usePayWithWallet(bookingId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async () =>
      (
        await api.POST('/api/bookings/{id}/pay-with-wallet', {
          params: { path: { id: bookingId } },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: (booking) => {
      queryClient.setQueryData(bookingKeys.detail(booking.id), booking)
      void queryClient.invalidateQueries({ queryKey: walletKeys.all })
      void queryClient.invalidateQueries({ queryKey: ['bookings', 'list'] })
    },
  })
}

export function isPaymentExpired(payment: Payment, now = Date.now()): boolean {
  return payment.status === 'Pending' && new Date(payment.expiresAt).getTime() <= now
}

/**
 * Trạng thái giao dịch sau khi quay về từ cổng (W11). IPN là nguồn sự thật nên **không tin
 * `status` trên URL**: hỏi `GET /api/payments/{txnRef}` mỗi 2 giây, tối đa 30 giây, dừng khi
 * `Succeeded`/`Failed`/hết hạn. `timedOut` = hết 30 giây mà vẫn `Pending`.
 */
export function usePaymentStatus(txnRef: string | null) {
  const queryClient = useQueryClient()
  const [startedAt] = useState(() => Date.now())
  const [deadlinePassed, setDeadlinePassed] = useState(false)
  useEffect(() => {
    const timer = setTimeout(() => setDeadlinePassed(true), POLL_TIMEOUT_MS)
    return () => clearTimeout(timer)
  }, [])
  const query = useQuery({
    queryKey: paymentKeys.detail(txnRef ?? ''),
    enabled: Boolean(txnRef),
    queryFn: async ({ signal }) => {
      const payment = (
        await api.GET('/api/payments/{txnRef}', { params: { path: { txnRef: txnRef! } }, signal })
      ).data!
      if (payment.status === 'Succeeded') {
        void queryClient.invalidateQueries({ queryKey: walletKeys.all })
        void queryClient.invalidateQueries({ queryKey: bookingKeys.all })
      }
      return payment
    },
    staleTime: 0,
    refetchInterval: (q) => {
      const p = q.state.data
      if (!p || p.status !== 'Pending' || isPaymentExpired(p)) return false
      return Date.now() - startedAt < POLL_TIMEOUT_MS ? POLL_INTERVAL_MS : false
    },
  })
  const payment = query.data
  const timedOut = payment?.status === 'Pending' && !isPaymentExpired(payment) && deadlinePassed
  return { ...query, timedOut }
}
