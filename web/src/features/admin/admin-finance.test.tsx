import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import type { components } from '@/api/generated/schema'
import { authStore } from '@/features/auth'
import { paged, setDesktop, signInAdmin } from '@/test/fixtures/admin'
import { authResponse, meResponse, tutorUser } from '@/test/fixtures/auth'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { isValidRange, presetRange } from './dates'

type Dispute = components['schemas']['DisputeDto']
type Withdrawal = components['schemas']['AdminWithdrawalDto']
type Payment = components['schemas']['AdminPaymentDto']
type Summary = components['schemas']['FinanceSummaryDto']

const originalMatchMedia = window.matchMedia
/** 10:00 Chủ Nhật 08/11/2026 giờ VN. */
const NOW = new Date('2026-11-08T03:00:00Z')

function summary(overrides: Partial<Summary> = {}): Summary {
  return {
    from: '2026-10-10',
    to: '2026-11-08',
    gatewayInflow: 12500000,
    walletPayments: 800000,
    escrowHeld: 3200000,
    releasedToTutors: 9450000,
    platformFees: 1050000,
    refunded: 250000,
    withdrawn: 600000,
    pendingWithdrawals: 300000,
    pendingWithdrawalCount: 1,
    promotionsFunded: 0,
    ...overrides,
  }
}

function dispute(overrides: Partial<Dispute> = {}): Dispute {
  return {
    id: 'd-1',
    bookingId: 'b-1',
    sessionId: 's-1',
    sessionStartsAt: '2026-11-07T12:00:00Z',
    sessionEndsAt: '2026-11-07T13:30:00Z',
    amount: 450000,
    payoutStatus: 'Disputed',
    studentId: 'st',
    studentName: 'Lê Khánh Linh',
    tutorId: 't',
    tutorName: 'Trần Minh Quân',
    reason: 'Gia sư vào lớp trễ 40 phút.',
    status: 'Open',
    resolutionNote: null,
    resolvedAt: null,
    createdAt: '2026-11-07T14:00:00Z',
    ...overrides,
  }
}

function withdrawal(overrides: Partial<Withdrawal> = {}): Withdrawal {
  return {
    id: 'w-1',
    userId: 'u-lan',
    userName: 'Nguyễn Thị Lan',
    userEmail: 'lan@vidu.vn',
    amount: 200000,
    bankName: 'Vietcombank',
    maskedBankAccount: '******4556',
    accountHolder: 'NGUYEN THI LAN',
    status: 'Requested',
    rejectionReason: null,
    payoutReference: null,
    processedBy: null,
    createdAt: '2026-11-08T02:00:00Z',
    processedAt: null,
    ...overrides,
  }
}

function payment(overrides: Partial<Payment> = {}): Payment {
  return {
    id: 'p-1',
    txnRef: 'TP2611080001',
    bookingId: 'b-1',
    studentId: 'st',
    studentName: 'Lê Khánh Linh',
    studentEmail: 'linh@vidu.vn',
    tutorId: 't',
    tutorName: 'Trần Minh Quân',
    amount: 400000,
    provider: 'Simulated',
    status: 'Succeeded',
    providerTxnNo: null,
    responseCode: '00',
    createdAt: '2026-11-08T02:00:00Z',
    expiresAt: '2026-11-08T02:15:00Z',
    processedAt: '2026-11-08T02:01:00Z',
    ...overrides,
  }
}

beforeEach(() => {
  signInAdmin()
  setDesktop(true)
})

afterEach(() => {
  window.matchMedia = originalMatchMedia
  vi.useRealTimers()
})

describe('dates', () => {
  it('khoảng nhanh theo giờ VN; khoảng hợp lệ tối đa 366 ngày', () => {
    const now = NOW.getTime()
    expect(presetRange('d7', now)).toEqual({ from: '2026-11-02', to: '2026-11-08' })
    expect(presetRange('d30', now)).toEqual({ from: '2026-10-10', to: '2026-11-08' })
    expect(presetRange('month', now)).toEqual({ from: '2026-11-01', to: '2026-11-08' })
    // 23:30 ngày 08/11 UTC đã là 09/11 giờ VN.
    expect(presetRange('d7', Date.parse('2026-11-08T17:30:00Z')).to).toBe('2026-11-09')
    expect(isValidRange('2026-11-08', '2026-11-01')).toBe(false)
    expect(isValidRange('2025-11-08', '2026-11-08')).toBe(true)
    expect(isValidRange('2025-11-07', '2026-11-08')).toBe(false)
  })
})

