import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { authStore } from '@/features/auth/authStore'
import { keysToInvalidate, notificationPath } from '@/features/notifications/navigate'
import { authResponse, meResponse, studentUser, tutorUser } from '@/test/fixtures/auth'
import { booking, BOOKING_ID, signInStudent } from '@/test/fixtures/booking'
import { notification, paged } from '@/test/fixtures/chat'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { aiFailure } from './aiErrors'
import type { Assignment, AssignmentSummary } from './queries'
import { isOverdue, isValidScore, parseScoreInput, statusFromSlug, timeLeftParts } from './rules'
import { createAssignmentSchema, vnLocalToDate } from './schemas'

const ASSIGNMENT_ID = '66666666-6666-4666-8666-666666666666'
const DAY = 24 * 60 * 60_000

function assignment(overrides: Partial<Assignment> = {}): Assignment {
  return {
    id: ASSIGNMENT_ID,
    bookingId: BOOKING_ID,
    subjectName: 'Toán',
    tutorId: 'tp-1',
    tutorName: 'Nguyễn Thị Lan',
    studentId: studentUser.id,
    studentName: studentUser.fullName,
    title: 'Luyện tập phương trình bậc hai',
    instructions: 'Giải 5 phương trình trong phiếu, trình bày từng bước.',
    dueAt: new Date(Date.now() + 3 * DAY).toISOString(),
    maxScore: 10,
    status: 'Open',
    submissionText: null,
    submittedAt: null,
    aiScore: null,
    aiFeedback: null,
    aiGradedAt: null,
    finalScore: null,
    tutorFeedback: null,
    gradedAt: null,
    createdAt: new Date(Date.now() - DAY).toISOString(),
    ...overrides,
  }
}

function summary(overrides: Partial<AssignmentSummary> = {}): AssignmentSummary {
  const a = assignment()
  return {
    id: a.id,
    bookingId: a.bookingId,
    subjectName: a.subjectName,
    tutorName: a.tutorName,
    studentName: a.studentName,
    title: a.title,
    dueAt: a.dueAt,
    status: a.status,
    submittedAt: null,
    aiScore: null,
    finalScore: null,
    createdAt: a.createdAt,
    ...overrides,
  }
}

function pagedResult(items: AssignmentSummary[], page = 1, totalCount = items.length) {
  return { items, page, pageSize: 10, totalCount }
}

function signInTutor() {
  authStore.setSession(authResponse(tutorUser))
  server.use(
    http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(tutorUser))),
  )
}

/** Chi tiết trả `current`; mỗi mutation thay `current` để lần đọc lại khớp. */
function mockDetail(initial: Assignment) {
  const state = { current: initial }
  server.use(
    http.get(apiUrl(`/api/assignments/${ASSIGNMENT_ID}`), () => HttpResponse.json(state.current)),
  )
  return state
}

describe('quy tắc bài tập (thuần)', () => {
  it('điểm nhận "8,5" và "8.5", bước 0,5 trong 0–10', () => {
    expect(parseScoreInput('8,5')).toBe(8.5)
    expect(parseScoreInput(' 9.5 ')).toBe(9.5)
    expect(parseScoreInput('abc')).toBeNaN()
    expect(parseScoreInput('-1')).toBeNaN()
    expect(isValidScore(8.5, 10)).toBe(true)
    expect(isValidScore(0, 10)).toBe(true)
    expect(isValidScore(10, 10)).toBe(true)
    expect(isValidScore(8.3, 10)).toBe(false)
    expect(isValidScore(10.5, 10)).toBe(false)
  })

  it('ngày + giờ nhập theo giờ VN ⇒ UTC; hạn trong quá khứ bị chặn', () => {
    expect(vnLocalToDate('2026-11-20', '21:00')?.toISOString()).toBe('2026-11-20T14:00:00.000Z')
    expect(vnLocalToDate('20/11/2026', '21:00')).toBeNull()
    const now = Date.parse('2026-11-16T00:00:00Z')
    const schema = createAssignmentSchema(() => now)
    const past = schema.safeParse({
      title: 'Bài 1',
      instructions: 'Đề',
      dueDate: '2026-11-15',
      dueTime: '21:00',
    })
    expect(past.success).toBe(false)
    expect(past.error?.issues[0]?.message).toBe('Hạn nộp phải ở tương lai.')
  })

  it('slug lọc, quá hạn, thời gian còn lại', () => {
    expect(statusFromSlug('cho-cham')).toBe('Submitted')
    expect(statusFromSlug('xyz')).toBeUndefined()
    const now = Date.parse('2026-11-16T00:00:00Z')
    expect(isOverdue({ status: 'Open', dueAt: '2026-11-15T00:00:00Z' }, now)).toBe(true)
    expect(isOverdue({ status: 'Submitted', dueAt: '2026-11-15T00:00:00Z' }, now)).toBe(false)
    expect(timeLeftParts('2026-11-18T03:30:00Z', now)).toEqual({ d: 2, h: 3, m: 30 })
  })

  it('lỗi AI: ngoại tuyến/tắt/hết lượt là cảnh báo nhẹ, sai định dạng là lỗi', async () => {
    const { ApiError } = await import('@/api/problem')
    expect(aiFailure(new ApiError({ status: 503, code: 'ai.unavailable' })).kind).toBe('offline')
    expect(aiFailure(new ApiError({ status: 503, code: 'ai.disabled' })).kind).toBe('offline')
    expect(aiFailure(new ApiError({ status: 429, code: 'ai.quota_exceeded' })).kind).toBe('quota')
    expect(aiFailure(new ApiError({ status: 502, code: 'ai.invalid_output' }))).toEqual({
      kind: 'error',
      message: 'AI trả kết quả chưa đúng định dạng. Bạn thử chấm lại nhé.',
    })
  })
})

