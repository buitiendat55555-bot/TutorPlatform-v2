import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { API_BASE_URL } from '@/api/client'
import type { components } from '@/api/generated/schema'
import { booking, BOOKING_ID, signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, publicConfig, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { cancelQuote, canDispute, canJoin, canReview } from './rules'

type Session = components['schemas']['BookingSessionDto']
type Summary = components['schemas']['BookingSummaryDto']

/** 18:50 thứ Tư 11/11/2026 giờ VN. Buổi mẫu 19:00–20:30 VN (12:00–13:30Z). */
const NOW = new Date('2026-11-11T11:50:00Z')
const DETAIL = `/bookings/${BOOKING_ID}`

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
    status: 'Confirmed',
    counterpartName: 'Nguyễn Thị Lan',
    subjectName: 'Toán',
    gradeLevelName: 'THPT',
    nextSessionStartsAt: '2026-11-13T12:00:00Z',
    sessionCount: 1,
    totalAmount: 375000,
    discountAmount: 0,
    couponCode: null,
    payableAmount: 375000,
    createdAt: '2026-11-01T00:00:00Z',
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

function mockDetail(overrides: Parameters<typeof booking>[0] = {}) {
  server.use(
    http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
      HttpResponse.json(booking({ status: 'Confirmed', sessions: [session()], ...overrides })),
    ),
  )
}

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(NOW)
  signInStudent()
})

afterEach(() => {
  vi.useRealTimers()
})

describe('rules', () => {
  const now = NOW.getTime()

  it('cửa sổ vào lớp theo config (−15/+30 phút), chỉ lịch đã xác nhận', () => {
    const s = session()
    const policy = { joinBeforeMs: 15 * 60_000, joinAfterMs: 30 * 60_000 }
    const confirmed = { status: 'Confirmed' as const, mode: 'Online' as const }
    const at = (iso: string) => new Date(iso).getTime()
    expect(canJoin(confirmed, s, at('2026-11-11T11:44:59Z'), policy)).toBe(false)
    expect(canJoin(confirmed, s, at('2026-11-11T11:45:00Z'), policy)).toBe(true)
    expect(canJoin(confirmed, s, at('2026-11-11T14:00:00Z'), policy)).toBe(true)
    expect(canJoin(confirmed, s, at('2026-11-11T14:00:01Z'), policy)).toBe(false)
    expect(canJoin({ status: 'Pending', mode: 'Online' }, s, now, policy)).toBe(false)
    expect(
      canJoin({ status: 'Confirmed', mode: 'Offline' }, s, at('2026-11-11T11:50:00Z'), policy),
    ).toBe(false)
  })

  it('cửa sổ vào lớp đổi theo config, chưa có config ⇒ ẩn nút', () => {
    const s = session()
    const confirmed = { status: 'Confirmed' as const, mode: 'Online' as const }
    const wide = { joinBeforeMs: 60 * 60_000, joinAfterMs: 0 }
    expect(canJoin(confirmed, s, new Date('2026-11-11T11:00:00Z').getTime(), wide)).toBe(true)
    expect(canJoin(confirmed, s, new Date('2026-11-11T13:30:01Z').getTime(), wide)).toBe(false)
    expect(canJoin(confirmed, s, new Date('2026-11-11T11:50:00Z').getTime(), undefined)).toBe(false)
  })

  it('huỷ: lịch chờ hoàn hết; lịch đã xác nhận theo mốc cancellableUntil của API', () => {
    const pending = booking({ status: 'Pending', sessions: [session()] })
    expect(cancelQuote(pending, now)).toMatchObject({ allowed: true, refund: 375000 })
    const soon = booking({
      status: 'Confirmed',
      sessions: [session()],
      cancellableUntil: '2026-11-10T12:00:00Z',
    })
    expect(cancelQuote(soon, now)).toMatchObject({ allowed: false, windowPassed: true })
    // Đúng mốc vẫn huỷ được (backend: next − now ≥ cửa sổ); qua 1 ms thì không.
    const edge = booking({
      status: 'Confirmed',
      sessions: [session()],
      cancellableUntil: NOW.toISOString(),
    })
    expect(cancelQuote(edge, now)).toMatchObject({ allowed: true })
    expect(cancelQuote(edge, now + 1)).toMatchObject({ allowed: false, windowPassed: true })
    const later = booking({
      status: 'Confirmed',
      cancellableUntil: '2026-11-17T12:00:00Z',
      sessions: [
        session({
          id: 'past',
          startsAt: '2026-11-04T12:00:00Z',
          endsAt: '2026-11-04T13:30:00Z',
          status: 'Completed',
          payoutStatus: 'Released',
        }),
        session({ id: 'next', startsAt: '2026-11-18T12:00:00Z', endsAt: '2026-11-18T13:30:00Z' }),
      ],
    })
    expect(cancelQuote(later, now)).toMatchObject({ allowed: true, refund: 375000, sessions: 1 })
  })

  it('đánh giá khi có buổi hoàn thành và chưa đánh giá; khiếu nại trước releaseAfter', () => {
    const done = session({
      status: 'Completed',
      payoutStatus: 'ReleasePending',
      releaseAfter: '2026-11-12T00:00:00Z',
    })
    expect(canReview({ hasReview: false, sessions: [done] })).toBe(true)
    expect(canReview({ hasReview: true, sessions: [done] })).toBe(false)
    expect(canReview({ hasReview: false, sessions: [session()] })).toBe(false)
    expect(canDispute(done, NOW.getTime())).toBe(true)
    expect(canDispute(done, new Date('2026-11-12T00:00:01Z').getTime())).toBe(false)
    expect(canDispute({ ...done, payoutStatus: 'Disputed' }, NOW.getTime())).toBe(false)
  })
})