describe('Phân quyền admin', () => {
  it.each([
    '/quan-tri',
    '/quan-tri/thanh-toan',
    '/quan-tri/khieu-nai',
    '/quan-tri/rut-tien',
    '/quan-tri/tai-chinh',
  ])('gia sư mở %s ⇒ 403', async (path) => {
    authStore.setSession(authResponse(tutorUser))
    server.use(
      http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
      http.all(apiUrl('/api/admin/*'), () => {
        throw new Error('không được gọi API admin')
      }),
    )
    renderRoute(path)
    expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
  })
})

describe('AdminHomePage', () => {
  it('4 ô số liệu từ finance/summary + đếm việc cần làm', async () => {
    server.use(
      http.get(apiUrl('/api/admin/finance/summary'), () => HttpResponse.json(summary())),
      http.get(apiUrl('/api/admin/finance/trend'), () => HttpResponse.json(trend())),
      http.get(apiUrl('/api/admin/tutors'), () => HttpResponse.json(paged([], 1, 1, 2))),
      http.get(apiUrl('/api/admin/disputes'), () => HttpResponse.json(paged([], 1, 1, 1))),
      http.get(apiUrl('/api/admin/withdrawals'), () => HttpResponse.json(paged([], 1, 1, 3))),
    )
    renderRoute('/quan-tri')
    expect(await screen.findByText('12.500.000 ₫')).toBeInTheDocument()
    expect(screen.getByText('1.050.000 ₫')).toBeInTheDocument()
    const todo = screen.getByRole('region', { name: 'Việc cần làm' })
    const row = within(todo).getByText('Khiếu nại đang mở').closest('li')!
    await waitFor(() => expect(row).toHaveTextContent('1'))
    expect(row).toHaveTextContent('Đang chờ bạn xử lý')
    expect(within(todo).getByRole('link', { name: /Hồ sơ gia sư chờ duyệt/ })).toHaveAttribute(
      'href',
      '/quan-tri/gia-su',
    )
  })
})

function trend(values: [number, number, number][] = []) {
  const days = Array.from({ length: 30 }, (_, i) => {
    const d = new Date(Date.UTC(2026, 10, 7 + i))
    const [g, r, f] = values[i] ?? [0, 0, 0]
    return {
      date: d.toISOString().slice(0, 10),
      gatewayInflow: g,
      releasedToTutors: r,
      platformFees: f,
    }
  })
  return { from: days[0]!.date, to: days[29]!.date, days }
}

describe('FinanceTrendChart (trang tổng quan)', () => {
  function useHome(data: ReturnType<typeof trend>) {
    server.use(
      http.get(apiUrl('/api/admin/finance/summary'), () => HttpResponse.json(summary())),
      http.get(apiUrl('/api/admin/finance/trend'), () => HttpResponse.json(data)),
      http.get(apiUrl('/api/admin/tutors'), () => HttpResponse.json(paged([], 1, 1, 0))),
      http.get(apiUrl('/api/admin/disputes'), () => HttpResponse.json(paged([], 1, 1, 0))),
      http.get(apiUrl('/api/admin/withdrawals'), () => HttpResponse.json(paged([], 1, 1, 0))),
    )
  }

  it('vẽ cột theo ngày, đổi số liệu bằng nút, có tooltip khi trỏ và bảng thay thế', async () => {
    const values: [number, number, number][] = []
    values[3] = [500_000, 0, 0]
    values[10] = [1_500_000, 270_000, 30_000]
    useHome(trend(values))
    renderRoute('/quan-tri')

    const chart = await screen.findByRole('group', {
      name: /Tiền vào cổng theo ngày, cộng 2\.000\.000/,
    })
    const region = screen.getByRole('region', { name: 'Dòng tiền 30 ngày' })
    expect(within(region).getByText('2.000.000 ₫')).toBeInTheDocument()

    // Trỏ/Tab vào một ngày → tooltip số tiền đầy đủ.
    const user = userEvent.setup()
    await user.hover(within(chart).getByLabelText(/1\.500\.000/))
    expect(within(region).getByRole('status')).toHaveTextContent('1.500.000 ₫')

    await user.click(within(region).getByRole('radio', { name: 'Phí nền tảng' }))
    expect(
      await within(region).findByRole('group', { name: /Phí nền tảng theo ngày, cộng 30\.000/ }),
    ).toBeInTheDocument()

    await user.click(within(region).getByRole('button', { name: 'Xem dạng bảng' }))
    const table = within(region).getByRole('table')
    expect(within(table).getAllByRole('row')).toHaveLength(31)
  })

  it('mỗi cột có role + nhãn đọc được và Tab tới được (axe aria-prohibited-attr)', async () => {
    const values: [number, number, number][] = []
    values[10] = [1_500_000, 270_000, 30_000]
    useHome(trend(values))
    renderRoute('/quan-tri')

    const chart = await screen.findByRole('group', { name: /Tiền vào cổng theo ngày/ })
    const bars = within(chart).getAllByRole('img', { name: /₫/ })
    expect(bars).toHaveLength(30)
    for (const bar of bars) expect(bar).toHaveAttribute('tabindex', '0')
    // Không còn phần tử nào có nhãn mà thiếu role.
    expect(chart.querySelectorAll('[aria-label]:not([role])')).toHaveLength(0)
  })

  it('30 ngày không có giao dịch → lời nhắn rỗng, không vẽ biểu đồ', async () => {
    useHome(trend())
    renderRoute('/quan-tri')
    expect(await screen.findByText('Chưa có giao dịch trong 30 ngày gần nhất.')).toBeInTheDocument()
    expect(screen.queryByRole('group', { name: /theo ngày/ })).not.toBeInTheDocument()
  })
})

