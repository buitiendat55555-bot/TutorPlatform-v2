import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { authStore } from '@/features/auth'
import { authResponse, meResponse } from '@/test/fixtures/auth'
import { booking, BOOKING_ID, signInStudent } from '@/test/fixtures/booking'
import { TUTOR_ID, tutorProfile } from '@/test/fixtures/tutors'
import { setDesktop } from '@/test/fixtures/admin'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'
import { formatVnd } from '@/lib/format'

// Thứ Hai 09/11/2026 10:00 giờ VN. Gia sư rảnh thứ Tư 18:00–21:00; 250.000 đ/giờ × 1,5 giờ = 375.000 đ.
const NOW = new Date('2026-11-09T03:00:00Z')
const STEP3 = `/dat-lich/${TUTOR_ID}?buoc=3&mon=sub-toan:grade-thpt&hinh-thuc=Online&thoi-luong=90&bat-dau=2026-11-11T12:00:00.000Z`
const originalMatchMedia = window.matchMedia
/** Số tiền như trên màn hình; Testing Library chuẩn hoá khoảng trắng không ngắt trước ₫ thành dấu cách. */
const vnd = (n: number) => formatVnd(n).replace(/\s/g, ' ')

type Validate = (body: { code: string; amount: number }) => Response

const valid: Validate = (body) =>
  HttpResponse.json({
    valid: true,
    code: body.code,
    kind: 'Percent',
    value: 10,
    discountAmount: 37500,
    finalAmount: body.amount - 37500,
    reason: null,
    message: null,
  })

