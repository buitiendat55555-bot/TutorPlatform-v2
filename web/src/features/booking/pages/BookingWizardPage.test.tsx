import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { booking, BOOKING_ID, signInStudent } from '@/test/fixtures/booking'
import { TUTOR_ID, tutorProfile } from '@/test/fixtures/tutors'
import { API_BASE_URL } from '@/api/client'
import { apiUrl, problem, publicConfig, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

// Thứ Hai 09/11/2026 10:00 giờ VN. Gia sư rảnh thứ Tư 18:00–21:00 (giờ VN).
const NOW = new Date('2026-11-09T03:00:00Z')
const STEP2 = `/dat-lich/${TUTOR_ID}?buoc=2&mon=sub-toan:grade-thpt&hinh-thuc=Online&thoi-luong=90`

function setDesktop(desktop: boolean) {
  window.matchMedia = (query: string) =>
    ({
      matches: desktop && query.includes('min-width: 768px'),
      media: query,
      onchange: null,
      addEventListener: () => {},
      removeEventListener: () => {},
      addListener: () => {},
      removeListener: () => {},
      dispatchEvent: () => false,
    }) as MediaQueryList
}

const originalMatchMedia = window.matchMedia

function mockApi(
  busy: { startsAt: string; endsAt: string }[] = [],
  create?: (body: unknown) => Response | ReturnType<typeof HttpResponse.json>,
) {
  const state = { busyCalls: [] as URLSearchParams[], bodies: [] as unknown[] }
  server.use(
    http.get(apiUrl(`/api/tutors/${TUTOR_ID}`), () =>
      HttpResponse.json(
        tutorProfile({
          availability: [{ dayOfWeek: 'Wednesday', startTime: '18:00:00', endTime: '21:00:00' }],
        }),
      ),
    ),
    http.get(apiUrl(`/api/tutors/${TUTOR_ID}/busy`), ({ request }) => {
      state.busyCalls.push(new URL(request.url).searchParams)
      return HttpResponse.json(busy)
    }),
    http.post(apiUrl('/api/bookings'), async ({ request }) => {
      const body = await request.json()
      state.bodies.push(body)
      return create ? create(body) : HttpResponse.json(booking(), { status: 201 })
    }),
    http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () => HttpResponse.json(booking())),
    http.get(apiUrl('/api/wallet'), () =>
      HttpResponse.json({ available: 0, escrow: 0, withdrawalHold: 0 }),
    ),
  )
  return state
}

const cell = (name: string) => screen.findByRole('gridcell', { name })
const next = () => userEvent.click(screen.getAllByRole('button', { name: 'Tiếp tục' })[0]!)

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(NOW)
  signInStudent()
})

afterEach(() => {
  vi.useRealTimers()
  window.matchMedia = originalMatchMedia
})