describe('PaymentsPage', () => {
  it('lọc trạng thái + khoảng ngày ghi vào URL và gọi API; khoảng sai báo lỗi', async () => {
    const calls: URLSearchParams[] = []
    server.use(
      http.get(apiUrl('/api/admin/payments'), ({ request }) => {
        calls.push(new URL(request.url).searchParams)
        return HttpResponse.json(paged([payment()]))
      }),
    )
    const user = userEvent.setup()
    const { router } = renderRoute('/quan-tri/thanh-toan')
    expect(await screen.findByText('TP2611080001')).toBeInTheDocument()

    await user.selectOptions(screen.getByLabelText('Trạng thái'), 'Failed')
    await waitFor(() => expect(router.state.location.search).toBe('?trang-thai=that-bai'))
    await waitFor(() => expect(calls.at(-1)!.get('status')).toBe('Failed'))

    await user.type(screen.getByLabelText('Từ ngày'), '2026-11-08')
    await user.type(screen.getByLabelText('Đến ngày'), '2026-11-01')
    await user.click(screen.getByRole('button', { name: 'Lọc' }))
    expect(await screen.findByText(/Ngày bắt đầu phải trước/)).toBeInTheDocument()

    await user.clear(screen.getByLabelText('Từ ngày'))
    await user.type(screen.getByLabelText('Từ ngày'), '2026-10-01')
    await user.click(screen.getByRole('button', { name: 'Lọc' }))
    await waitFor(() =>
      expect(router.state.location.search).toBe(
        '?trang-thai=that-bai&tu=2026-10-01&den=2026-11-01',
      ),
    )
    await waitFor(() => expect(calls.at(-1)!.get('from')).toBe('2026-10-01'))
    expect(calls.at(-1)!.get('to')).toBe('2026-11-01')
  })
})