function mockWizard(
  validate: Validate = valid,
  create?: (body: Record<string, unknown>) => Response,
) {
  const state = { validations: [] as unknown[], bodies: [] as Record<string, unknown>[] }
  server.use(
    http.get(apiUrl(`/api/tutors/${TUTOR_ID}`), () =>
      HttpResponse.json(
        tutorProfile({
          availability: [{ dayOfWeek: 'Wednesday', startTime: '18:00:00', endTime: '21:00:00' }],
        }),
      ),
    ),
    http.get(apiUrl(`/api/tutors/${TUTOR_ID}/busy`), () => HttpResponse.json([])),
    http.post(apiUrl('/api/coupons/validate'), async ({ request }) => {
      const body = (await request.json()) as { code: string; amount: number }
      state.validations.push(body)
      return validate(body)
    }),
    http.post(apiUrl('/api/bookings'), async ({ request }) => {
      const body = (await request.json()) as Record<string, unknown>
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

const codeInput = () => screen.findByRole('textbox', { name: 'Mã giảm giá' })
const apply = () => userEvent.click(screen.getByRole('button', { name: 'Áp dụng' }))
const submit = () => userEvent.click(screen.getByRole('button', { name: 'Giữ chỗ & thanh toán' }))
const summary = () => screen.getAllByRole('region', { name: 'Tóm tắt' })[0]!

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(NOW)
  setDesktop(true)
  signInStudent()
})

afterEach(() => {
  vi.useRealTimers()
  window.matchMedia = originalMatchMedia
})

describe('Mã giảm giá khi đặt lịch', () => {
  it('áp mã hợp lệ: gửi tổng hiện tại, hiện giảm + phải trả, tạo lịch kèm couponCode', async () => {
    const api = mockWizard()
    const { router } = renderRoute(STEP3)
    await userEvent.type(await codeInput(), ' chaoban10 ')
    await apply()

    expect(await screen.findByText(`Đã áp mã CHAOBAN10: giảm ${vnd(37500)}.`)).toBeInTheDocument()
    expect(api.validations[0]).toEqual({ code: 'CHAOBAN10', amount: 375000 })
    const s = within(summary())
    expect(s.getByText('Tạm tính')).toBeInTheDocument()
    expect(s.getAllByText(vnd(375000)).length).toBeGreaterThanOrEqual(1)
    expect(s.getByText('Mã CHAOBAN10')).toBeInTheDocument()
    expect(s.getByText(`−${vnd(37500)}`)).toBeInTheDocument()
    expect(s.getByText('Phải trả')).toBeInTheDocument()
    expect(s.getByText(`${vnd(337500)}`)).toBeInTheDocument()

    await submit()
    await waitFor(() =>
      expect(router.state.location.pathname).toBe(`/bookings/${BOOKING_ID}/thanh-toan`),
    )
    expect(api.bodies[0]).toMatchObject({ couponCode: 'CHAOBAN10', durationMinutes: 90 })
  })

  it('mã không dùng được (200 valid=false) ⇒ lý do tiếng Việt, không gửi mã khi đặt', async () => {
    const api = mockWizard(() =>
      HttpResponse.json({
        valid: false,
        code: 'HETHAN',
        kind: null,
        value: null,
        discountAmount: null,
        finalAmount: null,
        reason: 'coupon.expired',
        message: 'Mã giảm giá đã hết hạn.',
      }),
    )
    renderRoute(STEP3)
    await userEvent.type(await codeInput(), 'HETHAN')
    await apply()
    expect(await screen.findByRole('alert')).toHaveTextContent('Mã giảm giá đã hết hạn.')
    expect(await codeInput()).toHaveAttribute('aria-invalid', 'true')
    expect(within(summary()).queryByText('Phải trả')).not.toBeInTheDocument()

    await submit()
    await waitFor(() => expect(api.bodies).toHaveLength(1))
    expect(api.bodies[0]).toMatchObject({ couponCode: null })
  })

  it('kiểm mã quá nhanh (429) ⇒ thông điệp chờ một phút', async () => {
    mockWizard(() => problem(429))
    renderRoute(STEP3)
    await userEvent.type(await codeInput(), 'GIAM50K')
    await apply()
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Bạn kiểm tra mã hơi nhanh. Chờ một phút rồi thử lại nhé.',
    )
  })

  it('mã sai định dạng ⇒ báo ngay, không gọi API', async () => {
    const api = mockWizard()
    renderRoute(STEP3)
    await userEvent.type(await codeInput(), 'mã!')
    await apply()
    expect(await screen.findByRole('alert')).toHaveTextContent('Mã chỉ gồm chữ, số')
    expect(api.validations).toHaveLength(0)
  })

  it('gỡ mã ⇒ tóm tắt về giá gốc, đặt lịch không kèm mã', async () => {
    const api = mockWizard()
    renderRoute(STEP3)
    await userEvent.type(await codeInput(), 'CHAOBAN10')
    await apply()
    await userEvent.click(await screen.findByRole('button', { name: 'Gỡ mã CHAOBAN10' }))
    expect(within(summary()).getByText('Tổng')).toBeInTheDocument()
    expect(within(summary()).queryByText('Phải trả')).not.toBeInTheDocument()
    // Ô nhập giữ mã đã gõ để áp lại nhanh.
    expect(await codeInput()).toHaveValue('CHAOBAN10')
    await submit()
    await waitFor(() => expect(api.bodies).toHaveLength(1))
    expect(api.bodies[0]).toMatchObject({ couponCode: null })
  })

  it('server từ chối mã lúc giữ chỗ (coupon.exhausted) ⇒ báo ở ô mã, ở lại bước 3', async () => {
    const api = mockWizard(valid, () => problem(400, 'coupon.exhausted'))
    const { router } = renderRoute(STEP3)
    await userEvent.type(await codeInput(), 'CHAOBAN10')
    await apply()
    await screen.findByText(`Đã áp mã CHAOBAN10: giảm ${vnd(37500)}.`)
    await submit()
    expect(await screen.findByRole('alert')).toHaveTextContent('Mã giảm giá đã hết lượt sử dụng.')
    expect(await codeInput()).toHaveAttribute('aria-invalid', 'true')
    expect(within(summary()).queryByText('Phải trả')).not.toBeInTheDocument()
    const search = new URLSearchParams(router.state.location.search)
    expect(search.get('buoc')).toBe('3')
    expect(search.get('bat-dau')).toBe('2026-11-11T12:00:00.000Z')
    expect(api.bodies[0]).toMatchObject({ couponCode: 'CHAOBAN10' })
  })

  it('đổi thời lượng sau khi áp mã ⇒ kết quả cũ bị xoá, nhắc áp lại', async () => {
    const api = mockWizard()
    renderRoute(STEP3)
    await userEvent.type(await codeInput(), 'CHAOBAN10')
    await apply()
    await screen.findByText(`Đã áp mã CHAOBAN10: giảm ${vnd(37500)}.`)

    await userEvent.click(screen.getAllByRole('button', { name: 'Sửa' })[1]!)
    await userEvent.click(await screen.findByText('1 giờ'))
    await userEvent.click(
      await screen.findByRole('gridcell', { name: 'Thứ Tư 11/11, 19:00, trống' }),
    )
    await userEvent.click(screen.getAllByRole('button', { name: 'Tiếp tục' })[0]!)

    expect(
      await screen.findByText(
        'Thời gian hoặc số buổi đã đổi. Bấm "Áp dụng" để tính lại mã CHAOBAN10.',
      ),
    ).toBeInTheDocument()
    expect(within(summary()).queryByText('Phải trả')).not.toBeInTheDocument()
    await submit()
    await waitFor(() => expect(api.bodies).toHaveLength(1))
    expect(api.bodies[0]).toMatchObject({ couponCode: null, durationMinutes: 60 })
  })
})

describe('Giá phải trả sau giảm giá', () => {
  const discounted = () =>
    booking({
      totalAmount: 375000,
      discountAmount: 37500,
      payableAmount: 337500,
      couponCode: 'CHAOBAN10',
      sessions: [
        {
          id: 's1',
          startsAt: '2026-11-11T12:00:00Z',
          endsAt: '2026-11-11T13:30:00Z',
          durationMinutes: 90,
          amount: 375000,
          discountAmount: 37500,
          status: 'Scheduled',
          payoutStatus: 'Unpaid',
          releaseAfter: null,
          completedAt: null,
          completedAutomatically: false,
        },
      ],
    })

  it('trang thanh toán: nút trả đúng số sau giảm, tóm tắt có mã', async () => {
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () => HttpResponse.json(discounted())),
      http.get(apiUrl('/api/wallet'), () =>
        HttpResponse.json({ available: 340000, escrow: 0, withdrawalHold: 0 }),
      ),
    )
    renderRoute(`/bookings/${BOOKING_ID}/thanh-toan`)
    expect(await screen.findByRole('button', { name: /Thanh toán 337\.500/ })).toBeInTheDocument()
    const s = within(summary())
    expect(s.getByText('Mã CHAOBAN10')).toBeInTheDocument()
    expect(s.getByText(`${vnd(337500)}`)).toBeInTheDocument()
    // Ví 340.000 đ đủ cho số phải trả (dù thiếu so với giá gốc).
    expect(screen.getByRole('radio', { name: /Số dư ví/ })).toBeEnabled()
  })

  it('chi tiết lịch (học viên): phải trả + giá gốc + dòng mã; buổi hiện số đã trả', async () => {
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () => HttpResponse.json(discounted())),
    )
    renderRoute(`/bookings/${BOOKING_ID}`)
    expect(await screen.findByText('Phải trả')).toBeInTheDocument()
    expect(screen.getByText('Giá gốc')).toBeInTheDocument()
    expect(screen.getByText('Mã CHAOBAN10')).toBeInTheDocument()
    expect(screen.getByText(`−${vnd(37500)}`)).toBeInTheDocument()
    expect(screen.getAllByText(`${vnd(337500)}`).length).toBeGreaterThanOrEqual(2)
  })

  it('chi tiết lịch (gia sư): giữ giá gốc gia sư nhận, không hiện giảm giá', async () => {
    const tutorUser = {
      id: '55555555-5555-4555-8555-555555555555',
      email: 'lan@demo.vn',
      fullName: 'Nguyễn Thị Lan',
      roles: ['Tutor'],
    }
    authStore.setSession(authResponse(tutorUser))
    server.use(
      http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
      http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
        HttpResponse.json({ ...discounted(), tutorId: TUTOR_ID }),
      ),
    )
    renderRoute(`/bookings/${BOOKING_ID}`)
    expect(await screen.findByText('Tổng')).toBeInTheDocument()
    expect(screen.queryByText('Giá gốc')).not.toBeInTheDocument()
    expect(screen.queryByText('Mã CHAOBAN10')).not.toBeInTheDocument()
    expect(screen.getAllByText(`${vnd(375000)}`).length).toBeGreaterThanOrEqual(1)
    expect(screen.queryByText(`${vnd(337500)}`)).not.toBeInTheDocument()
  })
})