describe('học viên: /bai-tap', () => {
  it('danh sách: tiêu đề, gia sư, hạn, trạng thái, điểm; lọc trạng thái ghi vào URL', async () => {
    signInStudent()
    const statuses: (string | null)[] = []
    server.use(
      http.get(apiUrl('/api/assignments'), ({ request }) => {
        const status = new URL(request.url).searchParams.get('status')
        statuses.push(status)
        if (status === 'Graded')
          return HttpResponse.json(
            pagedResult([
              summary({ id: 'g1', title: 'Bài hàm số', status: 'Graded', finalScore: 8.5 }),
            ]),
          )
        return HttpResponse.json(
          pagedResult([
            summary(),
            summary({
              id: 'late',
              title: 'Bài quá hạn',
              dueAt: new Date(Date.now() - DAY).toISOString(),
            }),
            summary({ id: 's1', title: 'Bài đã nộp', status: 'Submitted', aiScore: '7' }),
          ]),
        )
      }),
    )
    const { router } = renderRoute('/bai-tap')

    expect(await screen.findByRole('heading', { level: 1, name: 'Bài tập' })).toBeInTheDocument()
    const first = await screen.findByRole('link', { name: /Luyện tập phương trình bậc hai/ })
    const list = first.closest('ul') as HTMLElement
    const items = within(list).getAllByRole('link')
    expect(items).toHaveLength(3)
    expect(items[0]).toHaveTextContent('Luyện tập phương trình bậc hai')
    expect(items[0]).toHaveTextContent('Toán · Nguyễn Thị Lan')
    expect(items[0]).toHaveTextContent('Chưa nộp')
    expect(items[0]).toHaveAttribute('href', `/bai-tap/${ASSIGNMENT_ID}`)
    expect(items[1]).toHaveTextContent('Quá hạn')
    expect(items[2]).toHaveTextContent('Đã nộp · chờ chấm')
    expect(items[2]).toHaveTextContent('AI gợi ý')
    expect(items[2]).toHaveTextContent('7/10')

    await userEvent.click(screen.getByRole('radio', { name: 'Đã chấm' }))
    expect(await screen.findByText('Bài hàm số')).toBeInTheDocument()
    expect(screen.getByText('8,5/10')).toBeInTheDocument()
    expect(router.state.location.search).toBe('?trang-thai=da-cham')
    expect(statuses).toContain('Graded')
    expect(statuses[0]).toBeNull()

    // Mục "Bài tập" trong menu học viên đang được chọn.
    const nav = screen.getAllByRole('navigation', { name: 'Menu ứng dụng' })[0]!
    expect(within(nav).getByRole('link', { name: 'Bài tập' })).toHaveAttribute(
      'aria-current',
      'page',
    )
  })

  it('rỗng ⇒ thông điệp riêng theo bộ lọc', async () => {
    signInStudent()
    server.use(http.get(apiUrl('/api/assignments'), () => HttpResponse.json(pagedResult([]))))
    renderRoute('/bai-tap?trang-thai=chua-nop')
    expect(await screen.findByText('Không còn bài nào cần nộp')).toBeInTheDocument()
  })

  it('đang tải ⇒ skeleton; lỗi ⇒ thông điệp + Thử lại', async () => {
    signInStudent()
    let calls = 0
    server.use(
      http.get(apiUrl('/api/assignments'), () => {
        calls += 1
        return calls <= 2 ? problem(500) : HttpResponse.json(pagedResult([]))
      }),
    )
    renderRoute('/bai-tap')
    expect(await screen.findByText('Đang tải bài tập…')).toBeInTheDocument()
    expect(await screen.findByText('Chưa tải được danh sách bài tập')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByText('Chưa có bài tập nào')).toBeInTheDocument()
  })

  it('gia sư không mở được trang bài tập của học viên (và ngược lại)', async () => {
    signInStudent()
    renderRoute('/gia-su-cua-toi/bai-tap')
    expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
  })
})

