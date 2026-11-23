import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import { paged, setDesktop, signInAdmin } from '@/test/fixtures/admin'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import type { AdminQuestion } from './types'

const PAGE = '/quan-tri/dau-tri'
const originalMatchMedia = window.matchMedia

function q(over: Partial<AdminQuestion> = {}): AdminQuestion {
  return {
    id: 'q-1',
    subjectKey: 'toan',
    gradeLevelKey: null,
    text: 'Nghiệm của phương trình 2x + 6 = 14 là?',
    options: ['x = 3', 'x = 4', 'x = 5', 'x = 10'],
    correctIndex: 1,
    explanation: '2x = 8 nên x = 4.',
    isActive: true,
    createdAt: '2026-11-20T03:00:00Z',
    ...over,
  }
}

function mockApi(items: AdminQuestion[] = [q()], create?: () => Response) {
  const state = {
    lists: [] as URLSearchParams[],
    created: [] as Record<string, unknown>[],
    updated: [] as { id: string; body: Record<string, unknown> }[],
    deactivated: [] as string[],
  }
  server.use(
    http.get(apiUrl('/api/catalog/subjects'), () =>
      HttpResponse.json([
        { id: 's1', name: 'Toán', slug: 'toan' },
        { id: 's2', name: 'Tiếng Anh', slug: 'tieng-anh' },
      ]),
    ),
    http.get(apiUrl('/api/catalog/grade-levels'), () =>
      HttpResponse.json([{ id: 'g1', name: 'THPT', slug: 'thpt', sortOrder: 3 }]),
    ),
    http.get(apiUrl('/api/admin/quiz-battle/questions'), ({ request }) => {
      state.lists.push(new URL(request.url).searchParams)
      return HttpResponse.json(paged(items))
    }),
    http.post(apiUrl('/api/admin/quiz-battle/questions'), async ({ request }) => {
      const body = (await request.json()) as Record<string, unknown>
      state.created.push(body)
      return (
        create?.() ??
        HttpResponse.json(q({ ...body, id: 'q-new' } as Partial<AdminQuestion>), { status: 201 })
      )
    }),
    http.put(apiUrl('/api/admin/quiz-battle/questions/:id'), async ({ request, params }) => {
      const body = (await request.json()) as Record<string, unknown>
      state.updated.push({ id: String(params.id), body })
      return HttpResponse.json(q({ ...body, id: String(params.id) } as Partial<AdminQuestion>))
    }),
    http.post(apiUrl('/api/admin/quiz-battle/questions/:id/deactivate'), ({ params }) => {
      state.deactivated.push(String(params.id))
      return HttpResponse.json(q({ id: String(params.id), isActive: false }))
    }),
  )
  return state
}

beforeEach(() => {
  setDesktop(true)
})
afterEach(() => {
  window.matchMedia = originalMatchMedia
})

