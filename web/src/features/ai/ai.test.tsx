import { act, fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it, vi } from 'vitest'

import { AppProviders } from '@/app/providers'
import { createQueryClient } from '@/app/queryClient'
import { signInStudent } from '@/test/fixtures/booking'
import {
  aiStatus,
  CHUNK_ID,
  controlledSse,
  CONV_ID,
  conversation,
  document,
  DOC_ID,
  mockAiBasics,
} from '@/test/fixtures/ai'
import { fakeHub } from '@/lib/realtime/FakeHub'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { AnswerBlock } from './components/AnswerBlock'
import { FlashcardDeck } from './components/FlashcardDeck'

const THREAD = `/tro-giang/${CONV_ID}`

function citationsEvent() {
  return {
    items: [
      {
        index: 1,
        documentId: DOC_ID,
        chunkId: CHUNK_ID,
        title: 'dao-ham-co-ban.pdf',
        page: 3,
        snippet: 'Đạo hàm…',
      },
    ],
  }
}

async function ask(text: string) {
  const input = await screen.findByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })
  await userEvent.type(input, text)
  await userEvent.click(screen.getByRole('button', { name: 'Gửi' }))
}

afterEach(() => {
  vi.restoreAllMocks()
})

describe('trợ giảng — luồng trả lời', () => {
  it('chữ hiện dần kèm con trỏ, trích dẫn [1] mở panel đoạn; chỉ số sai không thành nút', async () => {
    signInStudent()
    mockAiBasics()
    const sse = controlledSse()
    let body: unknown
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), async ({ request }) => {
        body = await request.json()
        return sse.response()
      }),
      http.get(apiUrl(`/api/ai/documents/${DOC_ID}/chunks/${CHUNK_ID}`), () =>
        HttpResponse.json({
          id: CHUNK_ID,
          documentId: DOC_ID,
          documentTitle: 'dao-ham-co-ban.pdf',
          ordinal: 2,
          page: 3,
          section: null,
          content: 'Đạo hàm của hàm số f tại x là giới hạn của tỉ số…',
        }),
      ),
    )
    renderRoute(THREAD)
    await ask('Tại sao đạo hàm của x² là 2x?')

    expect(body).toMatchObject({ content: 'Tại sao đạo hàm của x² là 2x?', mode: 'Hint' })
    // Trước token đầu: skeleton + "Đang soạn…", nút chính là Dừng.
    expect(await screen.findByText('Đang soạn câu trả lời…')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Dừng' })).toBeInTheDocument()

    act(() => {
      sse.raw(': ping\n\n')
      sse.send('meta', {
        mode: 'Hint',
        grounded: true,
        userMessageId: 'u1',
        assistantMessageId: 'a1',
      })
      sse.send('citations', citationsEvent())
      sse.send('delta', { text: 'Thử bắt đầu từ định nghĩa' })
    })
    expect(await screen.findByText(/Thử bắt đầu từ định nghĩa/)).toBeInTheDocument()
    const busy = screen.getByText(/Thử bắt đầu từ định nghĩa/).closest('article')!
    expect(busy).toHaveAttribute('aria-busy', 'true')
    expect(within(busy).getByText('▍')).toBeInTheDocument()

    act(() => {
      sse.send('delta', { text: ' đạo hàm [1], còn [7] thì không có.' })
      sse.send('done', { finishReason: 'stop', citationsUsed: [1] })
      sse.close()
    })
    await waitFor(() => expect(busy).toHaveAttribute('aria-busy', 'false'))
    expect(screen.getByText('Trợ giảng đã trả lời.')).toBeInTheDocument()
    expect(within(busy).queryByText('▍')).not.toBeInTheDocument()
    expect(within(busy).getByText(/\[7\]/)).toBeInTheDocument()
    expect(within(busy).queryByRole('button', { name: /Mở nguồn 7/ })).not.toBeInTheDocument()
    expect(within(busy).getByText('Nguồn:')).toBeInTheDocument()

    const chip = within(busy).getAllByRole('button', { name: 'Mở nguồn 1: dao-ham-co-ban.pdf' })[0]!
    await userEvent.click(chip)
    expect(await screen.findByText(/giới hạn của tỉ số/)).toBeInTheDocument()
    expect(screen.getByText('Trang 3')).toBeInTheDocument()
  })

  it('đổi chế độ ⇒ gửi đúng mode', async () => {
    signInStudent()
    mockAiBasics()
    let mode: unknown
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), async ({ request }) => {
        mode = ((await request.json()) as { mode: string }).mode
        const sse = controlledSse()
        sse.send('meta', { mode: 'Answer', grounded: false })
        sse.send('delta', { text: 'Ngắn gọn.' })
        sse.send('done', { finishReason: 'stop', citationsUsed: [] })
        sse.close()
        return sse.response()
      }),
    )
    renderRoute(THREAD)
    await userEvent.click(await screen.findByRole('radio', { name: 'Trả lời nhanh' }))
    expect(screen.getByText('Mình trả lời ngắn gọn, đi thẳng vào ý chính.')).toBeInTheDocument()
    await ask('Đạo hàm là gì?')
    expect(await screen.findByText('Ngắn gọn.')).toBeInTheDocument()
    expect(mode).toBe('Answer')
  })

  it('bấm Dừng huỷ request, khối giữ phần đã có + "Đã dừng."', async () => {
    signInStudent()
    mockAiBasics()
    const sse = controlledSse()
    const abort = vi.spyOn(AbortController.prototype, 'abort')
    server.use(http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () => sse.response()))
    renderRoute(THREAD)
    await ask('Giải giúp mình')
    act(() => {
      sse.send('meta', {
        mode: 'Hint',
        grounded: false,
        userMessageId: 'u1',
        assistantMessageId: 'a1',
      })
      sse.send('delta', { text: 'Bước một' })
    })
    expect(await screen.findByText(/Bước một/)).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Dừng' }))
    expect(await screen.findByText('Đã dừng.')).toBeInTheDocument()
    expect(abort).toHaveBeenCalled()
    expect(screen.getByRole('button', { name: 'Gửi' })).toBeInTheDocument()
  })

  it('Dừng ⇒ làm mới lịch sử trễ, lặp tới khi có tin assistant đã lưu (T7)', async () => {
    signInStudent()
    const sse = controlledSse()
    let stoppedAt = 0
    const getsAfterStop: number[] = []
    mockAiBasics()
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () => sse.response()),
      http.get(apiUrl('/api/ai/conversations/:id/messages'), () => {
        if (!stoppedAt) return HttpResponse.json({ items: [], nextBefore: null })
        getsAfterStop.push(Date.now() - stoppedAt)
        // Lần làm mới đầu sau Dừng: server chưa kịp lưu phần dở.
        const saved = getsAfterStop.length >= 2
        return HttpResponse.json({
          items: saved
            ? [
                {
                  id: 'u1',
                  role: 'User',
                  mode: 'Hint',
                  content: 'Giải giúp mình',
                  status: 'Completed',
                  citations: [],
                  promptVersion: null,
                  model: null,
                  ttftMs: null,
                  createdAt: '2026-11-10T10:00:00Z',
                },
                {
                  id: 'a1',
                  role: 'Assistant',
                  mode: 'Hint',
                  content: 'Bước một',
                  status: 'Cancelled',
                  citations: [],
                  promptVersion: null,
                  model: null,
                  ttftMs: null,
                  createdAt: '2026-11-10T10:00:01Z',
                },
              ]
            : [],
          nextBefore: null,
        })
      }),
    )
    renderRoute(THREAD)
    await ask('Giải giúp mình')
    act(() => {
      sse.send('meta', {
        mode: 'Hint',
        grounded: false,
        userMessageId: 'u1',
        assistantMessageId: 'a1',
      })
      sse.send('delta', { text: 'Bước một' })
    })
    expect(await screen.findByText(/Bước một/)).toBeInTheDocument()
    stoppedAt = Date.now()
    await userEvent.click(screen.getByRole('button', { name: 'Dừng' }))
    expect(await screen.findByText('Đã dừng.')).toBeInTheDocument()

    await waitFor(() => expect(getsAfterStop).toHaveLength(2), { timeout: 3000 })
    // Không làm mới ngay lúc Dừng (server chưa lưu), lần đầu sau mốc trễ đầu tiên.
    expect(getsAfterStop[0]).toBeGreaterThanOrEqual(250)
    // Đã thấy tin a1 ⇒ ngừng làm mới.
    await new Promise((r) => setTimeout(r, 1700))
    expect(getsAfterStop).toHaveLength(2)
    expect(screen.getByText('Bước một')).toBeInTheDocument()
  })

  it('409 generation_in_progress ngay sau Dừng ⇒ tự thử lại một lần (C2)', async () => {
    signInStudent()
    mockAiBasics()
    const calls: number[] = []
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () => {
        calls.push(Date.now())
        if (calls.length === 1) return problem(409, 'ai.generation_in_progress')
        const sse = controlledSse()
        sse.send('meta', { mode: 'Hint', grounded: false })
        sse.send('delta', { text: 'Trả lời sau khi thử lại' })
        sse.send('done', { finishReason: 'stop', citationsUsed: [] })
        sse.close()
        return sse.response()
      }),
    )
    renderRoute(THREAD)
    await ask('Hỏi lại')
    expect(await screen.findByText('Trả lời sau khi thử lại')).toBeInTheDocument()
    expect(calls).toHaveLength(2)
    expect(calls[1]! - calls[0]!).toBeGreaterThanOrEqual(400)
    expect(screen.queryByText(/đang trả lời câu trước/)).not.toBeInTheDocument()
  })

  it('409 generation_in_progress lặp lại ⇒ chỉ thử lại một lần rồi báo lỗi (C2)', async () => {
    signInStudent()
    mockAiBasics()
    let calls = 0
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () => {
        calls += 1
        return problem(409, 'ai.generation_in_progress')
      }),
    )
    renderRoute(THREAD)
    await ask('Hỏi lại')
    expect(await screen.findByText(/đang trả lời câu trước của bạn/)).toBeInTheDocument()
    expect(calls).toBe(2)
    expect(screen.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })).toHaveValue('Hỏi lại')
  })

  it('sự kiện error giữa luồng ⇒ khối viền lỗi + Thử lại gửi lại câu hỏi', async () => {
    signInStudent()
    mockAiBasics()
    const calls: string[] = []
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), async ({ request }) => {
        calls.push(((await request.json()) as { content: string }).content)
        const sse = controlledSse()
        sse.send('meta', { mode: 'Hint', grounded: false })
        sse.send('delta', { text: 'Đang nghĩ' })
        sse.send('error', { code: 'ai.timeout' })
        sse.close()
        return sse.response()
      }),
    )
    renderRoute(THREAD)
    await ask('Câu hỏi khó')
    expect(await screen.findByText('Trợ giảng phản hồi quá lâu.')).toBeInTheDocument()
    expect(screen.getByText('Trợ giảng phản hồi quá lâu.').closest('article')).toHaveClass(
      'border-danger',
    )
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    await waitFor(() => expect(calls).toEqual(['Câu hỏi khó', 'Câu hỏi khó']))
  })

  it('AI tắt (available=false) ⇒ banner + khoá ô nhập, vẫn xem lịch sử', async () => {
    signInStudent()
    mockAiBasics({
      status: aiStatus({ available: false, chat: false }),
      messages: [
        {
          id: 'm1',
          role: 'User',
          mode: 'Hint',
          content: 'Câu hỏi cũ',
          status: 'Completed',
          citations: [],
          promptVersion: null,
          model: null,
          ttftMs: null,
          createdAt: '2026-11-10T10:00:00Z',
        },
      ],
    })
    renderRoute(THREAD)
    expect(await screen.findByText(/Trợ giảng đang tạm nghỉ/)).toBeInTheDocument()
    expect(screen.getByText('Câu hỏi cũ')).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })).toBeDisabled()
    expect(screen.getByRole('button', { name: /Hỏi bằng giọng nói/ })).toBeDisabled()
  })

  it('503 khi gửi ⇒ thông điệp, câu hỏi được giữ lại', async () => {
    signInStudent()
    mockAiBasics()
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () =>
        problem(503, 'ai.unavailable'),
      ),
    )
    renderRoute(THREAD)
    await ask('Có ai không')
    expect(await screen.findByText(/máy chạy mô hình chưa bật/)).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })).toHaveValue(
      'Có ai không',
    )
  })

  it('429 hết hạn mức ⇒ thông điệp + giờ đặt lại; status hết lượt ⇒ khoá ô nhập', async () => {
    signInStudent()
    mockAiBasics()
    server.use(
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () =>
        problem(429, 'ai.quota_exceeded'),
      ),
    )
    const { unmount } = renderRoute(THREAD)
    await ask('Thêm một câu')
    expect(await screen.findByText(/dùng hết lượt hôm nay, lượt mới lúc 00:00/)).toBeInTheDocument()
    unmount()

    signInStudent()
    mockAiBasics({ status: aiStatus({}, { chatRemaining: 0 }) })
    renderRoute(THREAD)
    // resetsAt 17:00Z = 00:00 giờ VN.
    expect(
      await screen.findByText('Bạn đã dùng hết lượt hôm nay, lượt mới lúc 00:00.'),
    ).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })).toBeDisabled()
  })

  it('hội thoại mới: gửi câu đầu ⇒ tạo hội thoại rồi stream vào đó', async () => {
    signInStudent()
    mockAiBasics({ conversations: [] })
    let created = 0
    server.use(
      http.post(apiUrl('/api/ai/conversations'), () => {
        created += 1
        return HttpResponse.json(conversation({ title: '' }), { status: 201 })
      }),
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () => {
        const sse = controlledSse()
        sse.send('meta', { mode: 'Hint', grounded: false })
        sse.send('delta', { text: 'Chào bạn' })
        sse.send('done', { finishReason: 'stop', citationsUsed: [] })
        sse.close()
        return sse.response()
      }),
    )
    const { router } = renderRoute('/tro-giang/moi')
    expect(await screen.findByText('Hỏi bất cứ điều gì về bài học')).toBeInTheDocument()
    await ask('Xin chào')
    expect(await screen.findByText('Chào bạn')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe(THREAD)
    expect(created).toBe(1)
  })
})

