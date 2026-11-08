import { accounts, expect, signIn, test } from './fixtures.ts'

/** Chat 1-1 hai phía: học viên gửi ⇒ gia sư (context riêng, đang mở hội thoại) thấy ngay qua SignalR. */
test('chat realtime giữa học viên và gia sư', async ({ browser }) => {
  const studentContext = await browser.newContext()
  const tutorContext = await browser.newContext()
  try {
    const student = await studentContext.newPage()
    const tutor = await tutorContext.newPage()
    const studentSession = await signIn(student, accounts.studentChat)
    const tutorSession = await signIn(tutor, accounts.tutorIelts)

    // Hội thoại seed Khánh Linh – thầy Quân.
    await tutor.goto('/tin-nhan')
    await tutor
      .getByRole('navigation', { name: 'Danh sách hội thoại' })
      .getByRole('link', { name: new RegExp(studentSession.user.fullName) })
      .click()
    const tutorLog = tutor.getByRole('log', {
      name: `Tin nhắn với ${studentSession.user.fullName}`,
    })
    await expect(tutorLog).toBeVisible()

    await student.goto('/tin-nhan')
    await student
      .getByRole('navigation', { name: 'Danh sách hội thoại' })
      .getByRole('link', { name: new RegExp(tutorSession.user.fullName) })
      .click()
    const text = `Chào thầy, em hỏi bài E2E ${Date.now()}`
    const input = student.getByRole('textbox', {
      name: `Tin nhắn cho ${tutorSession.user.fullName}`,
    })
    await input.fill(text)
    await input.press('Enter')
    await expect(student.getByText(text)).toBeVisible()

    await expect(tutorLog.getByText(text)).toBeVisible({ timeout: 15_000 })
  } finally {
    await studentContext.close()
    await tutorContext.close()
  }
})