describe('Quản trị câu hỏi Đấu trí', () => {
  it('bảng: nội dung, môn, đáp án đúng, trạng thái', async () => {
    signInAdmin()
    mockApi([
      q(),
      q({
        id: 'q-2',
        text: 'Thủ đô của Pháp?',
        subjectKey: 'tieng-anh',
        isActive: false,
        options: ['Paris', 'Rome', 'Berlin', 'Madrid'],
        correctIndex: 0,
      }),
    ])
    renderRoute(PAGE)
    const table = await screen.findByRole('table', { name: 'Danh sách câu hỏi Đấu trí' })
    const row = (text: string) => within(within(table).getByText(text).closest('tr')!)
    expect(row('Nghiệm của phương trình 2x + 6 = 14 là?').getByText('B. x = 4')).toBeInTheDocument()
    expect(row('Nghiệm của phương trình 2x + 6 = 14 là?').getByText('Toán')).toBeInTheDocument()
    expect(
      row('Nghiệm của phương trình 2x + 6 = 14 là?').getByText('Đang dùng'),
    ).toBeInTheDocument()
    expect(row('Thủ đô của Pháp?').getByText('Ngừng dùng')).toBeInTheDocument()
    expect(row('Thủ đô của Pháp?').queryByRole('button', { name: /Ngừng dùng câu hỏi/ })).toBeNull()
  })

  it('lọc môn + trạng thái ⇒ query subjectKey/isActive, giữ trên URL', async () => {
    signInAdmin()
    const api = mockApi()
    const { router } = renderRoute(PAGE)
    await screen.findByRole('table')
    await userEvent.selectOptions(await screen.findByLabelText('Môn'), 'toan')
    await userEvent.selectOptions(screen.getByLabelText('Trạng thái'), 'inactive')
    await waitFor(() => expect(api.lists.at(-1)?.get('isActive')).toBe('false'))
    expect(api.lists.at(-1)?.get('subjectKey')).toBe('toan')
    expect(router.state.location.search).toBe('?mon=toan&trang-thai=ngung-dung')
  })

  it('thêm câu hỏi: kiểm đủ 4 đáp án khác nhau + đáp án đúng rồi mới gửi', async () => {
    signInAdmin()
    const api = mockApi([])
    renderRoute(PAGE)
    expect(await screen.findByText('Chưa có câu hỏi nào')).toBeInTheDocument()
    await userEvent.click(screen.getAllByRole('button', { name: 'Thêm câu hỏi' })[0]!)
    const dialog = await screen.findByRole('dialog', { name: 'Thêm câu hỏi' })
    const d = within(dialog)
    await userEvent.click(d.getByRole('button', { name: 'Thêm câu hỏi' }))
    expect(await d.findByText('Chọn môn cho câu hỏi.')).toBeInTheDocument()
    expect(d.getByText('Nhập nội dung câu hỏi.')).toBeInTheDocument()
    expect(d.getByText('Chọn đáp án đúng.')).toBeInTheDocument()
    expect(api.created).toHaveLength(0)

    await userEvent.selectOptions(await d.findByLabelText('Môn'), 'toan')
    await userEvent.type(d.getByLabelText('Nội dung câu hỏi'), '5 × 6 = ?')
    await userEvent.type(d.getByLabelText('Đáp án A'), '30')
    await userEvent.type(d.getByLabelText('Đáp án B'), '11')
    await userEvent.type(d.getByLabelText('Đáp án C'), '30')
    await userEvent.type(d.getByLabelText('Đáp án D'), '56')
    await userEvent.click(d.getByRole('radio', { name: 'Đáp án A là đáp án đúng' }))
    await userEvent.type(d.getByLabelText('Giải thích'), 'Năm lần sáu bằng ba mươi.')
    await userEvent.click(d.getByRole('button', { name: 'Thêm câu hỏi' }))
    expect(await d.findByText('Các đáp án phải khác nhau.')).toBeInTheDocument()
    expect(api.created).toHaveLength(0)

    await userEvent.clear(d.getByLabelText('Đáp án C'))
    await userEvent.type(d.getByLabelText('Đáp án C'), '35')
    await userEvent.click(d.getByRole('button', { name: 'Thêm câu hỏi' }))
    await waitFor(() => expect(api.created).toHaveLength(1))
    expect(api.created[0]).toEqual({
      subjectKey: 'toan',
      gradeLevelKey: null,
      text: '5 × 6 = ?',
      options: ['30', '11', '35', '56'],
      correctIndex: 0,
      explanation: 'Năm lần sáu bằng ba mươi.',
      isActive: true,
    })
    expect(await screen.findByText('Đã thêm câu hỏi.')).toBeInTheDocument()
  })

  it('câu trùng (409) ⇒ lỗi gắn vào ô nội dung', async () => {
    signInAdmin()
    mockApi([], () => problem(409, 'quiz_battle.question_duplicate'))
    renderRoute(PAGE)
    await screen.findByText('Chưa có câu hỏi nào')
    await userEvent.click(screen.getAllByRole('button', { name: 'Thêm câu hỏi' })[0]!)
    const d = within(await screen.findByRole('dialog'))
    await userEvent.selectOptions(await d.findByLabelText('Môn'), 'toan')
    await userEvent.type(d.getByLabelText('Nội dung câu hỏi'), '1 + 1 = ?')
    for (const [k, v] of [
      ['A', '1'],
      ['B', '2'],
      ['C', '3'],
      ['D', '4'],
    ] as const)
      await userEvent.type(d.getByLabelText(`Đáp án ${k}`), v)
    await userEvent.click(d.getByRole('radio', { name: 'Đáp án B là đáp án đúng' }))
    await userEvent.type(d.getByLabelText('Giải thích'), 'Một cộng một.')
    await userEvent.click(d.getByRole('button', { name: 'Thêm câu hỏi' }))
    expect(await d.findByText('Câu hỏi này đã có trong ngân hàng.')).toBeInTheDocument()
    expect(d.getByLabelText('Nội dung câu hỏi')).toHaveAttribute('aria-invalid', 'true')
  })

  it('sửa câu hỏi: nạp sẵn giá trị, đổi đáp án đúng ⇒ PUT', async () => {
    signInAdmin()
    const api = mockApi()
    renderRoute(PAGE)
    await screen.findByRole('table')
    await userEvent.click(screen.getByRole('button', { name: /^Sửa câu hỏi/ }))
    const d = within(await screen.findByRole('dialog', { name: 'Sửa câu hỏi' }))
    expect(d.getByLabelText('Đáp án B')).toHaveValue('x = 4')
    expect(d.getByRole('radio', { name: 'Đáp án B là đáp án đúng' })).toBeChecked()
    await userEvent.click(d.getByRole('radio', { name: 'Đáp án C là đáp án đúng' }))
    await userEvent.click(d.getByRole('button', { name: 'Lưu thay đổi' }))
    await waitFor(() => expect(api.updated).toHaveLength(1))
    expect(api.updated[0]).toMatchObject({
      id: 'q-1',
      body: { correctIndex: 2, subjectKey: 'toan' },
    })
  })

  it('ngừng dùng có xác nhận ⇒ POST deactivate', async () => {
    signInAdmin()
    const api = mockApi()
    renderRoute(PAGE)
    await screen.findByRole('table')
    await userEvent.click(screen.getByRole('button', { name: /^Ngừng dùng câu hỏi/ }))
    const dialog = await screen.findByRole('alertdialog', { name: 'Ngừng dùng câu hỏi này?' })
    await userEvent.click(within(dialog).getByRole('button', { name: 'Ngừng dùng' }))
    await waitFor(() => expect(api.deactivated).toEqual(['q-1']))
    expect(await screen.findByText('Đã ngừng dùng câu hỏi.')).toBeInTheDocument()
  })

  it('học viên vào trang quản trị ⇒ 403', async () => {
    signInStudent()
    renderRoute(PAGE)
    expect(
      await screen.findByRole('heading', { name: 'Bạn không có quyền xem trang này' }),
    ).toBeInTheDocument()
  })
})
