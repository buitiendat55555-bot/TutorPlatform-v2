import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import type { components } from '@/api/generated/schema'
import { authStore } from '@/features/auth'
import { authResponse, meResponse, tutorUser } from '@/test/fixtures/auth'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

type Withdrawal = components['schemas']['WithdrawalDto']

const URL_ = '/vi/rut-tien'

function signInTutor(available = 2400000) {
  authStore.setSession(authResponse(tutorUser))
  let wallet = { available, escrow: 1000000, withdrawalHold: 0 }
  const walletCalls = { count: 0 }
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
    http.get(apiUrl('/api/wallet'), () => {
      walletCalls.count += 1
      return HttpResponse.json(wallet)
    }),
  )
  return {
    walletCalls,
    setWallet: (w: typeof wallet) => {
      wallet = w
    },
  }
}

function withdrawal(overrides: Partial<Withdrawal> = {}): Withdrawal {
  return {
    id: 'w1',
    amount: 300000,
    bankName: 'Vietcombank',
    maskedBankAccount: '******7890',
    accountHolder: 'NGUYEN THI LAN',
    status: 'Paid',
    rejectionReason: null,
    payoutReference: 'FT2611',
    createdAt: '2026-11-05T03:00:00Z',
    processedAt: '2026-11-06T03:00:00Z',
    ...overrides,
  }
}

function mockList(items: Withdrawal[]) {
  server.use(
    http.get(apiUrl('/api/withdrawals'), () =>
      HttpResponse.json({ items, page: 1, pageSize: 10, totalCount: items.length, totalPages: 1 }),
    ),
  )
}

