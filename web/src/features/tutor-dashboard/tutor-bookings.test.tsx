import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import type { components } from '@/api/generated/schema'
import { authStore } from '@/features/auth'
import { authResponse, meResponse, tutorUser } from '@/test/fixtures/auth'
import { booking, BOOKING_ID } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { canCloseSession, splitConfirmed } from './rules'

type Session = components['schemas']['BookingSessionDto']
type Summary = components['schemas']['BookingSummaryDto']
type Booking = components['schemas']['BookingDto']

/** 21:00 thứ Tư 11/11/2026 giờ VN (14:00Z). Buổi mẫu 19:00–20:30 VN (12:00–13:30Z) đã xong. */
const NOW = new Date('2026-11-11T14:00:00Z')

function signInTutor() {
  authStore.setSession(authResponse(tutorUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
    http.get(apiUrl('/api/tutors/me/profile'), () =>
      HttpResponse.json({
        id: 'tp-1',
        status: 'Approved',
        rejectionReason: null,
        hourlyRate: 250000,
        teachingMode: 'Online',
        bio: null,
        yearsOfExperience: 5,
        area: null,
        introVideoUrl: null,
        ratingAverage: 4.8,
        reviewCount: 12,
        subjects: [],
        certificates: [],
        createdAt: '2026-10-01T00:00:00Z',
        updatedAt: null,
      }),
    ),
    http.get(apiUrl('/api/wallet'), () =>
      HttpResponse.json({ available: 2400000, escrow: 1000000, withdrawalHold: 0 }),
    ),
  )
}

function session(overrides: Partial<Session> = {}): Session {
  return {
    id: 's1',
    startsAt: '2026-11-11T12:00:00Z',
    endsAt: '2026-11-11T13:30:00Z',
    durationMinutes: 90,
    amount: 375000,
    discountAmount: 0,
    status: 'Scheduled',
    payoutStatus: 'Held',
    releaseAfter: null,
    completedAt: null,
    completedAutomatically: false,
    ...overrides,
  }
}

function summary(overrides: Partial<Summary> = {}): Summary {
  return {
    id: BOOKING_ID,
    type: 'Single',
    mode: 'Online',
    status: 'Pending',
    counterpartName: 'Lê Minh Anh',
    subjectName: 'Toán',
    gradeLevelName: 'THPT',
    nextSessionStartsAt: '2026-11-13T12:00:00Z',
    sessionCount: 1,
    totalAmount: 375000,
    discountAmount: 0,
    couponCode: null,
    payableAmount: 375000,
    createdAt: '2026-11-11T10:00:00Z',
    hasReview: false,
    nextSessionId: null,
    nextSessionEndsAt: null,
    paymentExpiresAt: null,
    cancellableUntil: null,
    ...overrides,
  }
}

function paged<T>(items: T[]) {
  return { items, page: 1, pageSize: 10, totalCount: items.length, totalPages: 1 }
}

/** Danh sách lịch theo `status`; trả về mảng các query đã gọi để kiểm invalidate. */
function mockLists(byStatus: Partial<Record<string, Summary[]>>) {
  const calls: URLSearchParams[] = []
  server.use(
    http.get(apiUrl('/api/bookings'), ({ request }) => {
      const q = new URL(request.url).searchParams
      calls.push(q)
      return HttpResponse.json(paged(byStatus[q.get('status') ?? ''] ?? []))
    }),
  )
  return calls
}

function mockDetail(b: Booking) {
  server.use(http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () => HttpResponse.json(b)))
}

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(NOW)
  signInTutor()
})

afterEach(() => {
  vi.useRealTimers()
})

describe('rules', () => {
  const now = NOW.getTime()
  it('chốt buổi chỉ sau giờ kết thúc, lịch đã xác nhận/đã huỷ, buổi còn Scheduled', () => {
    const s = session()
    expect(canCloseSession({ status: 'Confirmed' }, s, now)).toBe(true)
    expect(
      canCloseSession({ status: 'Confirmed' }, s, new Date('2026-11-11T13:29:59Z').getTime()),
    ).toBe(false)
    expect(
      canCloseSession({ status: 'Confirmed' }, s, new Date('2026-11-11T13:30:00Z').getTime()),
    ).toBe(true)
    expect(canCloseSession({ status: 'Cancelled' }, s, now)).toBe(true)
    expect(canCloseSession({ status: 'Pending' }, s, now)).toBe(false)
    expect(canCloseSession({ status: 'Confirmed' }, { ...s, status: 'Completed' }, now)).toBe(false)
  })

  it('tách lịch đã xác nhận: cần chốt (đã tới giờ) và sắp tới (tăng dần)', () => {
    const a = summary({ id: 'a', status: 'Confirmed', nextSessionStartsAt: '2026-11-20T12:00:00Z' })
    const b = summary({ id: 'b', status: 'Confirmed', nextSessionStartsAt: '2026-11-12T12:00:00Z' })
    const c = summary({ id: 'c', status: 'Confirmed', nextSessionStartsAt: '2026-11-11T12:00:00Z' })
    const none = summary({ id: 'd', status: 'Confirmed', nextSessionStartsAt: null })
    const r = splitConfirmed([a, b, c, none], NOW.getTime())
    expect(r.toClose.map((x) => x.id)).toEqual(['c'])
    expect(r.upcoming.map((x) => x.id)).toEqual(['b', 'a'])
  })
})

