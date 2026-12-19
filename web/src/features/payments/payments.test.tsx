import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { beforeEach, describe, expect, it, vi } from 'vitest'

import { redirectTo } from '@/lib/browser'
import { booking, BOOKING_ID, payment, signInStudent } from '@/test/fixtures/booking'
import { TUTOR_ID } from '@/test/fixtures/tutors'
import { apiUrl, problem, publicConfig, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { isSafePaymentUrl } from './safeUrl'

vi.mock('@/lib/browser', () => ({ redirectTo: vi.fn(), copyText: vi.fn(async () => true) }))
// Rút ngắn nhịp hỏi trạng thái (thật: 2 s / 30 s) để test chạy nhanh. Hạn 1,5 s (trước là 300 ms):
// máy tải nặng thì 3 lần hỏi cách 20 ms có lúc vượt 300 ms, test "poll tới Succeeded" chập chờn (Đợt 12).
vi.mock('./polling', () => ({ POLL_INTERVAL_MS: 20, POLL_TIMEOUT_MS: 1500 }))

const CHECKOUT = `/bookings/${BOOKING_ID}/thanh-toan`

function mockCheckout(
  opts: { available?: number; bookingOverrides?: Parameters<typeof booking>[0] } = {},
) {
  server.use(
    http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
      HttpResponse.json(booking(opts.bookingOverrides)),
    ),
    http.get(apiUrl('/api/wallet'), () =>
      HttpResponse.json({ available: opts.available ?? 120000, escrow: 0, withdrawalHold: 0 }),
    ),
  )
}

beforeEach(() => {
  signInStudent()
  vi.mocked(redirectTo).mockReset()
})

describe('isSafePaymentUrl', () => {
  it.each([
    ['https://sandbox.vnpayment.vn/paymentv2/vpcpay.html?x=1', true],
    ['http://localhost:5080/api/payments/simulator?x=1', true],
    ['http://evil.example/pay', false],
    ['javascript:alert(1)', false],
    ['https://user:pass@evil.example', false],
    ['không phải url', false],
    ['https://pay.vnpay.vn/vpcpay.html?x=1', true],
    // https tới máy chủ lạ / giả mạo tên miền / cổng lạ ⇒ chặn.
    ['https://evil.example/pay', false],
    ['https://sandbox.vnpayment.vn.evil.example/pay', false],
    ['https://sandbox.vnpayment.vn:8443/pay', false],
    ['http://sandbox.vnpayment.vn/pay', false],
    ['http://localhost:5081/api/payments/simulator', false],
  ])('%s ⇒ %s', (url, ok) => {
    expect(isSafePaymentUrl(url, 'http://localhost:5080')).toBe(ok)
  })
})