describe('MyBookingsPage', () => {
  it('tab ⇒ query `status` + ghi vào URL', async () => {
    const statuses: string[] = []
    server.use(
      http.get(apiUrl('/api/bookings'), ({ request }) => {
        const url = new URL(request.url)
        statuses.push(url.searchParams.get('status') ?? '')
        expect(url.searchParams.get('as')).toBe('student')
        const status = url.searchParams.get('status')
        return HttpResponse.json(
          paged(
            status === 'Confirmed'
              ? [summary()]
              : status === 'Pending'
                ? [
                    summary({
                      status: 'Pending',
                      counterpartName: 'Trần Quân',
                      subjectName: 'IELTS',
                    }),
                  ]
                : [],
          ),
        )
      }),
    )
    const { router } = renderRoute('/hoc-vien/lich-hoc')
    expect(
      await screen.findByRole('link', { name: 'Toán · THPT với Nguyễn Thị Lan' }),
    ).toHaveAttribute('href', DETAIL)
    expect(statuses).toEqual(['Confirmed'])

    await userEvent.click(screen.getByRole('tab', { name: 'Chờ xác nhận' }))
    expect(
      await screen.findByRole('link', { name: /IELTS · THPT với Trần Quân/ }),
    ).toBeInTheDocument()
    expect(statuses).toContain('Pending')
    expect(statuses).toContain('AwaitingPayment')
    expect(router.state.location.search).toBe('?tab=cho-xac-nhan')

    await userEvent.click(screen.getByRole('tab', { name: 'Đã huỷ' }))
    expect(await screen.findByText('Không có lịch nào ở mục này')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('radio', { name: 'Bị từ chối' }))
    await waitFor(() => expect(statuses.at(-1)).toBe('Rejected'))
    expect(router.state.location.search).toBe('?tab=da-huy&loai=Rejected')
  })

  it('dòng lịch trong cửa sổ vào lớp ⇒ link thẳng tới phòng của nextSessionId', async () => {
    server.use(
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json(
          paged([
            summary({
              nextSessionId: 's9',
              nextSessionStartsAt: '2026-11-11T12:00:00Z',
              nextSessionEndsAt: '2026-11-11T13:30:00Z',
            }),
          ]),
        ),
      ),
    )
    renderRoute('/hoc-vien/lich-hoc')
    expect(await screen.findByRole('link', { name: 'Vào lớp' })).toHaveAttribute(
      'href',
      '/phong-hoc/s9',
    )
  })

  it('cửa sổ vào lớp theo /api/config: mở trước 5 phút ⇒ 18:50 chưa vào, hiện giờ mở', async () => {
    server.use(
      http.get(apiUrl('/api/config'), () =>
        HttpResponse.json(publicConfig({ classroomJoinBeforeMinutes: 5 })),
      ),
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json(
          paged([
            summary({
              nextSessionId: 's9',
              nextSessionStartsAt: '2026-11-11T12:00:00Z',
              nextSessionEndsAt: '2026-11-11T13:30:00Z',
            }),
          ]),
        ),
      ),
    )
    renderRoute('/hoc-vien/lich-hoc')
    expect(await screen.findByText('Mở lúc 18:55')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Vào lớp' })).not.toBeInTheDocument()
  })

  it('dòng lịch dùng counterpartAvatarUrl; null ⇒ chân dung vẽ tay', async () => {
    server.use(
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json(
          paged([
            summary({ counterpartAvatarUrl: '/api/tutors/t-lan/avatar?v=1' }),
            summary({ id: 'b2', counterpartName: 'Trần Văn Minh', counterpartAvatarUrl: null }),
          ]),
        ),
      ),
    )
    renderRoute('/hoc-vien/lich-hoc')
    const withPhoto = (await screen.findByRole('link', { name: /Nguyễn Thị Lan/ })).closest('li')!
    expect(withPhoto.querySelector('img')).toHaveAttribute(
      'src',
      `${API_BASE_URL}/api/tutors/t-lan/avatar?v=1`,
    )
    const drawn = screen.getByRole('link', { name: /Trần Văn Minh/ }).closest('li')!
    expect(drawn.querySelector('img')).toBeNull()
    expect(drawn.querySelector('svg')).not.toBeNull()
  })

  it('rỗng ⇒ minh hoạ + nút tìm gia sư; lỗi ⇒ thử lại', async () => {
    let fail = true
    server.use(
      http.get(apiUrl('/api/bookings'), () => (fail ? problem(500) : HttpResponse.json(paged([])))),
    )
    renderRoute('/hoc-vien/lich-hoc')
    const alert = await screen.findByRole('alert', {}, { timeout: 4000 })
    expect(alert).toHaveTextContent('Chưa tải được lịch học')
    fail = false
    await userEvent.click(within(alert).getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByText('Chưa có buổi học sắp tới')).toBeInTheDocument()
  })

  it('buổi đã xong chưa đánh giá ⇒ nút "Viết đánh giá" mở hộp thoại', async () => {
    server.use(
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json(
          paged([
            summary({ status: 'Completed', nextSessionStartsAt: null }),
            summary({ id: 'b2', status: 'Completed', nextSessionStartsAt: null, hasReview: true }),
          ]),
        ),
      ),
    )
    renderRoute('/hoc-vien/lich-hoc?tab=da-xong')
    expect(await screen.findAllByRole('button', { name: 'Viết đánh giá' })).toHaveLength(1)
    expect(screen.getByText('Đã đánh giá')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Viết đánh giá' }))
    expect(await screen.findByRole('dialog', { name: 'Đánh giá gia sư' })).toBeInTheDocument()
  })
})

