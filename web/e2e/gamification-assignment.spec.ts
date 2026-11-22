import {
  accounts,
  bookFirstFreeSlotAndPay,
  cancelOpenBookings,
  expect,
  signIn,
  test,
} from './fixtures.ts'

/**
 * Học viên đặt + trả một lịch với gia sư Toán ⇒ gia sư giao bài tập từ trang chi tiết lịch ⇒ học
 * viên nộp bài (không cần AI) ⇒ trang /thanh-tich hiển thị cấp độ. Dùng học viên studentBook như
 * search-book-pay (cùng dọn lịch chờ ở beforeEach).
 */
test.beforeEach(async ({ request }) => {
  await cancelOpenBookings(request, accounts.studentBook)
})

test('gia sư giao bài tập, học viên nộp bài và xem thành tích', async ({ browser }) => {
  const studentContext = await browser.newContext()
  const tutorContext = await browser.newContext()
  try {
    const student = await studentContext.newPage()
    await signIn(student, accounts.studentBook)
    await student.goto('/tim-gia-su')
    await student.getByRole('link', { name: 'Nguyễn Thị Lan' }).click()
    await student.getByRole('link', { name: 'Đặt lịch học' }).first().click()
    await expect(student).toHaveURL(/\/dat-lich\//)
    const bookingId = await bookFirstFreeSlotAndPay(student)

    // Gia sư giao bài từ chi tiết lịch.
    const tutor = await tutorContext.newPage()
    await signIn(tutor, accounts.tutorMath)
    await tutor.goto(`/bookings/${bookingId}`)
    await tutor.getByRole('button', { name: 'Giao bài tập' }).click()
    const dialog = tutor.getByRole('dialog', { name: 'Giao bài tập' })
    const title = `Bài E2E ${Date.now()}`
    await dialog.getByLabel('Tên bài').fill(title)
    await dialog.getByLabel('Đề bài và yêu cầu').fill('Giải phương trình x^2 - 5x + 6 = 0.')
    await dialog.getByRole('button', { name: 'Giao bài' }).click()
    await expect(tutor.getByRole('heading', { name: title, level: 1 })).toBeVisible()

    // Học viên nộp bài.
    await student.goto('/bai-tap')
    await student
      .getByRole('link', { name: new RegExp(title) })
      .first()
      .click()
    await expect(student.getByRole('heading', { name: title, level: 1 })).toBeVisible()
    await student
      .getByLabel('Bài làm của bạn')
      .fill('Phân tích thành (x-2)(x-3)=0 nên x=2 hoặc x=3.')
    await student.getByRole('button', { name: 'Nộp bài' }).click()
    await expect(student.getByText('Đã nộp bài.').first()).toBeVisible()

    // Thành tích: hiển thị cấp độ.
    await student.goto('/thanh-tich')
    await expect(student.getByRole('heading', { name: 'Thành tích', level: 1 })).toBeVisible()
    await expect(student.getByText(/^Cấp \d+$/).first()).toBeVisible()
  } finally {
    await studentContext.close()
    await tutorContext.close()
  }
})