describe('CheckoutPage', () => {
  it('ví thiếu tiền ⇒ lựa chọn ví bị khoá kèm lý do; VNPay ⇒ chuyển tới paymentUrl', async () => {
    mockCheckout({ available: 120000 })
    const paymentUrl = 'http://localhost:5080/api/payments/simulator?vnp_TxnRef=TP1'
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/payments`), () =>
        HttpResponse.json({ paymentUrl, txnRef: 'TP1', expiresAt: new Date().toISOString() }),
      ),
    )
    renderRoute(CHECKOUT)
    const wallet = await screen.findByRole('radio', { name: /Số dư ví — còn 120\.000/ })
    expect(wallet).toBeDisabled()
    expect(await screen.findByText(/Không đủ số dư: còn thiếu 255\.000/)).toBeInTheDocument()
    expect(screen.getByRole('timer', { name: 'Thời gian giữ chỗ còn lại' })).toHaveTextContent(
      /Giữ chỗ còn 1[34]:\d\d/,
    )

    await userEvent.click(screen.getByRole('button', { name: /Thanh toán 375\.000/ }))
    await waitFor(() => expect(redirectTo).toHaveBeenCalledWith(paymentUrl))
  })

  it('URL thanh toán lạ ⇒ không chuyển trang, báo lỗi', async () => {
    mockCheckout()
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/payments`), () =>
        HttpResponse.json({
          paymentUrl: 'http://evil.example/pay',
          txnRef: 'TP1',
          expiresAt: new Date().toISOString(),
        }),
      ),
    )
    renderRoute(CHECKOUT)
    await userEvent.click(await screen.findByRole('button', { name: /Thanh toán 375\.000/ }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Đường dẫn thanh toán không hợp lệ')
    expect(redirectTo).not.toHaveBeenCalled()
  })

  it('đủ số dư ⇒ trả bằng ví, hiện thanh toán thành công', async () => {
    mockCheckout({ available: 500000 })
    let paid = false
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/pay-with-wallet`), () => {
        paid = true
        return HttpResponse.json(booking({ status: 'Pending' }))
      }),
    )
    renderRoute(CHECKOUT)
    const wallet = await screen.findByRole('radio', { name: /Số dư ví — còn 500\.000/ })
    await waitFor(() => expect(wallet).toBeEnabled())
    await userEvent.click(wallet)
    await userEvent.click(screen.getByRole('button', { name: /Thanh toán 375\.000/ }))
    expect(
      await screen.findByRole('heading', { name: 'Thanh toán thành công' }),
    ).toBeInTheDocument()
    expect(paid).toBe(true)
    expect(redirectTo).not.toHaveBeenCalled()
  })

  it('giữ chỗ đã hết hạn ⇒ "Hết thời gian giữ chỗ" + đặt lại', async () => {
    mockCheckout({
      bookingOverrides: { createdAt: new Date(Date.now() - 16 * 60_000).toISOString() },
    })
    renderRoute(CHECKOUT)
    expect(
      await screen.findByRole('heading', { name: 'Hết thời gian giữ chỗ' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Đặt lại' })).toHaveAttribute(
      'href',
      `/dat-lich/${TUTOR_ID}`,
    )
  })

  it('hạn giữ chỗ lấy từ paymentExpiresAt của API, không tự cộng vào createdAt', async () => {
    mockCheckout({
      bookingOverrides: {
        // Tạo đã lâu nhưng backend cấu hình giữ chỗ dài hơn ⇒ vẫn thanh toán được.
        createdAt: new Date(Date.now() - 40 * 60_000).toISOString(),
        paymentExpiresAt: new Date(Date.now() + 5 * 60_000).toISOString(),
      },
    })
    renderRoute(CHECKOUT)
    expect(
      await screen.findByRole('timer', { name: 'Thời gian giữ chỗ còn lại' }),
    ).toHaveTextContent(/Giữ chỗ còn 0[45]:\d\d/)
    expect(screen.queryByRole('heading', { name: 'Hết thời gian giữ chỗ' })).toBeNull()
  })

  it('chính sách huỷ trên trang thanh toán đọc số giờ từ /api/config', async () => {
    server.use(
      http.get(apiUrl('/api/config'), () =>
        HttpResponse.json(publicConfig({ freeCancellationHours: 48 })),
      ),
    )
    mockCheckout()
    renderRoute(CHECKOUT)
    expect(await screen.findByText('Huỷ trước 48 giờ: hoàn 100% về ví.')).toBeInTheDocument()
  })

  it('server báo hết hạn khi bấm thanh toán ⇒ màn hết thời gian giữ chỗ', async () => {
    mockCheckout()
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/payments`), () =>
        problem(409, 'payment.booking_expired'),
      ),
    )
    renderRoute(CHECKOUT)
    await userEvent.click(await screen.findByRole('button', { name: /Thanh toán 375\.000/ }))
    expect(
      await screen.findByRole('heading', { name: 'Hết thời gian giữ chỗ' }),
    ).toBeInTheDocument()
  })

  it('lịch đã thanh toán ⇒ không cho trả lại', async () => {
    mockCheckout({ bookingOverrides: { status: 'Pending' } })
    renderRoute(CHECKOUT)
    expect(
      await screen.findByRole('heading', { name: 'Lịch này đã được thanh toán' }),
    ).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /Thanh toán/ })).not.toBeInTheDocument()
  })

  it('không tìm thấy lịch (IDOR) ⇒ 404', async () => {
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () => problem(404, 'booking.not_found')),
    )
    server.use(
      http.get(apiUrl('/api/wallet'), () =>
        HttpResponse.json({ available: 0, escrow: 0, withdrawalHold: 0 }),
      ),
    )
    renderRoute(CHECKOUT)
    expect(await screen.findByRole('heading', { name: 'Không tìm thấy trang' })).toBeInTheDocument()
  })
})

