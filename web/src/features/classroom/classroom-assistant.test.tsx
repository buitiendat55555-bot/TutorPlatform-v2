import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import type { components } from '@/api/generated/schema'
import { hubManager } from '@/lib/realtime/hubManager'
import { fakeHub } from '@/lib/realtime/FakeHub'
import { tutorUser } from '@/test/fixtures/auth'
import { controlledSse, conversation, CONV_ID, mockAiBasics } from '@/test/fixtures/ai'
import { signInStudent } from '@/test/fixtures/booking'
import { recordingCtx } from '@/test/canvas'
import { apiUrl, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

type Session = components['schemas']['ClassroomSessionDto']

const SESSION_ID = '66666666-6666-4666-8666-666666666666'
const BOOKING_ID = '55555555-5555-4555-8555-555555555555'
const PATH = `/phong-hoc/${SESSION_ID}`

function classroom(): Session {
  const now = Date.now()
  return {
    sessionId: SESSION_ID,
    bookingId: BOOKING_ID,
    subjectName: 'Toán',
    startsAt: new Date(now + 5 * 60_000).toISOString(),
    endsAt: new Date(now + 95 * 60_000).toISOString(),
    myRole: 'Student',
    counterpart: { id: tutorUser.id, fullName: tutorUser.fullName },
    iceServers: [],
    fallbackMeetingUrl: null,
    canJoinFrom: new Date(now - 10 * 60_000).toISOString(),
    canJoinUntil: new Date(now + 125 * 60_000).toISOString(),
    canJoinNow: true,
    isGroup: false,
    capacity: 1,
  }
}

const origGetContext = HTMLCanvasElement.prototype.getContext
const origMatchMedia = window.matchMedia
beforeEach(() => {
  const canvas = recordingCtx()
  HTMLCanvasElement.prototype.getContext = (() =>
    canvas.ctx) as unknown as typeof HTMLCanvasElement.prototype.getContext
  server.use(
    http.get(apiUrl(`/api/classroom/sessions/${SESSION_ID}`), () => HttpResponse.json(classroom())),
  )
})
afterEach(() => {
  HTMLCanvasElement.prototype.getContext = origGetContext
  window.matchMedia = origMatchMedia
})

/** Giả lập màn rộng (≥ 1024px) cho `useMediaQuery`. */
function wideScreen() {
  window.matchMedia = ((query: string) => ({
    matches: query.includes('min-width: 1024px') || query.includes('min-width: 768px'),
    media: query,
    onchange: null,
    addEventListener: () => {},
    removeEventListener: () => {},
    addListener: () => {},
    removeListener: () => {},
    dispatchEvent: () => false,
  })) as typeof window.matchMedia
}

async function enterRoom() {
  renderRoute(PATH)
  const join = await screen.findByRole('button', { name: 'Vào lớp' })
  await waitFor(() => expect(join).toBeEnabled())
  await userEvent.click(join)
  await waitFor(() => expect(hubManager.isConnected('classroom')).toBe(true))
  return fakeHub('classroom')
}

describe('Phòng học — ngăn trợ giảng', () => {
  it('màn hẹp: bottom sheet, tạo hội thoại riêng gắn bookingId, không gửi qua hub; đóng ⇒ huỷ luồng', async () => {
    signInStudent()
    mockAiBasics({ conversations: [] })
    const sse = controlledSse()
    let created: unknown
    let asked: unknown
    server.use(
      http.post(apiUrl('/api/ai/conversations'), async ({ request }) => {
        created = await request.json()
        return HttpResponse.json(conversation({ bookingId: BOOKING_ID }), { status: 201 })
      }),
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), async ({ request }) => {
        asked = await request.json()
        return sse.response()
      }),
    )
    const hub = await enterRoom()

    const open = screen.getByRole('button', { name: 'Mở trợ giảng của buổi này' })
    expect(open).toHaveAttribute('aria-expanded', 'false')
    await userEvent.click(open)
    const sheet = await screen.findByRole('dialog', { name: 'Trợ giảng · Buổi này' })
    expect(within(sheet).getByText(/Chỉ bạn thấy/)).toBeInTheDocument()
    expect(
      within(sheet).getByText('Trợ giảng AI · tự động lọc nội dung không phù hợp'),
    ).toBeInTheDocument()

    const input = within(sheet).getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' })
    await waitFor(() => expect(input).toHaveFocus())
    await userEvent.type(input, 'Đạo hàm của x² là gì?')
    await userEvent.click(within(sheet).getByRole('button', { name: 'Gửi' }))

    await waitFor(() => expect(asked).toMatchObject({ content: 'Đạo hàm của x² là gì?' }))
    expect(created).toMatchObject({ bookingId: BOOKING_ID })
    act(() => {
      sse.send('meta', {
        mode: 'Hint',
        grounded: false,
        userMessageId: 'u1',
        assistantMessageId: 'a1',
      })
      sse.send('delta', { text: 'Thử viết định nghĩa' })
    })
    expect(await within(sheet).findByText(/Thử viết định nghĩa/)).toBeInTheDocument()
    expect(within(sheet).getByRole('button', { name: 'Dừng' })).toBeInTheDocument()

    // Câu hỏi không đi qua hub phòng học (đối phương không thấy).
    const methods = hub.invocations.map((i) => i.method)
    expect(methods.every((m) => ['JoinSession', 'LeaveSession'].includes(m))).toBe(true)

    await userEvent.keyboard('{Escape}')
    await waitFor(() =>
      expect(
        screen.queryByRole('dialog', { name: 'Trợ giảng · Buổi này' }),
      ).not.toBeInTheDocument(),
    )
    await waitFor(() => expect(sse.state.cancelled).toBe(true))
    expect(open).toHaveAttribute('aria-expanded', 'false')
  })

  it('màn rộng: ngăn phải thay cột video, dùng lại hội thoại cũ của buổi; ✕ đóng và trả focus', async () => {
    wideScreen()
    signInStudent()
    mockAiBasics({
      conversations: [
        conversation({ id: 'other', bookingId: null }),
        conversation({ bookingId: BOOKING_ID }),
      ],
    })
    let messagesFor = ''
    server.use(
      http.get(apiUrl('/api/ai/conversations/:id/messages'), ({ params }) => {
        messagesFor = String(params.id)
        if (params.id !== CONV_ID) return HttpResponse.json({ items: [], nextBefore: null })
        return HttpResponse.json({
          items: [
            {
              id: 'u0',
              role: 'User',
              mode: 'Hint',
              content: 'Câu hỏi cũ của buổi',
              status: 'Completed',
              citations: [],
              promptVersion: null,
              model: null,
              ttftMs: null,
              createdAt: '2026-11-10T10:00:00Z',
            },
          ],
          nextBefore: null,
        })
      }),
    )
    await enterRoom()
    const open = screen.getByRole('button', { name: 'Mở trợ giảng của buổi này' })
    await userEvent.click(open)

    const panel = await screen.findByRole('complementary', { name: 'Trợ giảng · Buổi này' })
    expect(open).toHaveAttribute('aria-expanded', 'true')
    expect(await within(panel).findByText('Câu hỏi cũ của buổi')).toBeInTheDocument()
    expect(messagesFor).toBe(CONV_ID)
    // Không phải hộp thoại modal: bảng trắng vẫn dùng được.
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
    expect(screen.getByTestId('board-input')).toBeInTheDocument()

    await userEvent.click(within(panel).getByRole('button', { name: 'Đóng trợ giảng' }))
    expect(screen.queryByRole('complementary', { name: 'Trợ giảng · Buổi này' })).toBeNull()
    expect(open).toHaveFocus()
  })

  it('trả lời xong trước khi lần tải lịch sử đầu tiên về ⇒ mở lại ngăn vẫn thấy câu vừa hỏi', async () => {
    wideScreen()
    signInStudent()
    mockAiBasics({ conversations: [conversation({ bookingId: BOOKING_ID })] })
    const sse = controlledSse()
    const question = 'Đạo hàm của x² là gì?'
    let saved = false
    let reads = 0
    let releaseFirst = () => {}
    const firstRead = new Promise<void>((resolve) => (releaseFirst = resolve))
    const message = (id: string, role: 'User' | 'Assistant', content: string) => ({
      id,
      role,
      mode: 'Hint',
      content,
      status: 'Completed',
      citations: [],
      promptVersion: null,
      model: null,
      ttftMs: null,
      createdAt: role === 'User' ? '2026-11-10T10:00:00Z' : '2026-11-10T10:00:01Z',
    })
    server.use(
      http.get(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), async () => {
        // Máy chủ đọc CSDL trước khi có câu hỏi, nhưng phản hồi về trễ.
        const items = saved
          ? [message('u1', 'User', question), message('a1', 'Assistant', 'Bằng 2x.')]
          : []
        if (++reads === 1) await firstRead
        return HttpResponse.json({ items, nextBefore: null })
      }),
      http.post(apiUrl(`/api/ai/conversations/${CONV_ID}/messages`), () => sse.response()),
    )
    await enterRoom()
    const open = screen.getByRole('button', { name: 'Mở trợ giảng của buổi này' })
    await userEvent.click(open)
    const panel = await screen.findByRole('complementary', { name: 'Trợ giảng · Buổi này' })
    await waitFor(() => expect(reads).toBe(1))

    await userEvent.type(
      within(panel).getByRole('textbox', { name: 'Câu hỏi cho trợ giảng' }),
      question,
    )
    await userEvent.click(within(panel).getByRole('button', { name: 'Gửi' }))
    await within(panel).findByRole('button', { name: 'Dừng' })
    saved = true
    act(() => {
      sse.send('meta', {
        mode: 'Hint',
        grounded: false,
        userMessageId: 'u1',
        assistantMessageId: 'a1',
      })
      sse.send('delta', { text: 'Bằng 2x.' })
      sse.send('done', { status: 'Completed', citationsUsed: [] })
      sse.close()
    })
    await within(panel).findByRole('button', { name: 'Gửi' })
    releaseFirst()
    expect(await within(panel).findByText(question)).toBeInTheDocument()

    await userEvent.click(within(panel).getByRole('button', { name: 'Đóng trợ giảng' }))
    await userEvent.click(open)
    const reopened = await screen.findByRole('complementary', { name: 'Trợ giảng · Buổi này' })
    expect(await within(reopened).findByText(question)).toBeInTheDocument()
  })
})
