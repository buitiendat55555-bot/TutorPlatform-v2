import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { beforeEach, describe, expect, it } from 'vitest'

import type { components } from '@/api/generated/schema'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

type Tx = components['schemas']['WalletTransactionDto']

function tx(overrides: Partial<Tx>): Tx {
  return {
    id: crypto.randomUUID(),
    journalId: crypto.randomUUID(),
    journalType: 'Deposit',
    account: 'Escrow',
    amount: 375000,
    balanceAfter: 375000,
    bookingId: null,
    withdrawalId: null,
    description: 'Thanh toán buổi Toán · THPT',
    createdAt: '2026-11-07T12:00:00Z',
    ...overrides,
  }
}

function paged(items: Tx[], page = 1, totalCount = items.length) {
  return { items, page, pageSize: 20, totalCount, totalPages: Math.ceil(totalCount / 20) }
}

beforeEach(() => {
  signInStudent()
})

describe('WalletPage', () => {
  it('3 số dư + nhãn trạng thái theo journalType', async () => {
    server.use(
      http.get(apiUrl('/api/wallet'), () =>
        HttpResponse.json({ available: 1250000, escrow: 750000, withdrawalHold: 300000 }),
      ),
      http.get(apiUrl('/api/wallet/transactions'), () =>
        HttpResponse.json(
          paged([
            tx({
              journalType: 'WalletPayment',
              account: 'Available',
              amount: -375000,
              bookingId: 'b1',
            }),
            tx({
              journalType: 'Release',
              account: 'Available',
              amount: 225000,
              description: 'Giải ngân buổi 05/11',
            }),
            tx({
              journalType: 'Refund',
              account: 'Available',
              amount: 250000,
              description: 'Hoàn tiền lịch bị từ chối',
            }),
          ]),
        ),
      ),
    )
    renderRoute('/vi')
    const card = await screen.findByRole('region', { name: 'Số dư ví' })
    expect(within(card).getByText('1.250.000 ₫')).toBeInTheDocument()
    expect(within(card).getByText('750.000 ₫')).toBeInTheDocument()
    expect(within(card).getByText('300.000 ₫')).toBeInTheDocument()
    expect(within(card).getByText('Đang giữ (escrow)')).toBeInTheDocument()
    expect(within(card).getByText('Chờ rút')).toBeInTheDocument()

    const history = await screen.findByRole('region', { name: 'Lịch sử giao dịch' })
    const rows = await within(history).findAllByRole('listitem')
    expect(within(rows[0]!).getByText('Đang giữ')).toBeInTheDocument()
    expect(within(rows[0]!).getByText('-375.000 ₫')).toBeInTheDocument()
    expect(within(rows[0]!).getByRole('link', { name: 'Xem lịch học' })).toHaveAttribute(
      'href',
      '/bookings/b1',
    )
    expect(within(rows[1]!).getByText('Đã giải ngân')).toBeInTheDocument()
    expect(within(rows[1]!).getByText('+225.000 ₫')).toBeInTheDocument()
    expect(within(rows[2]!).getByText('Hoàn tiền')).toBeInTheDocument()
    // Học viên không có nút rút tiền.
    expect(screen.queryByRole('link', { name: 'Rút tiền' })).not.toBeInTheDocument()
  })

  it('phân trang ghi `trang` lên URL; rỗng ⇒ trạng thái rỗng', async () => {
    const pages: string[] = []
    server.use(
      http.get(apiUrl('/api/wallet'), () =>
        HttpResponse.json({ available: 0, escrow: 0, withdrawalHold: 0 }),
      ),
      http.get(apiUrl('/api/wallet/transactions'), ({ request }) => {
        const page = new URL(request.url).searchParams.get('page') ?? '1'
        pages.push(page)
        return HttpResponse.json(paged([tx({ description: `Trang ${page}` })], Number(page), 45))
      }),
    )
    const { router } = renderRoute('/vi')
    expect(await screen.findByText('Trang 1')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Trang 2' }))
    expect(await screen.findByText('Trang 2', { selector: 'p' })).toBeInTheDocument()
    expect(router.state.location.search).toBe('?trang=2')
    expect(pages).toEqual(['1', '2'])
  })

  it('lỗi số dư ⇒ thử lại; không có giao dịch ⇒ rỗng', async () => {
    server.use(
      http.get(apiUrl('/api/wallet'), () => problem(403)),
      http.get(apiUrl('/api/wallet/transactions'), () => HttpResponse.json(paged([]))),
    )
    renderRoute('/vi')
    expect(await screen.findByText('Chưa tải được số dư ví')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument()
    expect(await screen.findByText('Chưa có giao dịch nào')).toBeInTheDocument()
  })
})
