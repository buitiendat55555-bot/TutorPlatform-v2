import AxeBuilder from '@axe-core/playwright'
import type { Page } from '@playwright/test'

import { accounts, expect, signIn, test } from './fixtures.ts'

/**
 * Khói + trợ năng: mỗi trang chính tải được, có tiêu đề cấp 1, không lỗi console và axe không báo vi
 * phạm mức `serious`/`critical` (WCAG 2.1 A/AA), ở cả giao diện sáng và tối.
 */
async function expectAccessible(page: Page) {
  const results = await new AxeBuilder({ page })
    .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa'])
    // Toast của sonner nằm ngoài landmark có chủ đích (vùng live toàn trang).
    .exclude('[data-sonner-toaster]')
    // iframe video giới thiệu (YouTube/Vimeo) là nội dung bên thứ ba, không kiểm được.
    .exclude('iframe')
    .analyze()
  const blocking = results.violations
    .filter((v) => v.impact === 'serious' || v.impact === 'critical')
    .map((v) => ({
      id: v.id,
      impact: v.impact,
      nodes: v.nodes.slice(0, 5).map((n) => `${n.target.join(' ')} — ${n.failureSummary ?? ''}`),
    }))
  expect(blocking).toEqual([])
}

const publicPages = [
  { path: '/', heading: /./ },
  { path: '/tim-gia-su', heading: 'Tìm gia sư' },
  { path: '/dang-nhap', heading: /Đăng nhập/ },
  { path: '/dang-ky', heading: /./ },
  { path: '/blog', heading: 'Blog' },
  // Bài đã xuất bản trong seed demo.
  { path: '/blog/meo-hoc-online-hieu-qua', heading: /Năm mẹo/ },
]

const signedInPages: { email: string; path: string }[] = [
  { email: accounts.studentBook, path: '/hoc-vien/lich-hoc' },
  { email: accounts.studentBook, path: '/vi' },
  { email: accounts.studentBook, path: '/thong-bao' },
  { email: accounts.studentBook, path: '/tai-khoan' },
  { email: accounts.studentBook, path: '/thanh-tich' },
  { email: accounts.studentBook, path: '/bai-tap' },
  { email: accounts.studentBook, path: '/dau-tri' },
  { email: accounts.tutorMath, path: '/gia-su-cua-toi/ho-so' },
  { email: accounts.studentChat, path: '/tin-nhan' },
  { email: accounts.studentChat, path: '/tro-giang' },
  { email: accounts.studentChat, path: '/tro-giang/tai-lieu' },
  { email: accounts.studentChat, path: '/tro-giang/on-tap' },
  { email: accounts.studentChat, path: '/tro-giang/ke-hoach' },
  { email: accounts.studentChat, path: '/tim-gia-su/goi-y' },
  { email: accounts.tutorMath, path: '/gia-su-cua-toi' },
  { email: accounts.tutorMath, path: '/gia-su-cua-toi/lich-day' },
  { email: accounts.tutorMath, path: '/gia-su-cua-toi/lich-ranh' },
  { email: accounts.admin, path: '/quan-tri' },
  { email: accounts.admin, path: '/quan-tri/gia-su' },
  { email: accounts.admin, path: '/quan-tri/tro-giang' },
  { email: accounts.admin, path: '/quan-tri/nguoi-dung' },
  { email: accounts.admin, path: '/quan-tri/thanh-toan' },
  { email: accounts.admin, path: '/quan-tri/khieu-nai' },
  { email: accounts.admin, path: '/quan-tri/rut-tien' },
  { email: accounts.admin, path: '/quan-tri/tai-chinh' },
  { email: accounts.admin, path: '/quan-tri/ma-giam-gia' },
  { email: accounts.admin, path: '/quan-tri/dau-tri' },
  { email: accounts.admin, path: '/quan-tri/blog' },
  { email: accounts.tutorMath, path: '/vi/rut-tien' },
  { email: accounts.tutorMath, path: '/thanh-tich' },
  { email: accounts.tutorMath, path: '/gia-su-cua-toi/bai-tap' },
]

for (const scheme of ['light', 'dark'] as const) {
  test.describe(`giao diện ${scheme === 'light' ? 'sáng' : 'tối'}`, () => {
    test.use({ colorScheme: scheme })

    for (const { path, heading } of publicPages) {
      test(`công khai ${path}`, async ({ page, consoleErrors }) => {
        await page.goto(path)
        await expect(page.getByRole('heading', { level: 1, name: heading }).first()).toBeVisible()
        await page.waitForLoadState('networkidle')
        await expectAccessible(page)
        expect(consoleErrors).toEqual([])
      })
    }

    test('hồ sơ gia sư', async ({ page, consoleErrors }) => {
      await page.goto('/tim-gia-su')
      await page.getByRole('link', { name: 'Nguyễn Thị Lan' }).click()
      await expect(page.getByRole('heading', { level: 1, name: 'Nguyễn Thị Lan' })).toBeVisible()
      await page.waitForLoadState('networkidle')
      await expectAccessible(page)
      expect(consoleErrors).toEqual([])
    })

    for (const { email, path } of signedInPages) {
      test(`${email.split('@')[0]} ${path}`, async ({ page, consoleErrors }) => {
        await signIn(page, email)
        await page.goto(path)
        await expect(page.getByRole('heading', { level: 1 }).first()).toBeVisible()
        await page.waitForLoadState('networkidle')
        await expectAccessible(page)
        expect(consoleErrors).toEqual([])
      })
    }
  })
}
