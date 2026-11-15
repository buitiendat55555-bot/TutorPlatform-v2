import { accounts, expect, signIn, test } from './fixtures.ts'

/** PNG 1×1 hợp lệ (magic bytes đúng) để backend nhận. */
const PNG_1PX = Buffer.from(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==',
  'base64',
)

/**
 * Ảnh đại diện thật: tải lên ⇒ `avatarUrl` mới, ảnh hiện qua client có token (blob) ở trang tài
 * khoản và menu; gỡ ⇒ quay về hình vẽ. Ảnh sai loại bị chặn ngay ở client.
 */
test('học viên đổi rồi gỡ ảnh đại diện ở /tai-khoan', async ({ page, consoleErrors }) => {
  await signIn(page, accounts.studentConfirm)
  await page.goto('/tai-khoan')
  await expect(page.getByRole('heading', { name: 'Tài khoản của tôi', level: 1 })).toBeVisible()

  // Dọn trạng thái từ lần chạy trước (CSDL E2E cục bộ không xoá).
  const remove = page.getByRole('button', { name: 'Gỡ ảnh' })
  const choose = page.getByRole('button', { name: /^(Chọn ảnh|Đổi ảnh)$/ })
  await expect(choose).toBeVisible()
  if (await remove.isVisible()) {
    await remove.click()
    await page.getByRole('alertdialog').getByRole('button', { name: 'Gỡ ảnh' }).click()
    await expect(page.getByRole('button', { name: 'Chọn ảnh' })).toBeVisible()
  }

  const input = page.locator('input[type="file"]')
  await input.setInputFiles({ name: 'a.gif', mimeType: 'image/gif', buffer: Buffer.from('GIF89a') })
  await expect(page.getByRole('alert')).toHaveText(/PNG, JPEG hoặc WebP/)

  await input.setInputFiles({ name: 'me.png', mimeType: 'image/png', buffer: PNG_1PX })
  await expect(page.getByText('Đã cập nhật ảnh đại diện.')).toBeVisible()
  const current = page.getByRole('img', { name: /^Ảnh đại diện hiện tại/ })
  await expect(current).toHaveJSProperty('tagName', 'IMG')
  await expect(current).toHaveAttribute('src', /^blob:/)

  await page.getByRole('button', { name: 'Gỡ ảnh' }).click()
  await page.getByRole('alertdialog').getByRole('button', { name: 'Gỡ ảnh' }).click()
  await expect(page.getByText('Đã gỡ ảnh đại diện.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Chọn ảnh' })).toBeVisible()
  expect(consoleErrors).toEqual([])
})