describe('AnswerBlock — markdown an toàn', () => {
  it('không chạy HTML trong câu trả lời', () => {
    const queryClient = createQueryClient()
    const { container } = render(
      <AppProviders queryClient={queryClient}>
        <AnswerBlock
          mode="Explain"
          text={'Xem <img src=x onerror="window.__xss=1"> và **đậm**'}
          state="done"
          citations={[]}
          onOpenCitation={() => {}}
        />
      </AppProviders>,
    )
    expect(container.querySelector('img')).toBeNull()
    expect(screen.getByText(/<img src=x onerror=/)).toBeInTheDocument()
    expect(screen.getByText('đậm').tagName).toBe('STRONG')
  })

  it('URL trong câu trả lời hiện chữ thường, không có link bấm được (M1)', () => {
    const queryClient = createQueryClient()
    const { container } = render(
      <AppProviders queryClient={queryClient}>
        <AnswerBlock
          mode="Explain"
          text={'Đăng nhập lại tại https://lua-dao.vn/dang-nhap để xem đáp án [1].'}
          state="done"
          citations={[]}
          onOpenCitation={() => {}}
        />
      </AppProviders>,
    )
    expect(container.querySelector('a')).toBeNull()
    expect(screen.queryByRole('link')).not.toBeInTheDocument()
    expect(screen.getByText(/https:\/\/lua-dao\.vn\/dang-nhap/)).toBeInTheDocument()
  })
})