describe('PaymentResultPage', () => {
  function mockPayment(sequence: ReturnType<typeof payment>[]) {
    let i = 0
    server.use(
      http.get(apiUrl('/api/payments/TP2611070001'), () => {
        const p = sequence[Math.min(i, sequence.length - 1)]!
        i += 1
        return HttpResponse.json(p)
      }),
    )
    return () => i
  }

  it('không tin status trên URL: poll tới khi API báo Succeeded', async () => {
    const calls = mockPayment([
      payment(),
      payment(),
      payment({ status: 'Succeeded', responseCode: '00' }),
    ])
    renderRoute('/payments/result?txnRef=TP2611070001&status=failed')
    expect(await screen.findByText('Đang xác nhận với cổng thanh toán…')).toBeInTheDocument()
    expect(
      await screen.findByRole('heading', { name: 'Thanh toán thành công' }, { timeout: 5000 }),
    ).toBeInTheDocument()
    expect(screen.getByText(/375\.000 ₫ đã được giữ an toàn/)).toBeInTheDocument()
    expect(screen.getByText('TP2611070001')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Xem lịch vừa đặt' })).toHaveAttribute(
      'href',
      `/bookings/${BOOKING_ID}`,
    )
    expect(calls()).toBe(3)
  })

  it('Succeeded nhưng outcome=CreditedToWallet ⇒ "Đã nạp vào ví", không báo thành công', async () => {
    mockPayment([
      payment({
        status: 'Succeeded',
        responseCode: '00',
        outcome: 'CreditedToWallet',
        bookingStatus: 'Expired',
        tutorId: TUTOR_ID,
      }),
    ])
    // Không còn tra chi tiết lịch: request lạ tới /api/bookings/{id} sẽ làm test lỗi (MSW).
    renderRoute('/payments/result?txnRef=TP2611070001&status=success')
    expect(await screen.findByRole('heading', { name: 'Đã nạp vào ví' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Thanh toán thành công' })).toBeNull()
    expect(screen.getByText(/375\.000 ₫ đã được nạp vào ví/)).toBeInTheDocument()
    expect(screen.getByText('Trạng thái lịch: Hết hạn')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Xem ví' })).toHaveAttribute('href', '/vi')
    await waitFor(() =>
      expect(screen.getByRole('link', { name: 'Đặt lại' })).toHaveAttribute(
        'href',
        `/dat-lich/${TUTOR_ID}`,
      ),
    )
    expect(screen.queryByRole('link', { name: 'Xem lịch vừa đặt' })).toBeNull()
  })

  it('"Đã nạp vào ví" thiếu tutorId ⇒ "Đặt lại" về trang tìm gia sư', async () => {
    mockPayment([
      payment({
        status: 'Succeeded',
        outcome: 'CreditedToWallet',
        bookingStatus: 'Expired',
        tutorId: null,
      }),
    ])
    renderRoute('/payments/result?txnRef=TP2611070001')
    expect(await screen.findByRole('link', { name: 'Đặt lại' })).toHaveAttribute(
      'href',
      '/tim-gia-su',
    )
  })

  it('Succeeded với outcome=BookingPaid ⇒ vẫn là thanh toán thành công', async () => {
    mockPayment([
      payment({ status: 'Succeeded', outcome: 'BookingPaid', bookingStatus: 'Pending' }),
    ])
    renderRoute('/payments/result?txnRef=TP2611070001')
    expect(
      await screen.findByRole('heading', { name: 'Thanh toán thành công' }),
    ).toBeInTheDocument()
  })

  it('URL nói success nhưng API Failed (huỷ giao dịch) ⇒ thất bại + thử lại', async () => {
    mockPayment([payment({ status: 'Failed', responseCode: '24' })])
    renderRoute('/payments/result?txnRef=TP2611070001&status=success')
    expect(
      await screen.findByRole('heading', { name: 'Thanh toán chưa thành công' }),
    ).toBeInTheDocument()
    expect(screen.getByText(/Bạn đã huỷ giao dịch/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Thử thanh toán lại' })).toHaveAttribute(
      'href',
      `/bookings/${BOOKING_ID}/thanh-toan`,
    )
  })

  it('quá thời gian chờ mà vẫn Pending ⇒ "Chưa nhận được kết quả"', async () => {
    mockPayment([payment()])
    renderRoute('/payments/result?txnRef=TP2611070001&status=success')
    expect(
      await screen.findByRole('heading', { name: 'Chưa nhận được kết quả' }, { timeout: 8000 }),
    ).toBeInTheDocument()
    expect(screen.getByText(/xem lại trong Lịch học/)).toBeInTheDocument()
  })

  it('giao dịch hết hạn ⇒ thông báo hết hạn', async () => {
    mockPayment([payment({ expiresAt: new Date(Date.now() - 1000).toISOString() })])
    renderRoute('/payments/result?txnRef=TP2611070001')
    expect(await screen.findByRole('heading', { name: 'Giao dịch đã hết hạn' })).toBeInTheDocument()
  })

  it('thiếu txnRef ⇒ hướng dẫn xem Lịch học', async () => {
    renderRoute('/payments/result?status=success')
    expect(
      await screen.findByRole('heading', { name: 'Không có thông tin giao dịch' }),
    ).toBeInTheDocument()
  })
})
