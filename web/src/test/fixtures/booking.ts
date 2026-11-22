import { http, HttpResponse } from 'msw'

import type { components } from '@/api/generated/schema'
import { authStore } from '@/features/auth'
import { authResponse, meResponse, studentUser } from '@/test/fixtures/auth'
import { TUTOR_ID } from '@/test/fixtures/tutors'
import { apiUrl, server } from '@/test/msw'

type Booking = components['schemas']['BookingDto']
type Payment = components['schemas']['PaymentDto']

export const BOOKING_ID = '44444444-4444-4444-8444-444444444444'

/** Đăng nhập sẵn học viên (access token trong bộ nhớ) + `/api/users/me`, `/api/auth/refresh`. */
export function signInStudent() {
  authStore.setSession(authResponse(studentUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(studentUser))),
    // App khởi động thấy `tp.rt` thì làm mới phiên một lần.
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(studentUser))),
  )
}

/** Giữ chỗ trong fixture (như mặc định backend); chỉ để dựng `paymentExpiresAt` giả. */
const FIXTURE_HOLD_MS = 15 * 60_000

/**
 * Lịch mẫu. `paymentExpiresAt` tự tính như backend (`createdAt` + 15 phút khi đang chờ thanh
 * toán, ngược lại `null`) trừ khi test truyền rõ.
 */
export function booking(overrides: Partial<Booking> = {}): Booking {
  const b = baseBooking(overrides)
  if ('paymentExpiresAt' in overrides) return b
  return {
    ...b,
    paymentExpiresAt:
      b.status === 'AwaitingPayment'
        ? new Date(new Date(b.createdAt).getTime() + FIXTURE_HOLD_MS).toISOString()
        : null,
  }
}

function baseBooking(overrides: Partial<Booking>): Booking {
  return {
    id: BOOKING_ID,
    type: 'Single',
    mode: 'Online',
    status: 'AwaitingPayment',
    studentId: studentUser.id,
    studentName: studentUser.fullName,
    tutorId: TUTOR_ID,
    tutorName: 'Nguyễn Thị Lan',
    subjectId: 'sub-toan',
    subjectName: 'Toán',
    gradeLevelId: 'grade-thpt',
    gradeLevelName: 'THPT',
    hourlyRate: 250000,
    totalAmount: 375000,
    discountAmount: 0,
    couponCode: null,
    payableAmount: 375000,
    rejectionReason: null,
    cancelReason: null,
    cancelledBy: null,
    cancelledAt: null,
    createdAt: new Date(Date.now() - 60_000).toISOString(),
    sessions: [
      {
        id: 's1',
        startsAt: '2026-11-11T12:00:00Z',
        endsAt: '2026-11-11T13:30:00Z',
        durationMinutes: 90,
        amount: 375000,
        discountAmount: 0,
        status: 'Scheduled',
        payoutStatus: 'Unpaid',
        releaseAfter: null,
        completedAt: null,
        completedAutomatically: false,
      },
    ],
    hasReview: false,
    paymentExpiresAt: null,
    cancellableUntil: null,
    ...overrides,
  }
}

export function payment(overrides: Partial<Payment> = {}): Payment {
  return {
    txnRef: 'TP2611070001',
    bookingId: BOOKING_ID,
    amount: 375000,
    provider: 'Simulated',
    status: 'Pending',
    responseCode: null,
    createdAt: new Date().toISOString(),
    expiresAt: new Date(Date.now() + 15 * 60_000).toISOString(),
    processedAt: null,
    discountAmount: 0,
    couponCode: null,
    ...overrides,
  }
}