describe('tài liệu', () => {
  it('tệp sai loại hoặc quá 10 MB bị chặn trước khi gửi', async () => {
    signInStudent()
    mockAiBasics({ documents: [] })
    let uploads = 0
    server.use(
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json({ items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 }),
      ),
      http.post(apiUrl('/api/ai/documents'), () => {
        uploads += 1
        return HttpResponse.json(document({ status: 'Pending' }), { status: 202 })
      }),
    )
    renderRoute('/tro-giang/tai-lieu')
    expect(await screen.findByText('Chưa có tài liệu nào.')).toBeInTheDocument()
    await userEvent.click(screen.getAllByRole('button', { name: 'Tải tài liệu lên' })[0]!)
    const dialog = await screen.findByRole('dialog')
    const input = dialog.querySelector('input[type="file"]') as HTMLInputElement

    fireEvent.change(input, { target: { files: [new File(['MZ'], 'virus.exe')] } })
    expect(
      await within(dialog).findByText('Chỉ nhận PDF, DOCX, .md hoặc .txt.'),
    ).toBeInTheDocument()
    await userEvent.click(within(dialog).getByRole('button', { name: 'Tải lên' }))
    expect(uploads).toBe(0)

    const big = new File([new Uint8Array(10 * 1024 * 1024 + 1)], 'to.pdf')
    fireEvent.change(input, { target: { files: [big] } })
    expect(await within(dialog).findByText('Tệp vượt quá 10 MB.')).toBeInTheDocument()
    await userEvent.click(within(dialog).getByRole('button', { name: 'Tải lên' }))
    expect(uploads).toBe(0)

    fireEvent.change(input, { target: { files: [new File(['%PDF-1.7'], 'bai.pdf')] } })
    await userEvent.click(within(dialog).getByRole('button', { name: 'Tải lên' }))
    await waitFor(() => expect(uploads).toBe(1))
  })

  it('thông báo DocumentProcessed ⇒ trạng thái cập nhật sang Sẵn sàng', async () => {
    signInStudent()
    let status: 'Processing' | 'Ready' = 'Processing'
    mockAiBasics()
    server.use(
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json({ items: [], page: 1, pageSize: 50, totalCount: 0, totalPages: 0 }),
      ),
      http.get(apiUrl('/api/ai/documents'), () =>
        HttpResponse.json({
          items: [document({ status })],
          page: 1,
          pageSize: 100,
          totalCount: 1,
          totalPages: 1,
        }),
      ),
    )
    renderRoute('/tro-giang/tai-lieu')
    expect(await screen.findByText('Đang xử lý')).toBeInTheDocument()
    status = 'Ready'
    act(() =>
      fakeHub('notifications').emit('NotificationReceived', {
        id: 'n-doc',
        type: 'DocumentProcessed',
        title: 'Tài liệu đã sẵn sàng',
        body: 'dao-ham-co-ban.pdf',
        data: { documentId: DOC_ID },
        readAt: null,
        createdAt: '2026-11-11T10:00:00Z',
        updatedAt: '2026-11-11T10:00:00Z',
      }),
    )
    expect(await screen.findByText('Sẵn sàng')).toBeInTheDocument()
  })
})

