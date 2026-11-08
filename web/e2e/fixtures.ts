import { expect, test as base, type APIRequestContext, type Page } from '@playwright/test'

/** Hạ tầng dùng chung cho E2E: tài khoản seed, đăng nhập qua API, dọn lịch chờ, luồng đặt + trả. */

export const API_URL = process.env.E2E_API_URL ?? 'http://localhost:5180'

const DEMO = 'demo.tutorplatform.local'
export const accounts = {
  /** Mỗi spec dùng một học viên riêng ⇒ không đụng giới hạn lịch chờ của nhau. */
  studentBook: `minhanh.nguyen@${DEMO}`,
  studentConfirm: `giabao.tran@${DEMO}`,
  studentChat: `khanhlinh.le@${DEMO}`,
  tutorMath: `lan.nguyen@${DEMO}`,
  tutorIelts: `quan.tran@${DEMO}`,
  tutorPhysics: `phuc.le@${DEMO}`,
  admin: 'admin@tutorplatform.local',
} as const

export function passwordFor(email: string): string {
  const name = email === accounts.admin ? 'E2E_ADMIN_PASSWORD' : 'E2E_DEMO_PASSWORD'
  const value = process.env[name]
  if (!value) throw new Error(`Thiếu biến môi trường ${name}`)
  return value
}

export interface Session {
  accessToken: string
  refreshToken: string
  user: { id: string; email: string; fullName: string; roles: string[] }
}

/** Đăng nhập thẳng qua API (nhanh, không phụ thuộc form). */
export async function apiLogin(request: APIRequestContext, email: string): Promise<Session> {
  const res = await request.post(`${API_URL}/api/auth/login`, {
    data: { email, password: passwordFor(email) },
  })
  expect(res.ok(), `Đăng nhập ${email}: HTTP ${res.status()}`).toBeTruthy()
  return (await res.json()) as Session
}

/**
 * Nạp phiên vào trang: ghi refresh token vào `localStorage['tp.rt']` TRƯỚC khi app chạy (app tự
 * refresh khi khởi động, đúng như người dùng quay lại). Chỉ ghi khi chưa có ⇒ token đã xoay vòng
 * ở các lần tải sau không bị ghi đè bằng token cũ.
 */
export async function signIn(page: Page, email: string): Promise<Session> {
  const session = await apiLogin(page.request, email)
  await page.addInitScript((rt) => {
    if (!localStorage.getItem('tp.rt')) localStorage.setItem('tp.rt', rt)
  }, session.refreshToken)
  return session
}

interface BookingSummary {
  id: string
  status: string
}

/**
 * Dữ liệu E2E còn sống giữa các lần chạy (CSDL cục bộ không xoá): huỷ lịch chờ / chờ thanh toán còn
 * sót của học viên để không vướng giới hạn "1 lịch chờ với mỗi gia sư".
 */
export async function cancelOpenBookings(request: APIRequestContext, email: string) {
  const { accessToken } = await apiLogin(request, email)
  const headers = { Authorization: `Bearer ${accessToken}` }
  for (const status of ['Pending', 'AwaitingPayment']) {
    const res = await request.get(`${API_URL}/api/bookings`, {
      headers,
      params: { as: 'student', status, page: 1, pageSize: 50 },
    })
    expect(res.ok()).toBeTruthy()
    const { items } = (await res.json()) as { items: BookingSummary[] }
    for (const b of items) {
      const cancel = await request.post(`${API_URL}/api/bookings/${b.id}/cancel`, {
        headers,
        data: { reason: 'Dọn dữ liệu E2E' },
      })
      expect(cancel.ok(), `Huỷ lịch ${b.id}: HTTP ${cancel.status()}`).toBeTruthy()
    }
  }
}

/**
 * Từ trang hồ sơ gia sư đã mở: đặt một buổi đơn lẻ ở khung trống đầu tiên của TUẦN SAU (seed tính
 * ngày tương đối nên không hard-code ngày), giữ chỗ, trả qua cổng giả lập ⇒ dừng ở `/payments/result`.
 * Trả về id lịch đặt.
 */
export async function bookFirstFreeSlotAndPay(page: Page): Promise<string> {
  // Bước 1: môn + hình thức (chọn lựa chọn đầu nếu chưa có mặc định).
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible()
  for (const legend of ['Môn và cấp học', 'Hình thức học']) {
    const radio = page.getByRole('group', { name: legend }).getByRole('radio').first()
    await radio.click()
    await expect(radio).toBeChecked()
  }
  await page.getByRole('button', { name: 'Tiếp tục' }).click()

  // Bước 2: tuần sau, ô trống đầu tiên.
  await page.getByRole('button', { name: 'Tuần sau' }).first().click()
  const grid = page.getByRole('grid', { name: /Lịch trống trong tuần/ })
  const free = grid.getByRole('gridcell', { name: /, trống$/ }).first()
  await expect(free).toBeVisible()
  await free.click()
  // Thời lượng mặc định 90 phút ⇒ khối chọn phủ nhiều ô 30 phút.
  await expect(grid.getByRole('gridcell', { name: /, đã chọn$/ }).first()).toBeVisible()
  await page.getByRole('button', { name: 'Tiếp tục' }).click()

  // Bước 3: xem lại ⇒ giữ chỗ.
  await page.getByRole('button', { name: 'Giữ chỗ & thanh toán' }).click()
  await page.waitForURL(/\/bookings\/[^/]+\/thanh-toan/)
  const bookingId = /\/bookings\/([^/]+)\/thanh-toan/.exec(page.url())![1]!

  // Thanh toán VNPay (cổng giả lập trên API).
  await page.getByRole('radio', { name: /VNPay/ }).check()
  await page.getByRole('button', { name: /^Thanh toán / }).click()
  await page.waitForURL(`${API_URL}/api/payments/simulator**`)
  await page.getByRole('button', { name: 'Thanh toán thành công' }).click()

  await page.waitForURL(/\/payments\/result/)
  await expect(page.getByRole('heading', { name: 'Thanh toán thành công' })).toBeVisible({
    timeout: 20_000,
  })
  return bookingId
}

/** Thu lỗi console/trang để test khẳng định "console sạch". */
export const test = base.extend<{ consoleErrors: string[] }>({
  consoleErrors: async ({ page }, provide) => {
    const errors: string[] = []
    page.on('console', (msg) => {
      if (msg.type() === 'error') errors.push(msg.text())
    })
    page.on('pageerror', (err) => errors.push(err.message))
    await provide(errors)
  },
})

export { expect }
