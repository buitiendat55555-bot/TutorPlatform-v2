import {
  accounts,
  bookFirstFreeSlotAndPay,
  cancelOpenBookings,
  expect,
  passwordFor,
  test,
} from './fixtures.ts'

/**
 * Tiêu chí GĐ5 (ROADMAP): khách tìm gia sư Toán → mở hồ sơ → đặt lịch → đăng nhập học viên →
 * chọn khung trống tuần sau → giữ chỗ → VNPay (giả lập) → `/payments/result` thành công →
 * Lịch học có lịch "Chờ xác nhận" → ví hiện tiền "Đang giữ".
 */
test.beforeEach(async ({ request }) => {
  await cancelOpenBookings(request, accounts.studentBook)
})

test('tìm → đặt → thanh toán VNPay giả lập', async ({ page, consoleErrors }) => {
  // Khách tìm gia sư, lọc môn Toán.
  await page.goto('/tim-gia-su')
  await expect(page.getByRole('heading', { name: 'Tìm gia sư', level: 1 })).toBeVisible()
  await page.getByLabel('Môn học').first().selectOption({ label: 'Toán' })
  await expect(page).toHaveURL(/mon=/)
  const results = page.getByRole('list', { name: 'Kết quả tìm kiếm' })
  const lan = results.getByRole('link', { name: 'Nguyễn Thị Lan' })
  await expect(lan).toBeVisible()
  await expect(results.getByRole('link', { name: 'Trần Minh Quân' })).toHaveCount(0)

  // Hồ sơ → "Đặt lịch học" ⇒ chưa đăng nhập nên về trang đăng nhập kèm `next`.
  await lan.click()
  await expect(page.getByRole('heading', { name: 'Nguyễn Thị Lan', level: 1 })).toBeVisible()
  await page.getByRole('link', { name: 'Đặt lịch học' }).first().click()
  await expect(page).toHaveURL(/\/dang-nhap\?next=/)

  await page.getByLabel('Email').fill(accounts.studentBook)
  await page.getByLabel('Mật khẩu', { exact: true }).fill(passwordFor(accounts.studentBook))
  await page.getByRole('button', { name: 'Đăng nhập' }).click()
  await expect(page).toHaveURL(/\/dat-lich\//)

  const bookingId = await bookFirstFreeSlotAndPay(page)

  // Lịch học: tab "Chờ xác nhận" có lịch vừa trả.
  await page.getByRole('link', { name: 'Xem lịch học' }).click()
  await expect(page).toHaveURL(/\/hoc-vien\/lich-hoc/)
  await page.getByRole('tab', { name: 'Chờ xác nhận' }).click()
  await expect(page.locator(`a[href="/bookings/${bookingId}"]`).first()).toBeVisible()

  // Ví: số tiền đang giữ (escrow) khác 0.
  await page.goto('/vi')
  const escrow = page.getByText('Đang giữ (escrow)').locator('..')
  await expect(escrow).toBeVisible()
  await expect(escrow.locator('dd')).toHaveText(/\d/)
  await expect(escrow.locator('dd')).not.toHaveText(/^0\s*₫$/)

  expect(consoleErrors).toEqual([])
})
