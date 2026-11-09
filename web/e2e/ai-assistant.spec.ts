import type { Page } from '@playwright/test'

import { accounts, expect, signIn, test } from './fixtures.ts'

/**
 * Trợ giảng AI (GĐ7) trên backend thật với `AI__Provider=Fake` (không cần Ollama): tải tài liệu ⇒
 * worker xử lý ⇒ Sẵn sàng; hỏi có tài liệu ⇒ chữ stream + trích dẫn [1] mở được đoạn; dừng giữa
 * chừng; tạo quiz, làm và nộp bài.
 */
const STUDENT = accounts.studentChat
const SEND_URL = /\/api\/ai\/conversations\/[^/]+\/messages$/

/**
 * Provider Fake trả lời gần như tức thì: giữ yêu cầu gửi câu hỏi lại `ms` mili-giây để thấy được
 * trạng thái đang chờ (nút Dừng). Request bị huỷ trong lúc giữ ⇒ bỏ qua.
 */
async function holdAsk(page: Page, ms: number) {
  await page.route(SEND_URL, async (route) => {
    if (route.request().method() !== 'POST') return route.fallback()
    await new Promise((r) => setTimeout(r, ms))
    await route.continue().catch(() => {})
  })
}

test('tải tài liệu, hỏi có trích dẫn và mở đoạn nguồn', async ({ page, consoleErrors }) => {
  test.setTimeout(120_000)
  await signIn(page, STUDENT)
  const stamp = Date.now()
  const title = `e2e-dao-ham-${stamp}.md`

  await page.goto('/tro-giang/tai-lieu')
  await expect(page.getByRole('heading', { level: 1, name: 'Tài liệu học' })).toBeVisible()
  await page.getByRole('button', { name: 'Tải tài liệu lên' }).first().click()
  const dialog = page.getByRole('dialog', { name: 'Tải tài liệu lên' })
  await dialog.locator('input[type="file"]').setInputFiles({
    name: title,
    mimeType: 'text/markdown',
    buffer: Buffer.from(
      `# Đạo hàm cơ bản ${stamp}\n\nĐạo hàm của hàm số f tại điểm x là giới hạn của tỉ số ` +
        'f(x+h) trừ f(x) chia h khi h dần tới 0. Đạo hàm của x bình phương bằng 2x. ' +
        'Quy tắc lũy thừa: đạo hàm của x mũ n bằng n nhân x mũ n trừ 1.\n',
    ),
  })
  await dialog.getByRole('button', { name: 'Tải lên' }).click()
  await expect(dialog).toBeHidden()

  const row = page
    .getByRole('list', { name: 'Danh sách tài liệu' })
    .getByRole('listitem')
    .filter({ hasText: title })
  await expect(row).toBeVisible()
  // Worker nền chạy mỗi 5 s; trang tự thăm dò khi còn tài liệu đang xử lý.
  await expect(row.getByText('Sẵn sàng', { exact: true })).toBeVisible({ timeout: 60_000 })

  await page.goto('/tro-giang/moi')
  await page.getByRole('button', { name: /Tài liệu dùng làm nguồn/ }).click()
  await page.getByRole('checkbox', { name: title }).check()
  await page.keyboard.press('Escape')

  await holdAsk(page, 1500)
  const input = page.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })
  await input.fill('Đạo hàm của x bình phương bằng bao nhiêu theo quy tắc lũy thừa?')
  await input.press('Enter')

  await page.waitForURL(/\/tro-giang\/[0-9a-f-]{36}$/)
  // Đang viết: chỉ một nút chính là Dừng.
  await expect(page.getByRole('button', { name: 'Dừng' })).toBeVisible()
  await expect(page.getByText(/câu trả lời mẫu từ trợ giảng giả lập/)).toBeVisible()
  await expect(page.getByRole('button', { name: 'Gửi' })).toBeVisible({ timeout: 30_000 })

  const chip = page.getByRole('button', { name: `Mở nguồn 1: ${title}` }).first()
  await expect(chip).toBeVisible()
  await chip.click()
  const panel = page.getByRole('complementary', { name: 'Nguồn trích dẫn' })
  await expect(panel.getByText(/giới hạn của tỉ số/)).toBeVisible()
  expect(consoleErrors).toEqual([])
})

test('dừng khi đang chờ trả lời ⇒ huỷ request, ô nhập mở lại', async ({ page, consoleErrors }) => {
  await signIn(page, STUDENT)
  await holdAsk(page, 10_000)
  await page.goto('/tro-giang/moi')
  const input = page.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })
  await input.fill('Giải thích giúp mình định nghĩa đạo hàm.')
  await input.press('Enter')
  await expect(page.getByText('Đang soạn câu trả lời…')).toBeVisible()
  await page.getByRole('button', { name: 'Dừng' }).click()
  await expect(page.getByText('Đã dừng.')).toBeVisible()
  await expect(page.getByRole('button', { name: 'Gửi' })).toBeVisible()
  expect(consoleErrors).toEqual([])
})

test('tạo quiz theo chủ đề, làm và nộp bài', async ({ page, consoleErrors }) => {
  await signIn(page, STUDENT)
  await page.goto('/tro-giang/on-tap')
  await expect(page.getByRole('heading', { level: 1, name: 'Ôn tập' })).toBeVisible()
  await page.getByRole('button', { name: 'Tạo quiz' }).first().click()
  const dialog = page.getByRole('dialog', { name: 'Tạo quiz' })
  await dialog.getByLabel('Chủ đề (tuỳ chọn)').fill('Quy tắc tính đạo hàm')
  await dialog.getByRole('button', { name: 'Tạo', exact: true }).click()

  await page.waitForURL(/\/tro-giang\/on-tap\/[0-9a-f-]{36}$/, { timeout: 60_000 })
  const progress = page.getByText(/^Câu \d+\/(\d+)$/)
  await expect(progress).toBeVisible()
  const total = Number(/\/(\d+)$/.exec((await progress.textContent()) ?? '')![1])
  for (let i = 0; i < total; i++) {
    await page
      .getByRole('radiogroup', { name: /^Các lựa chọn cho câu/ })
      .getByRole('radio')
      .first()
      .click()
    if (i < total - 1) await page.getByRole('button', { name: 'Câu tiếp' }).click()
  }
  await page.getByRole('button', { name: 'Nộp bài' }).click()
  await expect(page.getByText(new RegExp(`^\\d+/${total} câu đúng$`))).toBeVisible()
  await expect(page.getByText(/^Đáp án đúng:/).first()).toBeVisible()
  // Mọi câu đều đã chọn ⇒ không câu nào bị tính bỏ trống.
  await expect(page.getByText('Bỏ trống')).toHaveCount(0)
  expect(consoleErrors).toEqual([])
})