describe('WithdrawalsPage', () => {
  it('danh sách chỉ hiện số tài khoản đã che, có mã chuyển khoản', async () => {
    signInTutor()
    mockList([withdrawal()])
    renderRoute(URL_)
    const list = await screen.findByRole('list', { name: 'Danh sách yêu cầu rút tiền' })
    expect(within(list).getByText(/Vietcombank · \*{6}7890 · NGUYEN THI LAN/)).toBeInTheDocument()
    expect(within(list).getByText('Đã chuyển khoản')).toBeInTheDocument()
    expect(within(list).getByText(/FT2611/)).toBeInTheDocument()
  })

  it('rỗng ⇒ hướng dẫn; lỗi ⇒ thử lại', async () => {
    signInTutor()
    let fail = true
    server.use(
      http.get(apiUrl('/api/withdrawals'), () =>
        fail
          ? problem(404, 'x')
          : HttpResponse.json({ items: [], page: 1, pageSize: 10, totalCount: 0 }),
      ),
    )
    const user = userEvent.setup()
    renderRoute(URL_)
    expect(await screen.findByText('Chưa tải được yêu cầu rút tiền')).toBeInTheDocument()
    fail = false
    await user.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByText('Chưa có yêu cầu rút tiền nào')).toBeInTheDocument()
  })

  it('kiểm số tiền ≤ dùng được và thông tin ngân hàng bắt buộc trước khi gửi', async () => {
    signInTutor(400000)
    mockList([])
    const bodies: unknown[] = []
    server.use(
      http.post(apiUrl('/api/withdrawals'), async ({ request }) => {
        bodies.push(await request.json())
        return HttpResponse.json(withdrawal({ status: 'Requested', amount: 400000 }), {
          status: 201,
        })
      }),
    )
    const user = userEvent.setup()
    renderRoute(URL_)
    await user.click(await screen.findByRole('button', { name: 'Yêu cầu rút tiền' }))
    const dialog = await screen.findByRole('dialog')
    await user.type(within(dialog).getByLabelText('Số tiền (VND)'), '500000')
    await user.click(within(dialog).getByRole('button', { name: 'Gửi yêu cầu' }))
    expect(await within(dialog).findByText(/vượt số dư dùng được/)).toBeInTheDocument()
    expect(within(dialog).getByText(/Nhập tên ngân hàng/)).toBeInTheDocument()
    expect(within(dialog).getByText(/Số tài khoản gồm 6–20 chữ số/)).toBeInTheDocument()
    expect(within(dialog).getByText(/Nhập tên chủ tài khoản/)).toBeInTheDocument()
    expect(bodies).toHaveLength(0)

    await user.click(within(dialog).getByRole('button', { name: 'Rút hết' }))
    await user.type(within(dialog).getByLabelText('Ngân hàng'), 'Vietcombank')
    await user.type(within(dialog).getByLabelText('Số tài khoản'), '12a4')
    await user.type(within(dialog).getByLabelText('Chủ tài khoản'), 'NGUYEN THI LAN')
    await user.click(within(dialog).getByRole('button', { name: 'Gửi yêu cầu' }))
    expect(await within(dialog).findByText(/Số tài khoản gồm 6–20 chữ số/)).toBeInTheDocument()

    await user.clear(within(dialog).getByLabelText('Số tài khoản'))
    await user.type(within(dialog).getByLabelText('Số tài khoản'), '0123456789')
    await user.click(within(dialog).getByRole('button', { name: 'Gửi yêu cầu' }))
    await waitFor(() =>
      expect(bodies).toEqual([
        {
          amount: 400000,
          bankName: 'Vietcombank',
          bankAccount: '0123456789',
          accountHolder: 'NGUYEN THI LAN',
        },
      ]),
    )
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('lỗi nghiệp vụ từ máy chủ hiện dưới ô số tiền', async () => {
    signInTutor(400000)
    mockList([])
    server.use(
      http.post(apiUrl('/api/withdrawals'), () => problem(400, 'wallet.insufficient_funds')),
    )
    const user = userEvent.setup()
    renderRoute(URL_)
    await user.click(await screen.findByRole('button', { name: 'Yêu cầu rút tiền' }))
    const dialog = await screen.findByRole('dialog')
    await user.type(within(dialog).getByLabelText('Số tiền (VND)'), '100000')
    await user.type(within(dialog).getByLabelText('Ngân hàng'), 'ACB')
    await user.type(within(dialog).getByLabelText('Số tài khoản'), '123456')
    await user.type(within(dialog).getByLabelText('Chủ tài khoản'), 'LAN')
    await user.click(within(dialog).getByRole('button', { name: 'Gửi yêu cầu' }))
    expect(await within(dialog).findByText('Số dư ví không đủ.')).toBeInTheDocument()
    expect(within(dialog).getByLabelText('Số tiền (VND)')).toHaveAttribute('aria-invalid', 'true')
  })

  it('đang có yêu cầu chờ ⇒ khoá nút; huỷ qua hộp xác nhận ⇒ làm mới ví', async () => {
    const { walletCalls } = signInTutor()
    mockList([withdrawal({ status: 'Requested', payoutReference: null, processedAt: null })])
    const cancelled: string[] = []
    server.use(
      http.post(apiUrl('/api/withdrawals/:id/cancel'), ({ params }) => {
        cancelled.push(String(params.id))
        return HttpResponse.json(withdrawal({ status: 'Cancelled' }))
      }),
    )
    const user = userEvent.setup()
    renderRoute(URL_)
    expect(await screen.findByText(/đang có một yêu cầu chờ duyệt/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Yêu cầu rút tiền' })).toBeDisabled()

    const before = walletCalls.count
    await user.click(screen.getByRole('button', { name: /Huỷ yêu cầu rút 300\.000/ }))
    const dialog = await screen.findByRole('alertdialog')
    expect(within(dialog).getByText(/trở lại số dư dùng được/)).toBeInTheDocument()
    await user.click(within(dialog).getByRole('button', { name: 'Huỷ yêu cầu' }))
    await waitFor(() => expect(cancelled).toEqual(['w1']))
    await waitFor(() => expect(walletCalls.count).toBeGreaterThan(before))
  })

  it('học viên mở trang rút tiền ⇒ 403', async () => {
    signInStudent()
    renderRoute(URL_)
    expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
  })
})
