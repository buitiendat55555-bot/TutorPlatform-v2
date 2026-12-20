// Đợt 21 — đăng nhập web quản trị NGOÀI lúc quay, lưu phiên (storageState) cho thiết bị W của bộ đạo diễn.
// Không quay, không in mật khẩu. Mật khẩu chỉ đi qua biến môi trường do subshell đọc demo-local.env:
//
//   ( set -a; . C:/DoAn/keys/demo-local.env; ADMIN_STATE=<scratch>/admin-state.json node tools/video/admin-login.mjs )
//
// Tệp phiên có refresh token: để ở thư mục tạm (scratchpad), xoá sau khi quay.
import { createRequire } from 'node:module'
import { dirname, join } from 'node:path'
import { fileURLToPath } from 'node:url'

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..')
const { chromium } = createRequire(join(root, 'web', 'package.json'))('playwright')
const WEB = process.env.VIDEO_WEB ?? 'http://localhost:5174'
const pass = process.env.APP_ADMIN_PASSWORD
const stateFile = process.env.ADMIN_STATE
if (!pass || !stateFile) throw new Error('thiếu APP_ADMIN_PASSWORD hoặc ADMIN_STATE')

const browser = await chromium.launch()
const ctx = await browser.newContext({ viewport: { width: 1600, height: 900 }, locale: 'vi-VN' })
// Image web demo có thể được build trỏ API :5080 (stack dev); chuyển sang API demo :5081.
await ctx.route(/^http:\/\/localhost:5080\//, async (route) => {
  const res = await route.fetch({ url: route.request().url().replace('localhost:5080', 'localhost:5081') })
  await route.fulfill({ response: res })
})
const page = await ctx.newPage()
await page.goto(`${WEB}/dang-nhap`, { waitUntil: 'networkidle' })
await page.locator('input[type=email], input[name=email]').first().fill(process.env.ADMIN_EMAIL ?? 'admin@tutorplatform.local')
await page.locator('input[type=password]').first().fill(pass)
await page.locator('button[type=submit]').first().click()
await page.waitForURL((u) => !u.pathname.startsWith('/dang-nhap'), { timeout: 30_000 }).catch(async (e) => {
  const msg = await page.locator('[role=alert], .text-danger').allInnerTexts().catch(() => [])
  throw new Error(`đăng nhập không chuyển trang; thông báo: ${msg.join(' | ')}`)
})
await page.goto(`${WEB}/quan-tri`, { waitUntil: 'networkidle' })
console.log('đã đăng nhập, trang:', new URL(page.url()).pathname)
await ctx.storageState({ path: stateFile })
await browser.close()
