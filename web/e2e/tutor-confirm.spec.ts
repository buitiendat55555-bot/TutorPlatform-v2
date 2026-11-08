import {
  accounts,
  bookFirstFreeSlotAndPay,
  cancelOpenBookings,
  expect,
  signIn,
  test,
} from './fixtures.ts'

/**
 * Học viên trả tiền một lịch ⇒ gia sư (context riêng) xác nhận trên "Lịch dạy" ⇒ học viên đang mở
 * trang nhận thông báo realtime qua SignalR, không cần tải lại.
 */
test.beforeEach(async ({ request }) => {
  await cancelOpenBookings(request, accounts.studentConfirm)
})

test('gia sư xác nhận lịch, học viên nhận thông báo realtime', async ({ browser }) => {
  const studentContext = await browser.newContext()
  const tutorContext = await browser.newContext()
  try {
    const student = await studentContext.newPage()
    const studentSession = await signIn(student, accounts.studentConfirm)

    await student.goto('/tim-gia-su')
    await student.getByRole('link', { name: 'Trần Minh Quân' }).click()
    await student.getByRole('link', { name: 'Đặt lịch học' }).first().click()
    await expect(student).toHaveURL(/\/dat-lich\//)
    const bookingId = await bookFirstFreeSlotAndPay(student)

    await student.goto('/hoc-vien/lich-hoc')
    await expect(student.getByRole('heading', { name: 'Lịch học', level: 1 })).toBeVisible()

    const tutor = await tutorContext.newPage()
    await signIn(tutor, accounts.tutorIelts)
    await tutor.goto('/gia-su-cua-toi/lich-day')
    await tutor.getByRole('tab', { name: 'Chờ xác nhận' }).click()
    const confirm = tutor.getByRole('button', {
      name: `Xác nhận lịch của ${studentSession.user.fullName}`,
    })
    await expect(confirm).toHaveCount(1)
    await confirm.click()
    await expect(tutor.getByText(/^Đã xác nhận lịch./)).toBeVisible()

    // Thông báo realtime (toast) phía học viên.
    await expect(student.getByText('Gia sư đã xác nhận lịch học').first()).toBeVisible({
      timeout: 15_000,
    })
    await expect(student.locator(`a[href="/bookings/${bookingId}"]`).first()).toBeVisible()
  } finally {
    await studentContext.close()
    await tutorContext.close()
  }
})