describe('ghi âm', () => {
  it('quyền micro bị từ chối ⇒ thông điệp, vẫn gõ được', async () => {
    signInStudent()
    mockAiBasics()
    Object.defineProperty(navigator, 'mediaDevices', {
      configurable: true,
      value: {
        getUserMedia: vi
          .fn()
          .mockRejectedValue(Object.assign(new Error('no'), { name: 'NotAllowedError' })),
      },
    })
    vi.stubGlobal('MediaRecorder', class {})
    renderRoute(THREAD)
    await userEvent.click(await screen.findByRole('button', { name: 'Hỏi bằng giọng nói' }))
    // Lần đầu: lời giải thích trước khi trình duyệt hỏi quyền.
    await userEvent.click(await screen.findByRole('button', { name: 'Cho phép' }))
    expect(await screen.findByText(/Trình duyệt đang chặn micro/)).toBeInTheDocument()
    expect(screen.getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })).toBeEnabled()
    vi.unstubAllGlobals()
  })
})

describe('flashcard', () => {
  const cards = [
    { front: 'Dấu hiệu thì HTHT?', back: 'already, yet, since, for', citation: 1 },
    { front: 'Cấu trúc?', back: 'have/has + V3' },
  ]

  function renderDeck() {
    return render(
      <AppProviders queryClient={createQueryClient()}>
        <FlashcardDeck deckId="deck-1" cards={cards} />
      </AppProviders>,
    )
  }

  it('lật bằng Space/Enter, xoay 3D khi không giảm chuyển động', async () => {
    renderDeck()
    const card = screen.getByRole('button', { name: /Mặt trước: Dấu hiệu thì HTHT\?/ })
    expect(card).toHaveAttribute('data-motion', 'rotate')
    card.focus()
    await userEvent.keyboard(' ')
    expect(card).toHaveAttribute('aria-pressed', 'true')
    expect(card).toHaveAccessibleName(/Mặt sau: already, yet/)
    await userEvent.keyboard('{Enter}')
    expect(card).toHaveAttribute('aria-pressed', 'false')
    await userEvent.keyboard('2')
    expect(screen.getByText('Đã nhớ 1 · Chưa nhớ 0 · Còn 1')).toBeInTheDocument()
  })

  it('prefers-reduced-motion ⇒ không xoay 3D (crossfade)', () => {
    vi.spyOn(window, 'matchMedia').mockImplementation(
      (query: string) =>
        ({
          matches: query.includes('prefers-reduced-motion'),
          media: query,
          onchange: null,
          addEventListener: () => {},
          removeEventListener: () => {},
          addListener: () => {},
          removeListener: () => {},
          dispatchEvent: () => false,
        }) as MediaQueryList,
    )
    renderDeck()
    const card = screen.getByRole('button', { name: /Mặt trước/ })
    expect(card).toHaveAttribute('data-motion', 'fade')
    expect(card.className).not.toMatch(/preserve-3d/)
  })
})