describe('BookingWizardPage', () => {
  it('đi đủ 3 bước, gửi startsAt UTC: 19:00 thứ Tư giờ VN ⇒ 12:00Z', async () => {
    setDesktop(true)
    const api = mockApi()
    const { router } = renderRoute(`/dat-lich/${TUTOR_ID}`)

    await userEvent.click(await screen.findByRole('radio', { name: /THPT/ }))
    await userEvent.click(screen.getByRole('radio', { name: /Online/ }))
    await next()

    await userEvent.click(await cell('Thứ Tư 11/11, 19:00, trống'))
    expect(await cell('19:00–20:30, Thứ Tư 11/11, đã chọn')).toHaveAttribute(
      'aria-selected',
      'true',
    )
    expect(
      screen.getByRole('gridcell', { name: 'Thứ Tư 11/11, 20:00, đã chọn' }),
    ).toBeInTheDocument()
    await next()

    expect(await screen.findByText('Kiểm tra lại trước khi giữ chỗ')).toBeInTheDocument()
    expect(screen.getByText('Thứ Tư, 11 tháng 11, 2026')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Giữ chỗ & thanh toán' }))

    await waitFor(() =>
      expect(router.state.location.pathname).toBe(`/bookings/${BOOKING_ID}/thanh-toan`),
    )
    expect(api.bodies[0]).toEqual({
      tutorId: TUTOR_ID,
      subjectId: 'sub-toan',
      gradeLevelId: 'grade-thpt',
      mode: 'Online',
      startsAt: '2026-11-11T12:00:00.000Z',
      durationMinutes: 90,
      weeks: null,
      couponCode: null,
    })
    // Lưới tuần hỏi khung bận đúng tuần 09/11 (00:00 thứ Hai giờ VN = 17:00Z Chủ Nhật).
    expect(api.busyCalls[0]?.get('from')).toBe('2026-11-08T17:00:00.000Z')
    expect(api.busyCalls[0]?.get('to')).toBe('2026-11-15T17:00:00.000Z')
  })

  it('bước 1 bắt buộc chọn môn và hình thức', async () => {
    setDesktop(true)
    mockApi()
    renderRoute(`/dat-lich/${TUTOR_ID}`)
    await screen.findByRole('radio', { name: /THPT/ })
    await next()
    expect(await screen.findByText('Chọn môn và cấp học.')).toBeInTheDocument()
  })

  it('chỉ chọn được ô rảnh: ô bận bị khoá, chưa chọn giờ thì báo lỗi', async () => {
    setDesktop(true)
    // 19:00–20:00 thứ Tư giờ VN đã có lịch
    mockApi([{ startsAt: '2026-11-11T12:00:00Z', endsAt: '2026-11-11T13:00:00Z' }])
    const { router } = renderRoute(STEP2.replace('thoi-luong=90', 'thoi-luong=60'))
    const busy = await cell('Thứ Tư 11/11, 19:00, đã có lịch')
    expect(busy).toHaveAttribute('aria-disabled', 'true')
    await userEvent.click(busy)
    // 18:30 + 60 phút chồng lên khung bận ⇒ không chọn được
    const locked = screen.getByRole('gridcell', { name: 'Thứ Tư 11/11, 18:30, không chọn được' })
    await userEvent.click(locked)
    expect(screen.queryByRole('gridcell', { selected: true })).not.toBeInTheDocument()
    await next()
    expect(await screen.findByText('Chọn giờ bắt đầu trên lịch.')).toBeInTheDocument()
    expect(new URLSearchParams(router.state.location.search).get('buoc')).toBe('2')
  })

  it('mốc đặt trước lấy từ /api/config (57 giờ, 3 ngày), không theo hằng 2 giờ/60 ngày', async () => {
    setDesktop(true)
    mockApi()
    server.use(
      http.get(apiUrl('/api/config'), () =>
        HttpResponse.json(publicConfig({ minLeadTimeHours: 57, maxAdvanceDays: 3 })),
      ),
    )
    renderRoute(STEP2.replace('thoi-luong=90', 'thoi-luong=60'))
    // 10:00 thứ Hai + 57 giờ = 19:00 thứ Tư ⇒ 18:30 khoá, 19:00 chọn được.
    expect(await cell('Thứ Tư 11/11, 18:30, không chọn được')).toHaveAttribute(
      'aria-disabled',
      'true',
    )
    expect(screen.getByRole('gridcell', { name: 'Thứ Tư 11/11, 19:00, trống' })).toBeInTheDocument()
    // Tối đa 3 ngày (tới 10:00 thứ Năm) ⇒ tuần này là tuần cuối.
    expect(screen.getByRole('button', { name: 'Tuần sau' })).toBeDisabled()
    expect(screen.getByText('Đặt trước ít nhất 57 giờ, tối đa 3 ngày.')).toBeInTheDocument()
  })

  it('tải /api/config lỗi ⇒ không dựng lưới, báo lỗi + thử lại', async () => {
    setDesktop(true)
    const api = mockApi()
    let fail = true
    server.use(
      http.get(apiUrl('/api/config'), () =>
        fail ? problem(500) : HttpResponse.json(publicConfig()),
      ),
    )
    renderRoute(STEP2)
    expect(await screen.findByText('Chưa tải được quy định đặt lịch')).toBeInTheDocument()
    expect(screen.queryByRole('grid')).not.toBeInTheDocument()
    expect(api.busyCalls).toHaveLength(0)
    fail = false
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await cell('Thứ Tư 11/11, 19:00, trống')).toBeInTheDocument()
    expect(screen.getByText('Đặt trước ít nhất 2 giờ, tối đa 60 ngày.')).toBeInTheDocument()
  })

  it('tóm tắt dùng ảnh thật của gia sư (avatarUrl hồ sơ)', async () => {
    setDesktop(true)
    mockApi()
    server.use(
      http.get(apiUrl(`/api/tutors/${TUTOR_ID}`), () =>
        HttpResponse.json(
          tutorProfile({
            avatarUrl: `/api/tutors/${TUTOR_ID}/avatar?v=3`,
            availability: [{ dayOfWeek: 'Wednesday', startTime: '18:00:00', endTime: '21:00:00' }],
          }),
        ),
      ),
    )
    renderRoute(STEP2)
    const summary = (await screen.findAllByRole('region', { name: 'Tóm tắt' }))[0]!
    expect(summary.querySelector('img')).toHaveAttribute(
      'src',
      `${API_BASE_URL}/api/tutors/${TUTOR_ID}/avatar?v=3`,
    )
  })

  it('điều hướng bàn phím: mũi tên di chuyển, Enter chọn', async () => {
    setDesktop(true)
    mockApi()
    renderRoute(STEP2)
    const first = await cell('Thứ Tư 11/11, 18:00, trống')
    expect(first).toHaveAttribute('tabindex', '0')
    first.focus()
    await userEvent.keyboard('{ArrowDown}{ArrowDown}')
    expect(screen.getByRole('gridcell', { name: 'Thứ Tư 11/11, 19:00, trống' })).toHaveFocus()
    await userEvent.keyboard('{Enter}')
    expect(await cell('19:00–20:30, Thứ Tư 11/11, đã chọn')).toBeInTheDocument()
  })

  it('lặp hằng tuần ⇒ gửi weeks và tóm tắt nhân số buổi', async () => {
    setDesktop(true)
    const api = mockApi()
    renderRoute(STEP2)
    await userEvent.click(await cell('Thứ Tư 11/11, 19:00, trống'))
    await userEvent.click(screen.getByRole('checkbox', { name: 'Lặp lại hằng tuần' }))
    await userEvent.selectOptions(screen.getByLabelText('Số tuần'), '4')
    await next()
    expect(await screen.findByText('Thứ Tư, 2 tháng 12, 2026')).toBeInTheDocument()
    expect(screen.getAllByText(/1\.500\.000/).length).toBeGreaterThan(0)
    await userEvent.click(screen.getByRole('button', { name: 'Giữ chỗ & thanh toán' }))
    await waitFor(() => expect(api.bodies).toHaveLength(1))
    expect(api.bodies[0]).toMatchObject({ weeks: 4, startsAt: '2026-11-11T12:00:00.000Z' })
  })

  it('409 trùng lịch ⇒ thông điệp, quay lại bước 2 và làm mới lưới', async () => {
    setDesktop(true)
    const api = mockApi([], () => problem(409, 'booking.slot_taken'))
    const { router } = renderRoute(
      `${STEP2.replace('buoc=2', 'buoc=3')}&bat-dau=2026-11-11T12:00:00.000Z`,
    )
    await userEvent.click(await screen.findByRole('button', { name: 'Giữ chỗ & thanh toán' }))
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Khung giờ này vừa có người đặt. Bạn chọn khung khác nhé.',
    )
    await waitFor(() =>
      expect(new URLSearchParams(router.state.location.search).get('buoc')).toBe('2'),
    )
    expect(new URLSearchParams(router.state.location.search).get('bat-dau')).toBeNull()
    await waitFor(() => expect(api.busyCalls.length).toBeGreaterThanOrEqual(1))
    expect(await cell('Thứ Tư 11/11, 19:00, trống')).toBeInTheDocument()
  })

  it('quá nhiều lịch chờ ⇒ thông điệp too_many_pending, ở lại bước 3', async () => {
    setDesktop(true)
    mockApi([], () => problem(409, 'booking.too_many_pending'))
    const { router } = renderRoute(
      `${STEP2.replace('buoc=2', 'buoc=3')}&bat-dau=2026-11-11T12:00:00.000Z`,
    )
    await userEvent.click(await screen.findByRole('button', { name: 'Giữ chỗ & thanh toán' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Bạn đang có quá nhiều lịch chờ')
    expect(new URLSearchParams(router.state.location.search).get('buoc')).toBe('3')
  })

  it('mobile: dải ngày + chip giờ', async () => {
    setDesktop(false)
    mockApi()
    renderRoute(STEP2)
    const days = await screen.findByRole('group', { name: 'Chọn ngày' })
    expect(within(days).getByRole('button', { name: 'Thứ Tư 11/11' })).toHaveAttribute(
      'aria-pressed',
      'true',
    )
    await userEvent.click(screen.getByRole('button', { name: 'Thứ Tư 11/11, 19:00, trống' }))
    expect(screen.getByRole('button', { name: 'Thứ Tư 11/11, 19:00, đã chọn' })).toHaveAttribute(
      'aria-pressed',
      'true',
    )
    // 20:00 + 90 phút vượt 21:00 ⇒ không có chip
    expect(screen.queryByRole('button', { name: /20:00/ })).not.toBeInTheDocument()
  })

  it('chưa đăng nhập ⇒ về trang đăng nhập kèm next', async () => {
    const { authStore } = await import('@/features/auth')
    authStore.clearSession()
    mockApi()
    const { router } = renderRoute(`/dat-lich/${TUTOR_ID}`)
    await waitFor(() => expect(router.state.location.pathname).toBe('/dang-nhap'))
  })
})