describe('DisputesPage', () => {
  it('cảnh báo ghi chú hiển thị cho cả hai bên; bắt buộc chọn cách + ghi chú', async () => {
    const bodies: unknown[] = []
    server.use(
      http.get(apiUrl('/api/admin/disputes'), () => HttpResponse.json(paged([dispute()]))),
      http.post(apiUrl('/api/admin/disputes/d-1/resolve'), async ({ request }) => {
        bodies.push(await request.json())
        return HttpResponse.json(dispute({ status: 'Refunded' }))
      }),
    )
    const user = userEvent.setup()
    renderRoute('/quan-tri/khieu-nai')
    await user.click(
      await screen.findByRole('button', { name: 'Giải quyết khiếu nại của Lê Khánh Linh' }),
    )
    const dialog = await screen.findByRole('alertdialog')
    expect(within(dialog).getByRole('note')).toHaveTextContent(
      'Ghi chú hiển thị cho cả học viên và gia sư',
    )
    expect(within(dialog).getByText('Gia sư vào lớp trễ 40 phút.')).toBeInTheDocument()

    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận quyết định' }))
    expect(await within(dialog).findByText('Chọn cách giải quyết.')).toBeInTheDocument()
    expect(within(dialog).getByText(/Nhập ghi chú/)).toBeInTheDocument()
    expect(bodies).toHaveLength(0)

    await user.click(within(dialog).getByLabelText(/Hoàn tiền cho học viên/))
    await user.type(within(dialog).getByLabelText('Ghi chú quyết định'), 'Đã kiểm nhật ký lớp.')
    await user.click(within(dialog).getByRole('button', { name: 'Xác nhận quyết định' }))
    await waitFor(() =>
      expect(bodies).toEqual([{ action: 'refund', note: 'Đã kiểm nhật ký lớp.' }]),
    )
  })

  it('tab ghi vào URL; khiếu nại đã xử lý hiện ghi chú, không có nút', async () => {
    const statuses: string[] = []
    server.use(
      http.get(apiUrl('/api/admin/disputes'), ({ request }) => {
        const s = new URL(request.url).searchParams.get('status')!
        statuses.push(s)
        return HttpResponse.json(
          paged(
            s === 'Released'
              ? [dispute({ status: 'Released', resolutionNote: 'Buổi học hợp lệ.' })]
              : [],
          ),
        )
      }),
    )
    const user = userEvent.setup()
    const { router } = renderRoute('/quan-tri/khieu-nai')
    expect(await screen.findByText('Không có khiếu nại đang mở')).toBeInTheDocument()
    await user.click(screen.getByRole('tab', { name: 'Đã giải ngân' }))
    await waitFor(() => expect(router.state.location.search).toBe('?trang-thai=da-giai-ngan'))
    expect(await screen.findByText('Ghi chú: Buổi học hợp lệ.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Giải quyết/ })).not.toBeInTheDocument()
    expect(statuses).toEqual(['Open', 'Released'])
  })
})

describe('WithdrawalsAdminPage', () => {
  it('duyệt: tải số tài khoản đầy đủ khi mở hộp; cổng giả lập ⇒ thông điệp simulated_funds', async () => {
    let detailCalls = 0
    server.use(
      http.get(apiUrl('/api/admin/withdrawals'), () => HttpResponse.json(paged([withdrawal()]))),
      http.get(apiUrl('/api/admin/withdrawals/w-1'), () => {
        detailCalls += 1
        return HttpResponse.json({ withdrawal: withdrawal(), bankAccount: '0011223344556' })
      }),
      http.post(apiUrl('/api/admin/withdrawals/w-1/approve'), () =>
        problem(409, 'withdrawal.simulated_funds'),
      ),
    )
    const user = userEvent.setup()
    renderRoute('/quan-tri/rut-tien')
    expect(await screen.findByText('******4556')).toBeInTheDocument()
    expect(screen.queryByText('0011223344556')).not.toBeInTheDocument()
    expect(detailCalls).toBe(0)

    await user.click(
      screen.getByRole('button', { name: 'Ghi nhận đã chuyển khoản cho Nguyễn Thị Lan' }),
    )
    const dialog = await screen.findByRole('alertdialog')
    expect(await within(dialog).findByText('0011223344556')).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'Đã chuyển khoản' }))
    expect(await within(dialog).findByText('Không duyệt được ở chế độ giả lập')).toBeInTheDocument()
    expect(within(dialog).getByText(/chế độ giả lập: tiền chỉ là số liệu thử/)).toBeInTheDocument()
    expect(within(dialog).getByRole('button', { name: 'Đã chuyển khoản' })).toBeDisabled()
  })

  it('từ chối bắt buộc lý do ⇒ POST reject', async () => {
    const bodies: unknown[] = []
    server.use(
      http.get(apiUrl('/api/admin/withdrawals'), () => HttpResponse.json(paged([withdrawal()]))),
      http.post(apiUrl('/api/admin/withdrawals/w-1/reject'), async ({ request }) => {
        bodies.push(await request.json())
        return HttpResponse.json(withdrawal({ status: 'Rejected' }))
      }),
    )
    const user = userEvent.setup()
    renderRoute('/quan-tri/rut-tien')
    await user.click(
      await screen.findByRole('button', { name: 'Từ chối yêu cầu rút của Nguyễn Thị Lan' }),
    )
    const dialog = await screen.findByRole('alertdialog')
    await user.click(within(dialog).getByRole('button', { name: 'Từ chối' }))
    expect(await within(dialog).findByText('Nhập lý do từ chối.')).toBeInTheDocument()
    await user.type(within(dialog).getByLabelText('Lý do từ chối'), 'Sai tên chủ tài khoản')
    await user.click(within(dialog).getByRole('button', { name: 'Từ chối' }))
    await waitFor(() => expect(bodies).toEqual([{ reason: 'Sai tên chủ tài khoản' }]))
  })
})