describe('quiz', () => {
  it('chấm theo phản hồi server, không lộ đáp án trước khi nộp', async () => {
    signInStudent()
    mockAiBasics()
    let submitted: unknown
    server.use(
      http.get(apiUrl('/api/ai/study-items/q1'), () =>
        HttpResponse.json({
          id: 'q1',
          kind: 'Quiz',
          title: 'Đạo hàm cơ bản',
          bookingId: null,
          sharedWithBooking: true,
          isMine: false,
          sourceDocumentIds: [DOC_ID],
          promptVersion: 'quiz@2',
          model: 'fake',
          createdAt: '2026-11-11T10:00:00Z',
          quiz: {
            questions: [
              {
                question: 'Đạo hàm của 3x² + 2x?',
                options: ['6x + 2', '3x + 2', '6x', 'x³ + x²'],
                correctIndex: null,
                explanation: null,
                citation: 1,
              },
              {
                question: 'Đạo hàm của hằng số?',
                options: ['1', '0', 'x', 'Không xác định'],
                correctIndex: null,
                explanation: null,
                citation: null,
              },
            ],
          },
          flashcards: null,
          summary: null,
          studyPlan: null,
          lastAttempt: null,
        }),
      ),
      http.post(apiUrl('/api/ai/study-items/q1/quiz-attempts'), async ({ request }) => {
        submitted = await request.json()
        return HttpResponse.json({
          id: 'att1',
          studyItemId: 'q1',
          score: 1,
          total: 2,
          answers: [0, 2],
          results: [
            { chosen: 0, correctIndex: 0, correct: true, explanation: 'Quy tắc lũy thừa.' },
            {
              chosen: 2,
              correctIndex: 1,
              correct: false,
              explanation: 'Hằng số có đạo hàm bằng 0.',
            },
          ],
          createdAt: '2026-11-11T10:05:00Z',
        })
      }),
    )
    renderRoute('/tro-giang/on-tap/q1')
    expect(await screen.findByText('Đạo hàm của 3x² + 2x?')).toBeInTheDocument()
    expect(screen.queryByRole('switch')).not.toBeInTheDocument()
    await userEvent.keyboard('1')
    expect(screen.getByRole('radio', { name: /6x \+ 2/ })).toHaveAttribute('aria-checked', 'true')
    expect(screen.queryByText('Đúng')).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Câu tiếp' }))
    await userEvent.click(screen.getByRole('radio', { name: 'x' }))
    await userEvent.click(screen.getByRole('button', { name: 'Nộp bài' }))

    expect(await screen.findByText('1/2 câu đúng')).toBeInTheDocument()
    expect(submitted).toEqual({ answers: [0, 2] })
    expect(screen.getByText('Đúng')).toBeInTheDocument()
    expect(screen.getByText('Sai')).toBeInTheDocument()
    expect(screen.getByText('Đáp án đúng: B. 0')).toBeInTheDocument()
    expect(screen.getByText('Hằng số có đạo hàm bằng 0.')).toBeInTheDocument()
  })
})

