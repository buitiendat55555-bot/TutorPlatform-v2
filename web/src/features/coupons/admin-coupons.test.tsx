import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import type { components } from '@/api/generated/schema'
import { paged, setDesktop, signInAdmin } from '@/test/fixtures/admin'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

type Coupon = components['schemas']['CouponDto']
type Redemption = components['schemas']['CouponRedemptionDto']

const originalMatchMedia = window.matchMedia
/** 10:00 Chủ Nhật 22/11/2026 giờ VN. */
const NOW = new Date('2026-11-22T03:00:00Z')
const PAGE = '/quan-tri/ma-giam-gia'

function coupon(overrides: Partial<Coupon> = {}): Coupon {
  return {
    id: 'c-1',
    code: 'CHAOBAN10',
    kind: 'Percent',
    value: 10,
    maxDiscount: 50000,
    minOrderAmount: null,
    // 00:00 01/11 đến 00:00 01/01 giờ VN ⇒ hiển thị 01/11/2026 – 31/12/2026.
    validFrom: '2026-10-31T17:00:00Z',
    validUntil: '2026-12-31T17:00:00Z',
    maxRedemptions: 100,
    perUserLimit: 1,
    isActive: true,
    redeemedCount: 0,
    createdAt: '2026-10-30T02:00:00Z',
    ...overrides,
  }
}

function mockApi(items: Coupon[] = [coupon()]) {
  const state = {
    lists: [] as URLSearchParams[],
    created: [] as Record<string, unknown>[],
    updated: [] as { id: string; body: Record<string, unknown> }[],
  }
  server.use(
    http.get(apiUrl('/api/admin/coupons'), ({ request }) => {
      state.lists.push(new URL(request.url).searchParams)
      return HttpResponse.json(paged(items))
    }),
    http.post(apiUrl('/api/admin/coupons'), async ({ request }) => {
      const body = (await request.json()) as Record<string, unknown>
      state.created.push(body)
      return HttpResponse.json(coupon({ ...body, id: 'c-new' } as Partial<Coupon>), {
        status: 201,
      })
    }),
    http.put(apiUrl('/api/admin/coupons/:id'), async ({ request, params }) => {
      const body = (await request.json()) as Record<string, unknown>
      state.updated.push({ id: String(params.id), body })
      return HttpResponse.json(coupon({ ...body, id: String(params.id) } as Partial<Coupon>))
    }),
  )
  return state
}

beforeEach(() => {
  vi.useFakeTimers({ toFake: ['Date'] })
  vi.setSystemTime(NOW)
  setDesktop(true)
  signInAdmin()
})

afterEach(() => {
  vi.useRealTimers()
  window.matchMedia = originalMatchMedia
})