describe('học viên: chi tiết bài tập', () => {
  it('đề bài, hạn giờ VN, nộp bài (đếm ký tự) ⇒ gửi PUT, chuyển sang nộp lại', async () => {
    signInStudent()
    const state = mockDetail(
      assignment({
        dueAt: '2099-11-20T14:00:00Z',
        instructions: 'Giải phương trình x² − 5x + 6 = 0.',
      }),
    )
    let body: unknown
    server.use(
      http.put(apiUrl(`/api/assignments/${ASSIGNMENT_ID}/submission`), async ({ request }) => {
        body = await request.json()
        state.current = {
          ...state.current,
          status: 'Submitted',
          submissionText: (body as { text: string }).text,
          submittedAt: new Date().toISOString(),
        }
        return HttpResponse.json(state.current)
      }),
    )
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Luyện tập phương trình bậc hai' }),
    ).toBeInTheDocument()
    expect(screen.getByText('Giải phương trình x² − 5x + 6 = 0.')).toBeInTheDocument()
    // 14:00Z = 21:00 giờ VN.
    const due = screen.getByRole('region', { name: 'Hạn nộp' })
    expect(due).toHaveTextContent('21:00')
    expect(due).toHaveTextContent('20 tháng 11, 2099')

    const box = screen.getByLabelText('Bài làm của bạn')
    await userEvent.click(screen.getByRole('button', { name: 'Nộp bài' }))
    expect(await screen.findByText('Bạn chưa viết bài làm.')).toBeInTheDocument()

    await userEvent.type(box, 'x = 2 hoặc x = 3')
    expect(screen.getByText('16/8000 ký tự')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Nộp bài' }))

    await waitFor(() => expect(body).toEqual({ text: 'x = 2 hoặc x = 3' }))
    expect(await screen.findByRole('button', { name: 'Nộp lại' })).toBeInTheDocument()
    expect(
      screen.getByText('Nộp lại sẽ thay bài cũ và xoá điểm AI sơ bộ trước đó.'),
    ).toBeInTheDocument()
    expect(screen.getByText('Đã nộp · chờ chấm')).toBeInTheDocument()
  })

  it('nộp bị từ chối vì quá hạn (409) ⇒ hiện câu tiếng Việt', async () => {
    signInStudent()
    mockDetail(assignment())
    server.use(
      http.put(apiUrl(`/api/assignments/${ASSIGNMENT_ID}/submission`), () =>
        problem(409, 'assignment.past_due'),
      ),
    )
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    await userEvent.type(await screen.findByLabelText('Bài làm của bạn'), 'Bài làm')
    await userEvent.click(screen.getByRole('button', { name: 'Nộp bài' }))
    expect(await screen.findByRole('alert')).toHaveTextContent('Đã quá hạn nộp bài.')
  })

  it('quá hạn chưa nộp ⇒ cảnh báo, không còn ô nộp bài', async () => {
    signInStudent()
    mockDetail(assignment({ dueAt: new Date(Date.now() - DAY).toISOString() }))
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    expect(
      await screen.findByText('Đã quá hạn nộp. Bạn không nộp hay sửa bài được nữa.'),
    ).toBeInTheDocument()
    expect(screen.getAllByText('Quá hạn').length).toBeGreaterThan(0)
    expect(screen.queryByLabelText('Bài làm của bạn')).not.toBeInTheDocument()
    expect(screen.getByText('Bạn chưa nộp bài này.')).toBeInTheDocument()
  })

  it('AI chấm sơ bộ thành công ⇒ điểm + nhận xét, nhãn "Chỉ tham khảo"', async () => {
    signInStudent()
    const state = mockDetail(
      assignment({
        status: 'Submitted',
        submissionText: 'x = 2 hoặc x = 3',
        submittedAt: new Date().toISOString(),
      }),
    )
    let calls = 0
    server.use(
      http.post(apiUrl(`/api/assignments/${ASSIGNMENT_ID}/ai-grade`), () => {
        calls += 1
        state.current = {
          ...state.current,
          aiScore: 7.5,
          aiFeedback: 'Đúng đáp án nhưng thiếu bước tính delta.',
          aiGradedAt: new Date().toISOString(),
        }
        return HttpResponse.json(state.current)
      }),
    )
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    const panel = await screen.findByRole('region', { name: 'AI chấm sơ bộ' })
    expect(within(panel).getByText('Chỉ tham khảo')).toBeInTheDocument()
    expect(within(panel).getByText(/chỉ để tham khảo/)).toBeInTheDocument()
    expect(
      within(panel).getByText('Trợ giảng AI · tự động lọc nội dung không phù hợp'),
    ).toBeInTheDocument()

    await userEvent.click(within(panel).getByRole('button', { name: 'AI chấm sơ bộ' }))
    expect(await within(panel).findByTestId('ai-score')).toHaveTextContent('AI gợi ý7,5/ 10')
    expect(within(panel).getByText('Đúng đáp án nhưng thiếu bước tính delta.')).toBeInTheDocument()
    expect(within(panel).getByRole('button', { name: 'Chấm lại bằng AI' })).toBeInTheDocument()
    expect(calls).toBe(1)
    // Điểm cuối vẫn là của gia sư.
    expect(screen.getByText('Gia sư chưa chấm điểm cuối.')).toBeInTheDocument()
  })

  it('AI ngoại tuyến (503) ⇒ thông báo thân thiện, vẫn nộp lại được', async () => {
    signInStudent()
    mockDetail(
      assignment({
        status: 'Submitted',
        submissionText: 'Bài làm',
        submittedAt: new Date().toISOString(),
      }),
    )
    server.use(
      http.post(apiUrl(`/api/assignments/${ASSIGNMENT_ID}/ai-grade`), () =>
        problem(503, 'ai.unavailable'),
      ),
    )
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    const panel = await screen.findByRole('region', { name: 'AI chấm sơ bộ' })
    await userEvent.click(within(panel).getByRole('button', { name: 'AI chấm sơ bộ' }))
    expect(await within(panel).findByText('Trợ giảng AI đang ngoại tuyến')).toBeInTheDocument()
    expect(
      within(panel).getByText(/Nộp bài và chấm điểm cuối vẫn dùng bình thường/),
    ).toBeInTheDocument()
    expect(within(panel).queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Nộp lại' })).toBeEnabled()
  })

  it('AI hết hạn mức (429) ⇒ câu giờ đặt lại', async () => {
    signInStudent()
    mockDetail(
      assignment({
        status: 'Submitted',
        submissionText: 'Bài làm',
        submittedAt: new Date().toISOString(),
      }),
    )
    server.use(
      http.post(apiUrl(`/api/assignments/${ASSIGNMENT_ID}/ai-grade`), () =>
        problem(429, 'ai.quota_exceeded'),
      ),
    )
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    const panel = await screen.findByRole('region', { name: 'AI chấm sơ bộ' })
    await userEvent.click(within(panel).getByRole('button', { name: 'AI chấm sơ bộ' }))
    expect(
      await within(panel).findByText('Bạn đã dùng hết lượt AI hôm nay, lượt mới lúc 00:00.'),
    ).toBeInTheDocument()
  })

  it('chưa nộp ⇒ không có nút AI chấm', async () => {
    signInStudent()
    mockDetail(assignment())
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    const panel = await screen.findByRole('region', { name: 'AI chấm sơ bộ' })
    expect(within(panel).queryByRole('button')).not.toBeInTheDocument()
    expect(within(panel).getByText('Cần có bài nộp trước khi AI chấm sơ bộ.')).toBeInTheDocument()
  })

  it('đã chấm ⇒ điểm cuối + nhận xét gia sư, bài nộp chỉ đọc', async () => {
    signInStudent()
    mockDetail(
      assignment({
        status: 'Graded',
        submissionText: 'x = 2 hoặc x = 3',
        submittedAt: new Date().toISOString(),
        aiScore: 7,
        aiFeedback: 'Thiếu bước.',
        finalScore: '8.5',
        tutorFeedback: 'Trình bày tốt, nhớ ghi delta.',
        gradedAt: new Date().toISOString(),
      }),
    )
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    const score = await screen.findByRole('region', { name: 'Điểm cuối' })
    expect(score).toHaveTextContent('8,5')
    expect(score).toHaveTextContent('/ 10')
    expect(score).toHaveTextContent('Trình bày tốt, nhớ ghi delta.')
    expect(screen.getByText('x = 2 hoặc x = 3')).toBeInTheDocument()
    expect(screen.queryByLabelText('Bài làm của bạn')).not.toBeInTheDocument()
    const panel = screen.getByRole('region', { name: 'AI chấm sơ bộ' })
    expect(within(panel).queryByRole('button')).not.toBeInTheDocument()
    expect(within(panel).getByTestId('ai-score')).toHaveTextContent('AI gợi ý7/ 10')
  })

  it('bài không thuộc mình (404) ⇒ trang không tìm thấy', async () => {
    signInStudent()
    server.use(
      http.get(apiUrl(`/api/assignments/${ASSIGNMENT_ID}`), () =>
        problem(404, 'assignment.not_found'),
      ),
    )
    renderRoute(`/bai-tap/${ASSIGNMENT_ID}`)
    expect(await screen.findByText('Không tìm thấy trang')).toBeInTheDocument()
  })
})

describe('gia sư', () => {
  it('danh sách bài đã giao: tên học viên, link chi tiết gia sư; rỗng ⇒ mở lịch dạy', async () => {
    signInTutor()
    server.use(
      http.get(apiUrl('/api/assignments'), ({ request }) =>
        new URL(request.url).searchParams.get('status') === 'Submitted'
          ? HttpResponse.json(pagedResult([]))
          : HttpResponse.json(pagedResult([summary({ status: 'Submitted' })])),
      ),
    )
    renderRoute('/gia-su-cua-toi/bai-tap')
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Bài tập đã giao' }),
    ).toBeInTheDocument()
    const link = await screen.findByRole('link', { name: /Luyện tập phương trình bậc hai/ })
    expect(link).toHaveTextContent(`Toán · ${studentUser.fullName}`)
    expect(link).toHaveAttribute('href', `/gia-su-cua-toi/bai-tap/${ASSIGNMENT_ID}`)

    await userEvent.click(screen.getByRole('radio', { name: 'Chờ chấm' }))
    expect(await screen.findByText('Không có bài nào cần chấm')).toBeInTheDocument()
  })

  it('xem bài nộp, không có ô nộp; chấm cuối kiểm bước 0,5, dùng điểm AI, gửi POST', async () => {
    signInTutor()
    const state = mockDetail(
      assignment({
        status: 'Submitted',
        submissionText: 'x = 2 hoặc x = 3',
        submittedAt: new Date().toISOString(),
        aiScore: 7.5,
        aiFeedback: 'Thiếu bước tính delta.',
      }),
    )
    let body: unknown
    server.use(
      http.post(apiUrl(`/api/assignments/${ASSIGNMENT_ID}/grade`), async ({ request }) => {
        body = await request.json()
        state.current = {
          ...state.current,
          status: 'Graded',
          finalScore: (body as { score: number }).score,
          tutorFeedback: (body as { feedback: string | null }).feedback,
          gradedAt: new Date().toISOString(),
        }
        return HttpResponse.json(state.current)
      }),
    )
    renderRoute(`/gia-su-cua-toi/bai-tap/${ASSIGNMENT_ID}`)

    expect(await screen.findByText('x = 2 hoặc x = 3')).toBeInTheDocument()
    expect(screen.queryByLabelText('Bài làm của bạn')).not.toBeInTheDocument()
    expect(screen.getByText(`Toán · học viên ${studentUser.fullName}`)).toBeInTheDocument()

    const form = screen.getByRole('region', { name: 'Chấm điểm cuối' })
    const score = within(form).getByLabelText('Điểm')
    await userEvent.type(score, '8,3')
    await userEvent.click(within(form).getByRole('button', { name: 'Chốt điểm' }))
    expect(await within(form).findByText('Điểm phải từ 0 đến 10, bước 0,5.')).toBeInTheDocument()
    expect(body).toBeUndefined()

    await userEvent.click(within(form).getByRole('button', { name: 'Dùng điểm AI gợi ý (7,5)' }))
    expect(score).toHaveValue('7,5')
    await userEvent.clear(score)
    await userEvent.type(score, '8,5')
    await userEvent.type(
      within(form).getByLabelText('Nhận xét cho học viên (không bắt buộc)'),
      'Tốt, nhớ ghi delta.',
    )
    await userEvent.click(within(form).getByRole('button', { name: 'Chốt điểm' }))

    await waitFor(() => expect(body).toEqual({ score: 8.5, feedback: 'Tốt, nhớ ghi delta.' }))
    const final = await screen.findByRole('region', { name: 'Điểm cuối' })
    await waitFor(() => expect(final).toHaveTextContent('8,5'))
    expect(screen.queryByRole('region', { name: 'Chấm điểm cuối' })).not.toBeInTheDocument()
  })

  it('học viên chưa nộp ⇒ không có form chấm', async () => {
    signInTutor()
    mockDetail(assignment())
    renderRoute(`/gia-su-cua-toi/bai-tap/${ASSIGNMENT_ID}`)
    expect(await screen.findByText('Học viên chưa nộp bài.')).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Chấm điểm cuối' })).not.toBeInTheDocument()
  })

  it('giao bài từ chi tiết lịch học: Dialog ⇒ POST (hạn giờ VN → UTC) ⇒ mở bài vừa giao', async () => {
    signInTutor()
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
        HttpResponse.json(booking({ status: 'Confirmed' })),
      ),
    )
    let body: Record<string, unknown> | undefined
    server.use(
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/assignments`), async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>
        const created = assignment({
          title: String(body.title),
          instructions: String(body.instructions),
          dueAt: String(body.dueAt),
        })
        server.use(
          http.get(apiUrl(`/api/assignments/${ASSIGNMENT_ID}`), () => HttpResponse.json(created)),
        )
        return HttpResponse.json(created, { status: 201 })
      }),
    )
    const { router } = renderRoute(`/bookings/${BOOKING_ID}`)
    const card = await screen.findByRole('region', { name: 'Bài tập' })
    await userEvent.click(within(card).getByRole('button', { name: 'Giao bài tập' }))

    const dialog = await screen.findByRole('dialog', { name: 'Giao bài tập' })
    expect(dialog).toHaveTextContent(`Bài giao cho ${studentUser.fullName}, môn Toán.`)
    await userEvent.click(within(dialog).getByRole('button', { name: 'Giao bài' }))
    expect(await within(dialog).findByText('Nhập tên bài.')).toBeInTheDocument()
    expect(within(dialog).getByText('Nhập đề bài.')).toBeInTheDocument()

    await userEvent.type(within(dialog).getByLabelText('Tên bài'), 'Bài về nhà tuần 1')
    await userEvent.type(within(dialog).getByLabelText('Đề bài và yêu cầu'), 'Làm bài 1–5.')
    const date = within(dialog).getByLabelText('Ngày hạn nộp')
    await userEvent.clear(date)
    await userEvent.type(date, '2099-12-01')
    const time = within(dialog).getByLabelText('Giờ')
    await userEvent.clear(time)
    await userEvent.type(time, '20:30')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Giao bài' }))

    await waitFor(() =>
      expect(body).toEqual({
        title: 'Bài về nhà tuần 1',
        instructions: 'Làm bài 1–5.',
        dueAt: '2099-12-01T13:30:00.000Z',
      }),
    )
    await waitFor(() =>
      expect(router.state.location.pathname).toBe(`/gia-su-cua-toi/bai-tap/${ASSIGNMENT_ID}`),
    )
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Bài về nhà tuần 1' }),
    ).toBeInTheDocument()
  })

  it('giao bài lỗi nghiệp vụ (409 too_many_open) ⇒ báo trong Dialog', async () => {
    signInTutor()
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
        HttpResponse.json(booking({ status: 'Completed' })),
      ),
      http.post(apiUrl(`/api/bookings/${BOOKING_ID}/assignments`), () =>
        problem(409, 'assignment.too_many_open'),
      ),
    )
    renderRoute(`/bookings/${BOOKING_ID}`)
    const card = await screen.findByRole('region', { name: 'Bài tập' })
    await userEvent.click(within(card).getByRole('button', { name: 'Giao bài tập' }))
    const dialog = await screen.findByRole('dialog')
    await userEvent.type(within(dialog).getByLabelText('Tên bài'), 'Bài 2')
    await userEvent.type(within(dialog).getByLabelText('Đề bài và yêu cầu'), 'Đề')
    await userEvent.click(within(dialog).getByRole('button', { name: 'Giao bài' }))
    expect(await within(dialog).findByRole('alert')).toHaveTextContent(
      'Lịch học này đã có nhiều bài chưa chấm xong.',
    )
  })

  it('lịch đã huỷ ⇒ không có nút giao bài; học viên chỉ thấy liên kết', async () => {
    signInTutor()
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
        HttpResponse.json(booking({ status: 'Cancelled' })),
      ),
    )
    const { unmount } = renderRoute(`/bookings/${BOOKING_ID}`)
    const card = await screen.findByRole('region', { name: 'Bài tập' })
    expect(within(card).queryByRole('button', { name: 'Giao bài tập' })).not.toBeInTheDocument()
    expect(within(card).getByRole('link', { name: 'Xem bài đã giao' })).toBeInTheDocument()
    unmount()

    signInStudent()
    server.use(
      http.get(apiUrl(`/api/bookings/${BOOKING_ID}`), () =>
        HttpResponse.json(booking({ status: 'Confirmed' })),
      ),
    )
    renderRoute(`/bookings/${BOOKING_ID}`)
    const studentCard = await screen.findByRole('region', { name: 'Bài tập' })
    expect(within(studentCard).queryByRole('button')).not.toBeInTheDocument()
    expect(within(studentCard).getByRole('link', { name: 'Xem bài tập' })).toHaveAttribute(
      'href',
      '/bai-tap',
    )
  })
})

describe('thông báo bài tập', () => {
  const data = { assignmentId: ASSIGNMENT_ID, bookingId: BOOKING_ID }

  it('mở đúng bài theo vai trò và làm mới cache', () => {
    const assigned = notification({ type: 'AssignmentAssigned', data })
    const submitted = notification({ type: 'AssignmentSubmitted', data })
    const graded = notification({ type: 'AssignmentGraded', data })
    expect(notificationPath(assigned, 'Student')).toBe(`/bai-tap/${ASSIGNMENT_ID}`)
    expect(notificationPath(graded, 'Student')).toBe(`/bai-tap/${ASSIGNMENT_ID}`)
    expect(notificationPath(submitted, 'Tutor')).toBe(`/gia-su-cua-toi/bai-tap/${ASSIGNMENT_ID}`)
    expect(notificationPath(notification({ type: 'AssignmentSubmitted', data: {} }), 'Tutor')).toBe(
      '/gia-su-cua-toi/bai-tap',
    )
    expect(keysToInvalidate('AssignmentAssigned')).toEqual([['assignments']])
    expect(keysToInvalidate('AssignmentSubmitted')).toEqual([['assignments']])
    expect(keysToInvalidate('AssignmentGraded')).toEqual([['assignments'], ['gamification']])
  })

  it('trong danh sách: biểu tượng riêng, bấm ⇒ mở chi tiết bài', async () => {
    signInStudent()
    mockDetail(assignment())
    server.use(
      http.get(apiUrl('/api/notifications'), () =>
        HttpResponse.json(
          paged([
            notification({
              id: 'a1',
              type: 'AssignmentAssigned',
              title: 'Bạn có bài tập mới',
              body: 'Gia sư Lan giao bài "Luyện tập phương trình bậc hai".',
              data,
            }),
            notification({
              id: 'a2',
              type: 'AssignmentGraded',
              title: 'Bài tập đã được chấm',
              data,
            }),
          ]),
        ),
      ),
      http.get(apiUrl('/api/notifications/unread-count'), () => HttpResponse.json({ count: 2 })),
      http.post(
        apiUrl('/api/notifications/:id/read'),
        () => new HttpResponse(null, { status: 204 }),
      ),
    )
    const { router } = renderRoute('/thong-bao')
    const main = await screen.findByRole('main')
    const item = await within(main).findByRole('button', { name: /Bạn có bài tập mới/ })
    expect(within(item).getByTestId('notification-icon-AssignmentAssigned')).toBeInTheDocument()
    expect(within(main).getByTestId('notification-icon-AssignmentGraded')).toBeInTheDocument()
    await userEvent.click(item)
    await waitFor(() => expect(router.state.location.pathname).toBe(`/bai-tap/${ASSIGNMENT_ID}`))
  })
})