describe('gợi ý gia sư', () => {
  it('hiện bộ lọc đã hiểu và lý do phù hợp', async () => {
    signInStudent()
    mockAiBasics()
    server.use(
      http.get(apiUrl('/api/catalog/subjects'), () =>
        HttpResponse.json([{ id: 's-toan', name: 'Toán', slug: 'toan' }]),
      ),
      http.get(apiUrl('/api/catalog/grade-levels'), () =>
        HttpResponse.json([{ id: 'g-thpt', name: 'THPT', slug: 'thpt', sortOrder: 3 }]),
      ),
      http.post(apiUrl('/api/ai/tutor-recommendations'), () =>
        HttpResponse.json({
          filters: {
            subjectId: 's-toan',
            subject: 'Toán',
            gradeLevelId: 'g-thpt',
            gradeLevel: 'THPT',
            mode: 'Online',
            maxHourlyRate: 200000,
            area: null,
          },
          items: [
            {
              tutor: {
                id: 't1',
                fullName: 'Nguyễn Thị Lan',
                avatarUrl: null,
                headline: 'Gia sư Toán THPT',
                hourlyRate: 180000,
                teachingMode: 'Both',
                area: 'Hà Nội',
                yearsOfExperience: 5,
                ratingAverage: 4.8,
                reviewCount: 12,
                subjects: [
                  {
                    subjectId: 's-toan',
                    subjectName: 'Toán',
                    gradeLevelId: 'g-thpt',
                    gradeLevelName: 'THPT',
                  },
                ],
              },
              matchReasons: ['Dạy Toán cấp THPT', 'Dạy được trực tuyến'],
            },
          ],
        }),
      ),
    )
    renderRoute('/tim-gia-su/goi-y')
    await userEvent.type(
      await screen.findByRole('textbox', { name: 'Nhu cầu học' }),
      'Con lớp 10 yếu hình học',
    )
    await userEvent.click(screen.getByRole('button', { name: 'Gợi ý gia sư' }))
    expect(await screen.findByText('Dạy Toán cấp THPT · Dạy được trực tuyến')).toBeInTheDocument()
    expect(screen.getByText('Mình hiểu là:')).toBeInTheDocument()
    expect(screen.getByText('≤ 200.000 ₫')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Nguyễn Thị Lan' })).toHaveAttribute(
      'href',
      '/gia-su/t1',
    )
    const detailed = screen.getAllByRole('link', { name: 'Dùng bộ lọc chi tiết' })[0]!
    expect(detailed.getAttribute('href')).toMatch(/mon=toan/)
  })
})