describe('Quản trị mã giảm giá', () => {
  it('bảng mã: mức giảm, hiệu lực theo giờ VN, số lượt đã dùng, trạng thái', async () => {
    mockApi([
      coupon({ redeemedCount: 3 }),
      coupon({
        id: 'c-2',
        code: 'GIAM50K',
        kind: 'Fixed',
        value: 50000,
        maxDiscount: null,
        minOrderAmount: 300000,
        maxRedemptions: null,
      }),
      coupon({ id: 'c-3', code: 'HETHAN', validUntil: '2026-11-01T17:00:00Z' }),
      coupon({ id: 'c-4', code: 'TAMTAT', isActive: false }),
    ])
    renderRoute(PAGE)
    const table = await screen.findByRole('table', { name: 'Danh sách mã giảm giá' })
    const row = (code: string) => within(within(table).getByText(code).closest('tr')!)
    expect(row('CHAOBAN10').getByText('Giảm 10%, tối đa 50.000 ₫')).toBeInTheDocument()
    expect(row('CHAOBAN10').getByText('01/11/2026 – 31/12/2026')).toBeInTheDocument()
    expect(row('CHAOBAN10').getByText('3/100')).toBeInTheDocument()
    expect(row('CHAOBAN10').getByText('Đang bật')).toBeInTheDocument()
    expect(row('GIAM50K').getByText('Giảm 50.000 ₫')).toBeInTheDocument()
    expect(row('GIAM50K').getByText(/Đơn từ 300\.000/)).toBeInTheDocument()
    expect(row('GIAM50K').getByText('Không giới hạn')).toBeInTheDocument()
    expect(row('HETHAN').getByText('Hết hạn')).toBeInTheDocument()
    expect(row('TAMTAT').getByText('Đang tắt')).toBeInTheDocument()
  })

  it('tìm theo mã và lọc trạng thái ⇒ query search/isActive, giữ trên URL', async () => {
    const api = mockApi()
    const { router } = renderRoute(PAGE)
    await screen.findByRole('table')
    await userEvent.type(screen.getByLabelText('Tìm theo mã'), 'chao')
    await userEvent.click(screen.getByRole('button', { name: 'Tìm' }))
    await userEvent.selectOptions(screen.getByLabelText('Trạng thái'), 'inactive')
    await waitFor(() => expect(api.lists.at(-1)?.get('isActive')).toBe('false'))
    expect(api.lists.at(-1)?.get('search')).toBe('chao')
    expect(router.state.location.search).toBe('?q=chao&trang-thai=dang-tat')
  })

  it('tạo mã: chuẩn hoá mã, ngày theo giờ VN, bỏ maxDiscount khi cố định', async () => {
    const api = mockApi([])
    renderRoute(PAGE)
    expect(await screen.findByText('Chưa có mã giảm giá nào')).toBeInTheDocument()
    await userEvent.click(screen.getAllByRole('button', { name: 'Tạo mã' })[0]!)
    const dialog = await screen.findByRole('dialog', { name: 'Tạo mã giảm giá' })
    const d = within(dialog)
    await userEvent.type(d.getByLabelText('Mã'), 'tet2027')
    await userEvent.selectOptions(d.getByLabelText('Loại giảm'), 'Fixed')
    expect(d.queryByLabelText('Giảm tối đa (đồng)')).not.toBeInTheDocument()
    await userEvent.type(d.getByLabelText('Số tiền giảm (đồng)'), '30.000')
    await userEvent.type(d.getByLabelText('Đơn tối thiểu (đồng)'), '200000')
    await userEvent.clear(d.getByLabelText('Từ ngày'))
    await userEvent.type(d.getByLabelText('Từ ngày'), '2027-01-20')
    await userEvent.clear(d.getByLabelText('Đến hết ngày'))
    await userEvent.type(d.getByLabelText('Đến hết ngày'), '2027-02-10')
    await userEvent.type(d.getByLabelText('Tổng số lượt'), '500')
    await userEvent.click(d.getByRole('button', { name: 'Tạo mã' }))

    await waitFor(() => expect(api.created).toHaveLength(1))
    expect(api.created[0]).toEqual({
      code: 'TET2027',
      kind: 'Fixed',
      value: 30000,
      maxDiscount: null,
      minOrderAmount: 200000,
      validFrom: '2027-01-19T17:00:00.000Z',
      validUntil: '2027-02-10T17:00:00.000Z',
      maxRedemptions: 500,
      perUserLimit: 1,
      isActive: true,
    })
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('form chặn giá trị sai trước khi gọi API', async () => {
    const api = mockApi()
    renderRoute(PAGE)
    await screen.findByRole('table')
    await userEvent.click(screen.getAllByRole('button', { name: 'Tạo mã' })[0]!)
    const d = within(await screen.findByRole('dialog'))
    await userEvent.type(d.getByLabelText('Mã'), 'ab')
    await userEvent.type(d.getByLabelText('Phần trăm giảm'), '150')
    await userEvent.click(d.getByRole('button', { name: 'Tạo mã' }))
    expect(await d.findByText(/Mã dài 3–32 ký tự/)).toBeInTheDocument()
    expect(d.getByText('Phần trăm giảm là số nguyên từ 1 đến 100.')).toBeInTheDocument()
    expect(api.created).toHaveLength(0)
  })

  it('mã trùng (409 coupon.code_taken) ⇒ lỗi ngay dưới ô mã, hộp thoại vẫn mở', async () => {
    mockApi()
    server.use(http.post(apiUrl('/api/admin/coupons'), () => problem(409, 'coupon.code_taken')))
    renderRoute(PAGE)
    await screen.findByRole('table')
    await userEvent.click(screen.getAllByRole('button', { name: 'Tạo mã' })[0]!)
    const d = within(await screen.findByRole('dialog'))
    await userEvent.type(d.getByLabelText('Mã'), 'CHAOBAN10')
    await userEvent.type(d.getByLabelText('Phần trăm giảm'), '10')
    await userEvent.click(d.getByRole('button', { name: 'Tạo mã' }))
    expect(await d.findByText('Mã này đã tồn tại. Bạn chọn mã khác nhé.')).toBeInTheDocument()
    expect(d.getByLabelText('Mã')).toHaveAttribute('aria-invalid', 'true')
  })

  it('sửa mã đã có lượt dùng: khoá mã/loại/mức giảm, gửi lại giá trị cũ + hạn mới', async () => {
    const api = mockApi([coupon({ redeemedCount: 2 })])
    renderRoute(PAGE)
    await userEvent.click(await screen.findByRole('button', { name: 'Sửa mã CHAOBAN10' }))
    const d = within(await screen.findByRole('dialog', { name: 'Sửa mã CHAOBAN10' }))
    expect(d.getByText(/Mã đã có 2 lượt dùng/)).toBeInTheDocument()
    expect(d.getByLabelText('Mã')).toHaveAttribute('readonly')
    expect(d.getByLabelText('Phần trăm giảm')).toHaveAttribute('readonly')
    expect(d.getByLabelText('Loại giảm')).toHaveAttribute('readonly')
    await userEvent.clear(d.getByLabelText('Tổng số lượt'))
    await userEvent.type(d.getByLabelText('Tổng số lượt'), '200')
    await userEvent.click(d.getByRole('button', { name: 'Lưu thay đổi' }))
    await waitFor(() => expect(api.updated).toHaveLength(1))
    expect(api.updated[0]).toEqual({
      id: 'c-1',
      body: {
        code: 'CHAOBAN10',
        kind: 'Percent',
        value: 10,
        maxDiscount: 50000,
        minOrderAmount: null,
        // Ngày không đổi ⇒ giữ nguyên thời điểm gốc.
        validFrom: '2026-10-31T17:00:00Z',
        validUntil: '2026-12-31T17:00:00Z',
        maxRedemptions: 200,
        perUserLimit: 1,
        isActive: true,
      },
    })
  })

  it('409 immutable_after_use ⇒ thông điệp chung trong hộp thoại', async () => {
    mockApi()
    server.use(
      http.put(apiUrl('/api/admin/coupons/:id'), () => problem(409, 'coupon.immutable_after_use')),
    )
    renderRoute(PAGE)
    await userEvent.click(await screen.findByRole('button', { name: 'Sửa mã CHAOBAN10' }))
    const d = within(await screen.findByRole('dialog'))
    await userEvent.click(d.getByRole('button', { name: 'Lưu thay đổi' }))
    expect(await d.findByRole('alert')).toHaveTextContent(
      'Mã đã có lượt dùng nên không thể đổi mã, loại hoặc mức giảm.',
    )
  })

  it('công tắc bật/tắt nhanh ⇒ PUT đủ trường với isActive mới', async () => {
    const api = mockApi()
    renderRoute(PAGE)
    await userEvent.click(await screen.findByRole('switch', { name: 'Bật mã CHAOBAN10' }))
    await waitFor(() => expect(api.updated).toHaveLength(1))
    expect(api.updated[0]!.body).toMatchObject({ code: 'CHAOBAN10', isActive: false, value: 10 })
    expect(await screen.findByText('Đã tắt mã CHAOBAN10.')).toBeInTheDocument()
  })

  it('xem lượt dùng: phân trang, lượt đã trả ghi "Đã trả lượt" kèm thời điểm', async () => {
    mockApi([coupon({ redeemedCount: 1 })])
    const pages: string[] = []
    const r = (o: Partial<Redemption>): Redemption => ({
      id: 'r-1',
      userId: 'u-1',
      userName: 'Lê Minh Anh',
      bookingId: '44444444-4444-4444-8444-444444444444',
      discountAmount: 37500,
      createdAt: '2026-11-20T12:00:00Z',
      releasedAt: null,
      ...o,
    })
    server.use(
      http.get(apiUrl('/api/admin/coupons/:id/redemptions'), ({ request }) => {
        const page = new URL(request.url).searchParams.get('page') ?? '1'
        pages.push(page)
        return HttpResponse.json(
          page === '1'
            ? paged(
                [r({}), r({ id: 'r-2', userName: 'Trần Bảo', releasedAt: '2026-11-20T12:20:00Z' })],
                1,
                10,
                12,
              )
            : paged([r({ id: 'r-3', userName: 'Phạm Hà' })], 2, 10, 12),
        )
      }),
    )
    renderRoute(PAGE)
    await userEvent.click(await screen.findByRole('button', { name: 'Xem lượt dùng mã CHAOBAN10' }))
    const d = within(await screen.findByRole('dialog', { name: 'Lượt dùng mã CHAOBAN10' }))
    expect(await d.findByText('Lê Minh Anh')).toBeInTheDocument()
    expect(d.getByText('Đang dùng')).toBeInTheDocument()
    expect(d.getByText('Đã trả lượt')).toBeInTheDocument()
    expect(d.getByText('Trả lượt lúc 20/11/2026 19:20')).toBeInTheDocument()
    await userEvent.click(d.getByRole('button', { name: /Trang sau|Trang 2/ }))
    expect(await d.findByText('Phạm Hà')).toBeInTheDocument()
    expect(pages).toEqual(['1', '2'])
  })

  it('tải danh sách lỗi ⇒ thông điệp + thử lại', async () => {
    server.use(http.get(apiUrl('/api/admin/coupons'), () => problem(500)))
    renderRoute(PAGE)
    expect(await screen.findByText('Chưa tải được danh sách mã')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Thử lại/ })).toBeInTheDocument()
  })

  it('học viên mở trang ⇒ 403, không gọi API admin', async () => {
    signInStudent()
    let called = false
    server.use(
      http.get(apiUrl('/api/admin/coupons'), () => {
        called = true
        return HttpResponse.json(paged([]))
      }),
    )
    renderRoute(PAGE)
    expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
    expect(called).toBe(false)
  })
})

describe('Tài chính: chi khuyến mãi', () => {
  it('hiện promotionsFunded kèm chú thích nền tảng chịu', async () => {
    server.use(
      http.get(apiUrl('/api/admin/finance/summary'), () =>
        HttpResponse.json({
          from: '2026-10-24',
          to: '2026-11-22',
          gatewayInflow: 12500000,
          walletPayments: 800000,
          escrowHeld: 3200000,
          releasedToTutors: 9450000,
          platformFees: 1050000,
          refunded: 250000,
          withdrawn: 600000,
          pendingWithdrawals: 0,
          pendingWithdrawalCount: 0,
          promotionsFunded: 87500,
        }),
      ),
    )
    renderRoute('/quan-tri/tai-chinh')
    const label = await screen.findByText('Chi khuyến mãi (mã giảm giá)')
    await waitFor(() => expect(label.parentElement).toHaveTextContent(/87\.500/))
    expect(screen.getByText(/do nền tảng chịu/)).toBeInTheDocument()
  })
})