describe('BookingDetailPage', () => {
  it('trong cửa sổ vào lớp ⇒ "Vào lớp" trỏ phòng học', async () => {
    mockDetail()
    renderRoute(DETAIL)
    expect(await screen.findByRole('link', { name: 'Vào lớp' })).toHaveAttribute(
      'href',
      '/phong-hoc/s1',
    )
  })

  it('ngoài cửa sổ ⇒ không có nút, hiện "Mở lúc 18:45"', async () => {
    vi.setSystemTime(new Date('2026-11-11T11:00:00Z'))
    mockDetail()
    renderRoute(DETAIL)
    expect(await screen.findByText('Mở lúc 18:45')).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Vào lớp' })).not.toBeInTheDocument()
  })

  it('đầu trang chi tiết: học viên thấy ảnh gia sư (tutorAvatarUrl), không thấy ảnh mình', async () => {
    mockDetail({
      tutorAvatarUrl: '/api/tutors/t-lan/avatar?v=2',
      studentAvatarUrl: `/api/users/${BOOKING_ID}/avatar?v=1`,
    })
    renderRoute(DETAIL)
    const line = (await screen.findByText('với Nguyễn Thị Lan')).closest('span')!
    expect(line.querySelector('img')).toHaveAttribute(
      'src',
      `${API_BASE_URL}/api/tutors/t-lan/avatar?v=2`,
    )
  })

  it('đầu trang chi tiết: ảnh tải lỗi ⇒ rơi về chân dung vẽ tay', async () => {
    mockDetail({ tutorAvatarUrl: '/api/tutors/t-lan/avatar?v=gone' })
    renderRoute(DETAIL)
    const line = (await screen.findByText('với Nguyễn Thị Lan')).closest('span')!
    fireEvent.error(line.querySelector('img')!)
    expect(line.querySelector('img')).toBeNull()
    expect(line.querySelector('svg')).not.toBeNull()
  })

  it('lịch không thuộc mình (404) ⇒ NotFound', async () => {
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () => problem(404, 'booking.not_found')),
    )
    renderRoute(DETAIL)
    expect(await screen.findByRole('heading', { name: 'Không tìm thấy trang' })).toBeInTheDocument()
  })

  it('huỷ lịch chờ ⇒ hiện tiền hoàn, gửi lý do, làm mới lịch + ví', async () => {
    let cancelled = false
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
        HttpResponse.json(
          booking({
            status: cancelled ? 'Cancelled' : 'Pending',
            cancelledBy: cancelled ? 'Student' : null,
            sessions: [
              session({
                startsAt: '2026-11-20T12:00:00Z',
                endsAt: '2026-11-20T13:30:00Z',
                status: cancelled ? 'Cancelled' : 'Scheduled',
                payoutStatus: cancelled ? 'Refunded' : 'Held',
              }),
            ],
          }),
        ),
      ),
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/cancel`), async ({ request }) => {
        expect(await request.json()).toEqual({ reason: 'Trùng lịch thi' })
        cancelled = true
        return HttpResponse.json(booking({ status: 'Cancelled', cancelledBy: 'Student' }))
      }),
    )
    const { queryClient } = renderRoute(DETAIL)
    await userEvent.click(await screen.findByRole('button', { name: 'Huỷ lịch' }))
    const dialog = await screen.findByRole('dialog', { name: 'Huỷ lịch học này?' })
    expect(within(dialog).getByText(/Lịch chưa xác nhận: huỷ lúc nào/)).toBeInTheDocument()
    expect(within(dialog).getByText('375.000 ₫')).toBeInTheDocument()
    await userEvent.type(within(dialog).getByLabelText('Lý do (không bắt buộc)'), 'Trùng lịch thi')
    const invalidate = vi.spyOn(queryClient, 'invalidateQueries')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Huỷ lịch' }))
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
    expect(cancelled).toBe(true)
    const keys = invalidate.mock.calls.map((c) => c[0]?.queryKey)
    expect(keys).toContainEqual(['bookings'])
    expect(keys).toContainEqual(['wallet'])
    expect(await screen.findByText('Bạn đã huỷ lịch này.')).toBeInTheDocument()
  })

  it('lịch đã xác nhận quá cancellableUntil ⇒ nút huỷ bị khoá, hiện đúng mốc từ API', async () => {
    mockDetail({ cancellableUntil: '2026-11-10T12:00:00Z' })
    renderRoute(DETAIL)
    await userEvent.click(await screen.findByRole('button', { name: 'Huỷ lịch' }))
    const dialog = await screen.findByRole('dialog')
    expect(
      within(dialog).getByText(
        'Đã quá hạn huỷ miễn phí (10/11/2026 19:00) nên không còn huỷ được.',
      ),
    ).toBeInTheDocument()
    expect(within(dialog).getByText(/huỷ trước 10\/11\/2026 19:00/)).toBeInTheDocument()
    expect(within(dialog).getByRole('button', { name: 'Huỷ lịch' })).toBeDisabled()
  })

  it('đánh giá chỉ khi đã hoàn thành và chưa đánh giá', async () => {
    const completed = session({
      status: 'Completed',
      payoutStatus: 'Released',
      startsAt: '2026-11-04T12:00:00Z',
      endsAt: '2026-11-04T13:30:00Z',
    })
    let body: unknown
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/review`), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(
          {
            id: 'r1',
            bookingId: BOOKING_ID,
            tutorId: 't1',
            rating: 4,
            comment: 'Dễ hiểu',
            createdAt: NOW.toISOString(),
          },
          { status: 201 },
        )
      }),
    )
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
        HttpResponse.json(
          booking({ status: 'Completed', sessions: [completed], hasReview: body !== undefined }),
        ),
      ),
    )
    renderRoute(DETAIL)
    await userEvent.click(await screen.findByRole('button', { name: 'Viết đánh giá' }))
    const dialog = await screen.findByRole('dialog', { name: 'Đánh giá gia sư' })
    await userEvent.click(within(dialog).getByRole('button', { name: 'Gửi đánh giá' }))
    expect(await within(dialog).findByText('Chọn số sao từ 1 đến 5.')).toBeInTheDocument()
    await userEvent.click(within(dialog).getByRole('radio', { name: '4 sao' }))
    await userEvent.type(within(dialog).getByLabelText('Nhận xét (không bắt buộc)'), 'Dễ hiểu')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Gửi đánh giá' }))
    await waitFor(() => expect(body).toEqual({ rating: 4, comment: 'Dễ hiểu' }))
    expect(await screen.findByText(/Bạn đã đánh giá lịch học này/)).toBeInTheDocument()
  })

  it('chưa có buổi hoàn thành ⇒ không có nút đánh giá', async () => {
    mockDetail()
    renderRoute(DETAIL)
    expect(
      await screen.findByText(/đánh giá được sau khi có ít nhất một buổi hoàn thành/),
    ).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Viết đánh giá' })).not.toBeInTheDocument()
  })

  it('khiếu nại trong 24 giờ sau buổi: lý do bắt buộc rồi gửi', async () => {
    const done = session({
      status: 'Completed',
      payoutStatus: 'ReleasePending',
      startsAt: '2026-11-10T12:00:00Z',
      endsAt: '2026-11-10T13:30:00Z',
      releaseAfter: '2026-11-11T14:00:00Z',
    })
    const old = session({
      id: 's0',
      status: 'Completed',
      payoutStatus: 'ReleasePending',
      startsAt: '2026-11-03T12:00:00Z',
      endsAt: '2026-11-03T13:30:00Z',
      releaseAfter: '2026-11-11T11:00:00Z',
    })
    let body: unknown
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/sessions/s1/dispute`), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json({}, { status: 201 })
      }),
    )
    mockDetail({ status: 'Completed', hasReview: true, sessions: [old, done] })
    renderRoute(DETAIL)
    const links = await screen.findAllByRole('button', { name: 'Báo vấn đề' })
    expect(links).toHaveLength(1)
    await userEvent.click(links[0]!)
    const dialog = await screen.findByRole('dialog', { name: 'Báo vấn đề về buổi học' })
    await userEvent.click(within(dialog).getByRole('button', { name: 'Gửi khiếu nại' }))
    expect(await within(dialog).findByText('Vui lòng mô tả vấn đề.')).toBeInTheDocument()
    await userEvent.type(
      within(dialog).getByLabelText('Chuyện gì đã xảy ra?'),
      'Gia sư không vào lớp',
    )
    await userEvent.click(within(dialog).getByRole('button', { name: 'Gửi khiếu nại' }))
    await waitFor(() => expect(body).toEqual({ reason: 'Gia sư không vào lớp' }))
  })

  it('khiếu nại quá hạn ⇒ thông điệp lỗi từ API trong hộp thoại', async () => {
    const done = session({
      status: 'NoShow',
      payoutStatus: 'ReleasePending',
      startsAt: '2026-11-10T12:00:00Z',
      endsAt: '2026-11-10T13:30:00Z',
      releaseAfter: '2026-11-11T14:00:00Z',
    })
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/sessions/s1/dispute`), () =>
        problem(409, 'dispute.window_closed'),
      ),
    )
    mockDetail({ status: 'Completed', sessions: [done] })
    renderRoute(DETAIL)
    await userEvent.click(await screen.findByRole('button', { name: 'Báo vấn đề' }))
    const dialog = await screen.findByRole('dialog')
    await userEvent.type(within(dialog).getByLabelText('Chuyện gì đã xảy ra?'), 'Sai giờ')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Gửi khiếu nại' }))
    expect(await within(dialog).findByRole('alert')).toHaveTextContent('Đã quá 24 giờ sau buổi học')
  })
})