describe('TutorHomePage', () => {
  it('xác nhận yêu cầu ⇒ POST confirm rồi làm mới danh sách', async () => {
    const calls = mockLists({ Pending: [summary()], Confirmed: [] })
    let confirmed = 0
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/confirm`), () => {
        confirmed += 1
        return HttpResponse.json(booking({ status: 'Confirmed' }))
      }),
    )
    const user = userEvent.setup()
    renderRoute('/gia-su-cua-toi')

    expect(await screen.findByRole('heading', { name: /Chào thầy\/cô Lan/ })).toBeInTheDocument()
    const before = calls.length
    await user.click(await screen.findByRole('button', { name: 'Xác nhận lịch của Lê Minh Anh' }))
    await waitFor(() => expect(confirmed).toBe(1))
    await waitFor(() => expect(calls.length).toBeGreaterThan(before))
    expect(await screen.findByText(/Đã xác nhận lịch/)).toBeInTheDocument()
  })

  it('từ chối bắt buộc lý do; có lý do ⇒ POST reject kèm lý do', async () => {
    mockLists({ Pending: [summary()], Confirmed: [] })
    const bodies: unknown[] = []
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/reject`), async ({ request }) => {
        bodies.push(await request.json())
        return HttpResponse.json(booking({ status: 'Rejected' }))
      }),
    )
    const user = userEvent.setup()
    renderRoute('/gia-su-cua-toi')

    await user.click(await screen.findByRole('button', { name: 'Từ chối lịch của Lê Minh Anh' }))
    const dialog = await screen.findByRole('dialog')
    expect(within(dialog).getByText(/375\.000/)).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'Từ chối lịch' }))
    expect(await within(dialog).findByText(/Nhập lý do/)).toBeInTheDocument()
    expect(bodies).toHaveLength(0)

    await user.type(within(dialog).getByLabelText('Lý do từ chối'), 'Tuần này thầy bận')
    await user.click(within(dialog).getByRole('button', { name: 'Từ chối lịch' }))
    await waitFor(() => expect(bodies).toEqual([{ reason: 'Tuần này thầy bận' }]))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('rỗng ⇒ câu hướng dẫn; buổi đã tới giờ ⇒ mục "Buổi cần chốt"', async () => {
    mockLists({
      Pending: [],
      Confirmed: [
        summary({ status: 'Confirmed', nextSessionStartsAt: '2026-11-11T12:00:00Z' }),
        summary({ id: 'later', status: 'Confirmed', counterpartName: 'Trần Gia Bảo' }),
      ],
    })
    renderRoute('/gia-su-cua-toi')
    expect(await screen.findByText(/Không có yêu cầu nào đang chờ/)).toBeInTheDocument()
    const close = await screen.findByRole('region', { name: /Buổi cần chốt/ })
    expect(within(close).getByRole('link', { name: 'Chốt buổi' })).toHaveAttribute(
      'href',
      `/bookings/${BOOKING_ID}`,
    )
    const upcoming = screen.getByRole('region', { name: /Buổi sắp tới/ })
    expect(within(upcoming).getByText(/Trần Gia Bảo/)).toBeInTheDocument()
    expect(screen.getByText('2.400.000 ₫')).toBeInTheDocument()
  })

  it('lỗi tải ⇒ thử lại', async () => {
    let fail = true
    server.use(
      http.get(apiUrl('/api/bookings'), ({ request }) => {
        if (fail && new URL(request.url).searchParams.get('status') === 'Pending')
          return problem(500)
        return HttpResponse.json(paged([]))
      }),
    )
    const user = userEvent.setup()
    renderRoute('/gia-su-cua-toi')
    expect(
      await screen.findByText('Chưa tải được yêu cầu đặt lịch', {}, { timeout: 4000 }),
    ).toBeInTheDocument()
    fail = false
    await user.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByText(/Không có yêu cầu nào đang chờ/)).toBeInTheDocument()
  })
})