describe('FinancePage', () => {
  it('không tự chạy kiểm tra; lệch ⇒ khối danger liệt kê từng mục lệch', async () => {
    let integrityCalls = 0
    server.use(
      http.get(apiUrl('/api/admin/finance/summary'), () => HttpResponse.json(summary())),
      http.get(apiUrl('/api/admin/finance/integrity'), () => {
        integrityCalls += 1
        return HttpResponse.json({
          ok: false,
          checkedAt: '2026-11-08T03:21:00Z',
          checks: [
            { name: 'total_balance_zero', ok: true, detail: 'Đạt' },
            {
              name: 'escrow_matches_held_sessions',
              ok: false,
              detail: 'Escrow 3.200.000 ₫ khác tiền các buổi đang giữ 2.750.000 ₫.',
            },
            { name: 'journals_balanced', ok: false, detail: '1 bút toán lệch: j-9' },
          ],
        })
      }),
    )
    const user = userEvent.setup()
    renderRoute('/quan-tri/tai-chinh')
    expect(await screen.findByText('12.500.000 ₫')).toBeInTheDocument()
    expect(screen.getByText('Chờ rút (1 yêu cầu)')).toBeInTheDocument()
    expect(integrityCalls).toBe(0)

    await user.click(screen.getByRole('button', { name: 'Chạy kiểm tra' }))
    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Phát hiện 2 mục lệch')
    const items = within(alert).getAllByRole('listitem')
    expect(items[0]).toHaveTextContent('Lệch: Tiền đang giữ khớp các buổi học')
    expect(items[0]).toHaveTextContent('Escrow 3.200.000 ₫ khác')
    expect(items[1]).toHaveTextContent('Lệch: Mọi bút toán cân bằng')
    expect(items[2]).toHaveTextContent('Đạt: Tổng số dư mọi tài khoản bằng 0')
  })

  it('khoảng nhanh "7 ngày" ghi URL và gọi summary đúng ngày', async () => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(NOW)
    const calls: URLSearchParams[] = []
    server.use(
      http.get(apiUrl('/api/admin/finance/summary'), ({ request }) => {
        calls.push(new URL(request.url).searchParams)
        return HttpResponse.json(summary())
      }),
    )
    const user = userEvent.setup()
    const { router } = renderRoute('/quan-tri/tai-chinh')
    await screen.findByText('12.500.000 ₫')
    expect(calls[0]!.get('from')).toBeNull()
    await user.click(screen.getByRole('button', { name: '7 ngày' }))
    await waitFor(() => expect(router.state.location.search).toBe('?tu=2026-11-02&den=2026-11-08'))
    await waitFor(() => expect(calls.at(-1)!.get('from')).toBe('2026-11-02'))
  })

  it('đánh dấu khoảng nhanh đang áp dụng theo khoảng API trả về', async () => {
    vi.useFakeTimers({ toFake: ['Date'] })
    vi.setSystemTime(NOW)
    server.use(
      http.get(apiUrl('/api/admin/finance/summary'), ({ request }) => {
        const q = new URL(request.url).searchParams
        const from = q.get('from')
        const to = q.get('to')
        return HttpResponse.json(from && to ? summary({ from, to }) : summary())
      }),
    )
    const user = userEvent.setup()
    renderRoute('/quan-tri/tai-chinh')
    await screen.findByText('12.500.000 ₫')
    // Mặc định API dùng 30 ngày tới hôm nay (10/10 – 08/11) ⇒ "30 ngày" đang chọn.
    expect(screen.getByRole('button', { name: '30 ngày' })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByRole('button', { name: '7 ngày' })).toHaveAttribute('aria-pressed', 'false')
    await user.click(screen.getByRole('button', { name: '7 ngày' }))
    await waitFor(() =>
      expect(screen.getByRole('button', { name: '7 ngày' })).toHaveAttribute(
        'aria-pressed',
        'true',
      ),
    )
    expect(screen.getByRole('button', { name: '30 ngày' })).toHaveAttribute('aria-pressed', 'false')
  })
})
