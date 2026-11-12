import AxeBuilder from '@axe-core/playwright'
import type { Page, Route } from '@playwright/test'

import { accounts, API_URL, apiLogin, expect, test } from './fixtures.ts'

/**
 * Ngăn trợ giảng trong phòng học (GĐ8 Task 4) trên backend thật với `AI__Provider=Fake`.
 *
 * Seed không có buổi nào đang trong cửa sổ vào lớp (mở 15 phút trước giờ học) nên thông tin phòng
 * `GET /api/classroom/sessions/:id` được giả lập (gắn với một lịch đặt THẬT của học viên) và hub
 * phòng học bị chặn (bảng trắng/video không phải đối tượng của test này). Mọi lời gọi trợ giảng đi
 * tới API thật: tạo hội thoại riêng gắn `bookingId`, gửi câu hỏi qua SSE.
 */
const STUDENT = accounts.studentChat
const SESSION_ID = '0e8f3a1c-5b7d-4c2e-9a6f-1d2b3c4d5e6f'
const SEND_URL = /\/api\/ai\/conversations\/[^/]+\/messages$/
/** Lỗi console do chủ động chặn hub phòng học (không liên quan trợ giảng). */
const BLOCKED_HUB = /negotiat|\/hubs\/classroom|WebSocket|signalr|ERR_FAILED/i

async function firstBookingId(page: Page, accessToken: string): Promise<string> {
  const res = await page.request.get(`${API_URL}/api/bookings`, {
    headers: { Authorization: `Bearer ${accessToken}` },
    params: { as: 'student', page: 1, pageSize: 1 },
  })
  expect(res.ok()).toBeTruthy()
  const { items } = (await res.json()) as { items: { id: string }[] }
  expect(items.length, 'Học viên seed cần ít nhất một lịch đặt').toBeGreaterThan(0)
  return items[0]!.id
}

async function openRoom(page: Page) {
  const session = await apiLogin(page.request, STUDENT)
  await page.addInitScript((rt) => {
    if (!localStorage.getItem('tp.rt')) localStorage.setItem('tp.rt', rt)
  }, session.refreshToken)
  const bookingId = await firstBookingId(page, session.accessToken)
  const now = Date.now()
  await page.route(`**/api/classroom/sessions/${SESSION_ID}`, (route: Route) =>
    route.fulfill({
      json: {
        sessionId: SESSION_ID,
        bookingId,
        subjectName: 'Toán',
        startsAt: new Date(now - 5 * 60_000).toISOString(),
        endsAt: new Date(now + 85 * 60_000).toISOString(),
        myRole: 'Student',
        counterpart: { id: '00000000-0000-4000-8000-000000000001', fullName: 'Nguyễn Thị Lan' },
        iceServers: [],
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
  await expect(page.getByRole('button', { name: 'Mở trợ giảng của buổi này' })).toBeVisible()
  return { bookingId, accessToken: session.accessToken }
}

const relevant = (errors: string[]) => errors.filter((e) => !BLOCKED_HUB.test(e))

test('hỏi trợ giảng trong phòng học: hội thoại riêng gắn buổi, đóng ngăn ⇒ huỷ luồng', async ({
  page,
  consoleErrors,
}) => {
  const { bookingId, accessToken } = await openRoom(page)
  const opener = page.getByRole('button', { name: 'Mở trợ giảng của buổi này' })
  await opener.click()
  const panel = page.getByRole('complementary', { name: 'Trợ giảng · Buổi này' })
  await expect(panel).toBeVisible()
  await expect(panel.getByText(/Chỉ bạn thấy/)).toBeVisible()

  const input = panel.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })
  const question = `Đạo hàm của x bình phương là gì? (${Date.now()})`
  await input.fill(question)
  await input.press('Enter')
  // Lịch sử của buổi còn câu trả lời từ lần chạy trước ⇒ chỉ xét lượt vừa hỏi.
  const turn = panel.locator('section').filter({ hasText: question })
  await expect(turn.getByText(/câu trả lời mẫu từ trợ giảng giả lập/)).toBeVisible()
  await expect(panel.getByRole('button', { name: 'Gửi' })).toBeVisible({ timeout: 30_000 })

  // Hội thoại được tạo là của chính học viên và gắn đúng lịch đặt.
  const list = await page.request.get(`${API_URL}/api/ai/conversations`, {
    headers: { Authorization: `Bearer ${accessToken}` },
    params: { page: 1, pageSize: 50 },
  })
  const { items } = (await list.json()) as { items: { bookingId: string | null }[] }
  expect(items.some((c) => c.bookingId === bookingId)).toBe(true)

  // Câu hỏi đang chờ trả lời ⇒ đóng ngăn huỷ request.
  await page.route(SEND_URL, async (route) => {
    if (route.request().method() !== 'POST') return route.fallback()
    await new Promise((r) => setTimeout(r, 5_000))
    await route.continue().catch(() => {})
  })
  const failed = page.waitForEvent('requestfailed', (r) => SEND_URL.test(r.url()))
  await input.fill('Giải thích giúp mình quy tắc lũy thừa.')
  await input.press('Enter')
  await expect(panel.getByRole('button', { name: 'Dừng' })).toBeVisible()
  await panel.getByRole('button', { name: 'Đóng trợ giảng' }).click()
  await expect(panel).toBeHidden()
  await failed
  await expect(opener).toBeFocused()

  // Mở lại: lịch sử của buổi vẫn còn (dùng lại hội thoại cũ).
  await opener.click()
  await expect(panel.getByText(question)).toBeVisible()
  expect(relevant(consoleErrors)).toEqual([])
})

for (const scheme of ['light', 'dark'] as const) {
  test(`ngăn trợ giảng phòng học — axe (${scheme === 'light' ? 'sáng' : 'tối'}, 390px)`, async ({
    page,
    consoleErrors,
  }) => {
    await page.emulateMedia({ colorScheme: scheme })
    await page.setViewportSize({ width: 390, height: 844 })
    await openRoom(page)
    await page.getByRole('button', { name: 'Mở trợ giảng của buổi này' }).click()
    const sheet = page.getByRole('dialog', { name: 'Trợ giảng · Buổi này' })
    await expect(sheet).toBeVisible()
    await expect(sheet.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })).toBeFocused()
    await page.waitForLoadState('networkidle')
    const results = await new AxeBuilder({ page })
      .include('[role="dialog"]')
      .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
      .analyze()
    const blocking = results.violations
      .filter((v) => v.impact === 'serious' || v.impact === 'critical')
      .map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`)
    expect(blocking).toEqual([])
    await page.keyboard.press('Escape')
    await expect(sheet).toBeHidden()
    expect(relevant(consoleErrors)).toEqual([])
  })
}
