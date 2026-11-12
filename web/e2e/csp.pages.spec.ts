import type { Page } from '@playwright/test'

import {
  accounts,
  API_URL,
  apiLogin,
  bookFirstFreeSlotAndPay,
  cancelOpenBookings,
  expect,
  signIn,
  test as base,
} from './fixtures.ts'

/**
 * CSP + header Cloudflare Pages (GĐ8 Task 6) trên BẢN BUILD phục vụ bởi `scripts/pages-preview.mjs`
 * (áp đúng `dist/_headers`). Mỗi test thu mọi vi phạm CSP (sự kiện `securitypolicyviolation` ở mọi
 * trang, kể cả sau điều hướng) và dòng console "Content Security Policy"; kỳ vọng rỗng.
 */
const test = base.extend<{ csp: string[] }>({
  csp: async ({ page }, provide) => {
    const violations: string[] = []
    await page.exposeFunction('__reportCsp', (v: string) => violations.push(v))
    // Chuỗi (không phải hàm) vì tsconfig của e2e không có lib DOM.
    await page.addInitScript({
      content:
        "document.addEventListener('securitypolicyviolation', (e) => " +
        'window.__reportCsp(location.pathname + ": " + e.effectiveDirective + " " + e.blockedURI))',
    })
    page.on('console', (msg) => {
      if (/Content Security Policy/i.test(msg.text())) violations.push(msg.text())
    })
    await provide(violations)
  },
})

const API_ORIGIN = new URL(API_URL).origin
const WS_ORIGIN = API_ORIGIN.replace(/^http/, 'ws')
const SESSION_ID = '0e8f3a1c-5b7d-4c2e-9a6f-1d2b3c4d5e6f'

async function ask(scope: Page | ReturnType<Page['locator']>, question: string) {
  const input = scope.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })
  await input.fill(question)
  await input.press('Enter')
  await expect(
    scope
      .locator('section')
      .filter({ hasText: question })
      .getByText(/câu trả lời mẫu từ trợ giảng giả lập/),
  ).toBeVisible({
    timeout: 30_000,
  })
}

test('header của Pages được áp: CSP đúng origin API, deep link SPA, cache assets', async ({
  page,
  csp,
}) => {
  const res = await page.goto('/tro-giang')
  expect(res?.status()).toBe(200)
  const headers = res!.headers()
  const policy = headers['content-security-policy'] ?? ''
  expect(policy).toContain(`connect-src 'self' ${API_ORIGIN} ${WS_ORIGIN}`)
  expect(policy).toContain("script-src 'self';")
  expect(policy).toContain("frame-ancestors 'none'")
  expect(headers['x-content-type-options']).toBe('nosniff')
  expect(headers['referrer-policy']).toBe('strict-origin-when-cross-origin')
  expect(headers['permissions-policy']).toContain('camera=(self)')

  const script = await page.locator('script[type="module"][src^="/assets/"]').getAttribute('src')
  const asset = await page.request.get(script!)
  expect(asset.headers()['cache-control']).toBe('public, max-age=31536000, immutable')
  expect(asset.headers()['content-type']).toContain('javascript')
  expect(csp).toEqual([])
})

test('trang công khai không vi phạm CSP', async ({ page, csp }) => {
  for (const path of ['/', '/tim-gia-su', '/dang-nhap']) {
    await page.goto(path)
    await expect(page.getByRole('heading', { level: 1 }).first()).toBeVisible()
    await page.waitForLoadState('networkidle')
  }
  await page.getByRole('link', { name: 'Tìm gia sư' }).first().click()
  await page.getByRole('link', { name: 'Nguyễn Thị Lan' }).click()
  await expect(page.getByRole('heading', { level: 1, name: 'Nguyễn Thị Lan' })).toBeVisible()
  await page.waitForLoadState('networkidle')
  expect(csp).toEqual([])
})

test('trợ giảng: SSE tới API + WebSocket SignalR không bị CSP chặn', async ({ page, csp }) => {
  const sockets: string[] = []
  page.on('websocket', (ws) => sockets.push(ws.url()))
  await signIn(page, accounts.studentChat)
  await page.goto('/tro-giang/moi')
  await ask(page, `Giải thích giúp mình đạo hàm (${Date.now()})`)
  await expect(page.getByRole('button', { name: 'Gửi' })).toBeVisible({ timeout: 30_000 })
  // Hub thông báo nối khi đã đăng nhập ⇒ có WebSocket tới API.
  await expect.poll(() => sockets.some((u) => u.startsWith(`${WS_ORIGIN}/hubs/`))).toBe(true)
  expect(csp).toEqual([])
})

test('phòng học + ngăn trợ giảng không vi phạm CSP', async ({ page, csp }) => {
  const session = await apiLogin(page.request, accounts.studentChat)
  await page.addInitScript((rt) => {
    if (!localStorage.getItem('tp.rt')) localStorage.setItem('tp.rt', rt)
  }, session.refreshToken)
  const list = await page.request.get(`${API_URL}/api/bookings`, {
    headers: { Authorization: `Bearer ${session.accessToken}` },
    params: { as: 'student', page: 1, pageSize: 1 },
  })
  const bookingId = ((await list.json()) as { items: { id: string }[] }).items[0]!.id
  const now = Date.now()
  // Seed không có buổi đang mở cửa sổ vào lớp ⇒ giả lập thông tin phòng (xem classroom-assistant.spec).
  await page.route(`**/api/classroom/sessions/${SESSION_ID}`, (route) =>
    route.fulfill({
      json: {
        sessionId: SESSION_ID,
        bookingId,
        subjectName: 'Toán',
        startsAt: new Date(now - 5 * 60_000).toISOString(),
        endsAt: new Date(now + 85 * 60_000).toISOString(),
        myRole: 'Student',
        counterpart: { id: '00000000-0000-4000-8000-000000000001', fullName: 'Nguyễn Thị Lan' },
        iceServers: [{ urls: ['stun:stun.l.google.com:19302'] }],
        fallbackMeetingUrl: null,
        canJoinFrom: new Date(now - 20 * 60_000).toISOString(),
        canJoinUntil: new Date(now + 115 * 60_000).toISOString(),
        canJoinNow: true,
      },
    }),
  )
  await page.route('**/hubs/classroom**', (route) => route.abort())
  await page.goto(`/phong-hoc/${SESSION_ID}`)
  await page.getByRole('button', { name: 'Vào lớp' }).click()
  await page.getByRole('button', { name: 'Mở trợ giảng của buổi này' }).click()
  const panel = page.getByRole('complementary', { name: 'Trợ giảng · Buổi này' })
  await ask(panel, `Hỏi nhanh trong lớp (${Date.now()})`)
  expect(csp).toEqual([])
})

test('đặt lịch + thanh toán VNPay giả lập không vi phạm CSP', async ({ page, csp }) => {
  await cancelOpenBookings(page.request, accounts.studentBook)
  await signIn(page, accounts.studentBook)
  await page.goto('/tim-gia-su')
  await page.getByRole('link', { name: 'Nguyễn Thị Lan' }).click()
  await page.getByRole('link', { name: 'Đặt lịch học' }).first().click()
  await expect(page).toHaveURL(/\/dat-lich\//)
  await bookFirstFreeSlotAndPay(page)
  expect(csp).toEqual([])
})