describe('TutorBookingsPage', () => {
  it('mặc định tab Chờ xác nhận với as=tutor; đổi tab ghi URL', async () => {
    const calls = mockLists({ Pending: [summary()] })
    const user = userEvent.setup()
    const { router } = renderRoute('/gia-su-cua-toi/lich-day')
    expect(await screen.findByText(/Toán · THPT với học viên Lê Minh Anh/)).toBeInTheDocument()
    expect(calls[0]!.get('as')).toBe('tutor')
    expect(calls[0]!.get('status')).toBe('Pending')

    await user.click(screen.getByRole('tab', { name: 'Đang dạy' }))
    await waitFor(() => expect(router.state.location.search).toBe('?tab=sap-toi'))
    expect(await screen.findByText('Chưa có lịch đang dạy')).toBeInTheDocument()
    expect(calls.at(-1)!.get('status')).toBe('Confirmed')
  })

  it('học viên mở lịch dạy ⇒ 403', async () => {
    authStore.setSession(authResponse({ ...tutorUser, roles: ['Student'] }))
    server.use(
      http.get(apiUrl('/api/users/me'), () =>
        HttpResponse.json(meResponse({ ...tutorUser, roles: ['Student'] })),
      ),
    )
    renderRoute('/gia-su-cua-toi/lich-day')
    expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
  })
})

describe('BookingDetailPage (gia sư)', () => {
  const detail = `/bookings/${BOOKING_ID}`

  it('lịch chờ ⇒ thanh Xác nhận/Từ chối dính', async () => {
    mockDetail(booking({ status: 'Pending', studentId: 'other-student' }))
    renderRoute(detail)
    const bar = await screen.findByRole('region', { name: /Học viên đã thanh toán/ })
    expect(within(bar).getByRole('button', { name: /Xác nhận lịch/ })).toBeInTheDocument()
    expect(within(bar).getByRole('button', { name: /Từ chối lịch/ })).toBeInTheDocument()
  })

  it('buổi đã qua giờ ⇒ chốt hoàn thành qua hộp xác nhận', async () => {
    mockDetail(
      booking({
        status: 'Confirmed',
        studentId: 'other-student',
        sessions: [
          session(),
          session({ id: 's2', startsAt: '2026-11-18T12:00:00Z', endsAt: '2026-11-18T13:30:00Z' }),
        ],
      }),
    )
    const calls: string[] = []
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/sessions/:sid/complete`), ({ params }) => {
        calls.push(String(params.sid))
        return HttpResponse.json(booking({ status: 'Confirmed' }))
      }),
    )
    const user = userEvent.setup()
    renderRoute(detail)
    const buttons = await screen.findAllByRole('button', { name: /Chốt buổi .* là hoàn thành/ })
    // Chỉ buổi đã kết thúc (s1) có nút; buổi 18/11 chưa tới.
    expect(buttons).toHaveLength(1)
    expect(screen.getAllByRole('button', { name: /học viên vắng mặt/ })).toHaveLength(1)
    await user.click(buttons[0]!)
    const dialog = await screen.findByRole('alertdialog')
    expect(within(dialog).getByText(/24 giờ để khiếu nại/)).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'Chốt buổi' }))
    await waitFor(() => expect(calls).toEqual(['s1']))
  })

  it('buổi đang diễn ra ⇒ chưa chốt được, hiện giờ kết thúc', async () => {
    vi.setSystemTime(new Date('2026-11-11T12:30:00Z'))
    mockDetail(booking({ status: 'Confirmed', studentId: 'other-student', sessions: [session()] }))
    renderRoute(detail)
    expect(await screen.findByText(/Chốt được sau khi buổi kết thúc \(20:30\)/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /là hoàn thành/ })).not.toBeInTheDocument()
  })

  it('lỗi chốt từ máy chủ hiện trong hộp thoại', async () => {
    mockDetail(booking({ status: 'Confirmed', studentId: 'other-student', sessions: [session()] }))
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/sessions/:sid/no-show`), () =>
        problem(409, 'booking.session_not_scheduled'),
      ),
    )
    const user = userEvent.setup()
    renderRoute(detail)
    await user.click(await screen.findByRole('button', { name: /học viên vắng mặt/ }))
    const dialog = await screen.findByRole('alertdialog')
    await user.click(within(dialog).getByRole('button', { name: 'Chốt buổi' }))
    expect(
      await within(dialog).findByText('Buổi học không còn ở trạng thái đã lên lịch.'),
    ).toBeInTheDocument()
  })
})
