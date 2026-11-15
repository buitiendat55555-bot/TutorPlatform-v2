import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import type { components } from '@/api/generated/schema'
import { fakeHub, fakeHubFactory, hubException, type FakeHub } from '@/lib/realtime/FakeHub'
import { hubManager } from '@/lib/realtime/hubManager'
import { studentUser, tutorUser } from '@/test/fixtures/auth'
import { signInStudent } from '@/test/fixtures/booking'
import {
  conversation,
  CONVERSATION_ID,
  message,
  paged,
  TUTOR_PROFILE_ID,
} from '@/test/fixtures/chat'
import { tutorProfile } from '@/test/fixtures/tutors'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

type Message = components['schemas']['MessageDto']
type SendBody = components['schemas']['SendMessageRequest']

const THREAD = `/tin-nhan/${CONVERSATION_ID}`

function mockChat(
  opts: {
    conversations?: ReturnType<typeof conversation>[]
    pages?: { items: Message[]; hasMore: boolean; nextBefore: string | null }[]
  } = {},
) {
  const messageRequests: URLSearchParams[] = []
  const pages = opts.pages ?? [
    {
      items: [
        message({
          id: 'm2',
          senderId: tutorUser.id,
          content: 'Cô gửi đề nhé',
          sentAt: '2026-11-11T12:02:00Z',
        }),
        message(),
      ],
      hasMore: false,
      nextBefore: null,
    },
  ]
  server.use(
    http.get(apiUrl('/api/conversations'), () =>
      HttpResponse.json(paged(opts.conversations ?? [conversation()])),
    ),
    http.get(apiUrl('/api/conversations/:id/messages'), ({ request }) => {
      const params = new URL(request.url).searchParams
      messageRequests.push(params)
      const before = params.get('before')
      const page = before ? pages.find((_, i) => pages[i - 1]?.nextBefore === before) : pages[0]
      return HttpResponse.json(page ?? { items: [], hasMore: false, nextBefore: null })
    }),
    http.post(apiUrl('/api/conversations/:id/read'), () =>
      HttpResponse.json({
        conversationId: CONVERSATION_ID,
        userId: studentUser.id,
        lastReadAt: null,
      }),
    ),
  )
  return { messageRequests }
}

async function connectedHub(): Promise<FakeHub> {
  await waitFor(() => expect(hubManager.isConnected('chat')).toBe(true))
  return fakeHub('chat')
}

const log = () => screen.getByRole('log')

describe('Trang tin nhắn', () => {
  it('danh sách hội thoại; rỗng ⇒ gợi ý tìm gia sư; lỗi ⇒ thử lại', async () => {
    signInStudent()
    let mode: 'error' | 'empty' | 'data' = 'error'
    server.use(
      http.get(apiUrl('/api/conversations'), () =>
        mode === 'error'
          ? problem(500)
          : HttpResponse.json(paged(mode === 'empty' ? [] : [conversation()])),
      ),
    )
    renderRoute('/tin-nhan')
    expect(await screen.findByText('Chưa tải được hội thoại')).toBeInTheDocument()
    mode = 'empty'
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByText('Chưa có tin nhắn nào')).toBeInTheDocument()
    expect(
      within(screen.getByRole('main')).getByRole('link', { name: 'Tìm gia sư' }),
    ).toBeInTheDocument()
  })

  it('hub chat chỉ mở ở màn tin nhắn', async () => {
    signInStudent()
    mockChat()
    server.use(http.get(apiUrl('/api/bookings'), () => HttpResponse.json(paged([]))))
    const { router } = renderRoute('/hoc-vien/lich-hoc')
    await screen.findByRole('heading', { level: 1, name: 'Lịch học' })
    expect(hubManager.getStatus('chat')).toBe('idle')
    await act(() => router.navigate('/tin-nhan'))
    await connectedHub()
  })

  it('mở hội thoại: hiện lịch sử theo thời gian, đánh dấu đã đọc tin mới nhất qua hub', async () => {
    signInStudent()
    mockChat()
    renderRoute(THREAD)
    const hub = await connectedHub()
    const items = await within(await screen.findByRole('log')).findAllByText(
      /Em chào cô|Cô gửi đề nhé/,
    )
    expect(items.map((i) => i.textContent)).toEqual(['Em chào cô', 'Cô gửi đề nhé'])
    await waitFor(() => expect(hub.calls('MarkRead')).toHaveLength(1))
    expect(hub.calls('MarkRead')[0]!.args).toEqual([CONVERSATION_ID, 'm2'])
  })

  it('avatarUrl người dùng ⇒ ảnh thật (tải kèm token) ở danh sách và đầu hội thoại', async () => {
    signInStudent()
    const avatar = `/api/users/${tutorUser.id}/avatar?v=1`
    const auth: (string | null)[] = []
    mockChat({
      conversations: [
        conversation({
          counterpart: { ...conversation().counterpart, avatarUrl: avatar },
        }),
      ],
    })
    server.use(
      http.get(apiUrl(`/api/users/${tutorUser.id}/avatar`), ({ request }) => {
        auth.push(request.headers.get('authorization'))
        return HttpResponse.arrayBuffer(new Uint8Array([137, 80, 78, 71]).buffer, {
          headers: { 'Content-Type': 'image/png' },
        })
      }),
    )
    renderRoute(THREAD)
    const nav = await screen.findByRole('navigation', { name: 'Danh sách hội thoại' })
    await waitFor(() => expect(nav.querySelector('img')?.getAttribute('src')).toMatch(/^blob:/))
    const header = (
      await screen.findByRole('heading', { level: 2, name: tutorUser.fullName })
    ).closest('header')!
    await waitFor(() => expect(header.querySelector('img')?.getAttribute('src')).toMatch(/^blob:/))
    // Hai nơi dùng chung một lần tải (cache theo đường dẫn), luôn có Bearer, không token trên URL.
    expect(auth).toHaveLength(1)
    expect(auth[0]).toMatch(/^Bearer /)
  })

  it('ảnh đại diện 404 ⇒ rơi về chân dung vẽ tay', async () => {
    signInStudent()
    mockChat({
      conversations: [
        conversation({
          counterpart: {
            ...conversation().counterpart,
            avatarUrl: `/api/users/${tutorUser.id}/avatar?v=gone`,
          },
        }),
      ],
    })
    let calls = 0
    server.use(
      http.get(apiUrl(`/api/users/${tutorUser.id}/avatar`), () => {
        calls++
        return problem(404)
      }),
    )
    renderRoute(THREAD)
    const nav = await screen.findByRole('navigation', { name: 'Danh sách hội thoại' })
    await waitFor(() => expect(calls).toBe(1))
    await new Promise((r) => setTimeout(r, 20))
    expect(nav.querySelector('img')).toBeNull()
    expect(nav.querySelector('svg')).not.toBeNull()
  })

  it('gửi tin: hiện "Đang gửi…" rồi thay bằng bản server, không trùng khi nhận lại MessageReceived', async () => {
    signInStudent()
    mockChat()
    renderRoute(THREAD)
    const hub = await connectedHub()
    let resolve!: (m: Message) => void
    hub.invokeImpl = (method, _id, body) => {
      if (method !== 'SendMessage') return undefined
      return new Promise<Message>((r) => {
        resolve = r
        void body
      })
    }
    const input = await screen.findByLabelText('Tin nhắn cho Nguyễn Thị Lan')
    await userEvent.type(input, 'Cô ơi tối nay học được không?{Enter}')
    expect(await screen.findByText('Đang gửi…')).toBeInTheDocument()

    const body = hub.calls('SendMessage')[0]!.args[1] as SendBody
    expect(body).toMatchObject({ type: 'Text', content: 'Cô ơi tối nay học được không?' })
    expect(body.clientMessageId).toBeTruthy()

    const saved = message({
      id: 'm3',
      content: 'Cô ơi tối nay học được không?',
      sentAt: '2026-11-11T12:10:00Z',
      clientMessageId: body.clientMessageId,
    })
    // Sự kiện tới trước kết quả invoke (cả hai phía đều nhận MessageReceived).
    act(() => hub.emit('MessageReceived', saved))
    await act(async () => resolve(saved))

    await waitFor(() => expect(screen.queryByText('Đang gửi…')).not.toBeInTheDocument())
    expect(within(log()).getAllByText('Cô ơi tối nay học được không?')).toHaveLength(1)
    expect(input).toHaveValue('')
  })

  it('Shift+Enter xuống dòng, không gửi', async () => {
    signInStudent()
    mockChat()
    renderRoute(THREAD)
    const hub = await connectedHub()
    const input = await screen.findByLabelText('Tin nhắn cho Nguyễn Thị Lan')
    await userEvent.type(input, 'Dòng 1{Shift>}{Enter}{/Shift}Dòng 2')
    expect(input).toHaveValue('Dòng 1\nDòng 2')
    expect(hub.calls('SendMessage')).toHaveLength(0)
  })

  it('tin đến qua hub được chèn theo sentAt', async () => {
    signInStudent()
    mockChat()
    renderRoute(THREAD)
    const hub = await connectedHub()
    await within(await screen.findByRole('log')).findByText('Cô gửi đề nhé')
    act(() =>
      hub.emit(
        'MessageReceived',
        message({
          id: 'late',
          senderId: tutorUser.id,
          content: 'Tin commit muộn',
          sentAt: '2026-11-11T12:01:00Z',
        }),
      ),
    )
    const texts = await within(log()).findAllByText(/Em chào cô|Tin commit muộn|Cô gửi đề nhé/)
    expect(texts.map((t) => t.textContent)).toEqual([
      'Em chào cô',
      'Tin commit muộn',
      'Cô gửi đề nhé',
    ])
  })

  it('cuộn lên tải thêm bằng con trỏ before', async () => {
    signInStudent()
    const { messageRequests } = mockChat({
      pages: [
        { items: [message({ id: 'm5', content: 'Tin mới' })], hasMore: true, nextBefore: 'm5' },
        {
          items: [message({ id: 'm0', content: 'Tin cũ nhất', sentAt: '2026-11-10T08:00:00Z' })],
          hasMore: false,
          nextBefore: null,
        },
      ],
    })
    renderRoute(THREAD)
    await userEvent.click(await screen.findByRole('button', { name: 'Xem tin cũ hơn' }))
    expect(await screen.findByText('Tin cũ nhất')).toBeInTheDocument()
    expect(messageRequests.at(-1)?.get('before')).toBe('m5')
    expect(screen.getByText('Đầu cuộc trò chuyện')).toBeInTheDocument()
  })

  it('đang gõ có throttle; đối phương gõ ⇒ "… đang nhập…"', async () => {
    signInStudent()
    mockChat()
    renderRoute(THREAD)
    const hub = await connectedHub()
    const input = await screen.findByLabelText('Tin nhắn cho Nguyễn Thị Lan')
    await userEvent.type(input, 'xin chao co')
    expect(hub.calls('Typing').filter((c) => c.args[1] === true)).toHaveLength(1)

    act(() =>
      hub.emit('TypingChanged', {
        conversationId: CONVERSATION_ID,
        userId: tutorUser.id,
        isTyping: true,
      }),
    )
    expect(await screen.findByText('Nguyễn Thị Lan đang nhập…')).toBeInTheDocument()
    act(() =>
      hub.emit('TypingChanged', {
        conversationId: CONVERSATION_ID,
        userId: tutorUser.id,
        isTyping: false,
      }),
    )
    await waitFor(() =>
      expect(screen.queryByText('Nguyễn Thị Lan đang nhập…')).not.toBeInTheDocument(),
    )
  })

  it('nội dung HTML hiển thị dạng chữ; chỉ link http(s) thành thẻ a an toàn', async () => {
    signInStudent()
    mockChat({
      pages: [
        {
          items: [
            message({ id: 'x1', content: '<img src=x onerror=alert(1)>' }),
            message({
              id: 'x2',
              content: 'javascript:alert(1) và https://vidu.vn/de',
              sentAt: '2026-11-11T12:01:00Z',
            }),
          ],
          hasMore: false,
          nextBefore: null,
        },
      ],
    })
    renderRoute(THREAD)
    expect(await screen.findByText('<img src=x onerror=alert(1)>')).toBeInTheDocument()
    expect(document.querySelector('img[src="x"]')).toBeNull()
    const links = within(log()).getAllByRole('link')
    expect(links).toHaveLength(1)
    expect(links[0]).toHaveAttribute('href', 'https://vidu.vn/de')
    expect(links[0]).toHaveAttribute('rel', 'noopener noreferrer nofollow')
  })

  it('đối phương đã đọc ⇒ "Đã xem" dưới tin của mình', async () => {
    signInStudent()
    mockChat({ pages: [{ items: [message()], hasMore: false, nextBefore: null }] })
    renderRoute(THREAD)
    const hub = await connectedHub()
    await screen.findByText('Em chào cô')
    act(() =>
      hub.emit('ConversationRead', {
        conversationId: CONVERSATION_ID,
        userId: tutorUser.id,
        lastReadAt: '2026-11-11T12:30:00Z',
      }),
    )
    expect(await screen.findByText('Đã xem')).toBeInTheDocument()
  })

  it('lỗi hub (quá nhanh) ⇒ tin "Chưa gửi được" với câu tiếng Việt + Thử lại', async () => {
    signInStudent()
    mockChat()
    renderRoute(THREAD)
    const hub = await connectedHub()
    hub.invokeImpl = (method) => {
      if (method === 'SendMessage') throw hubException('chat.rate_limited')
      return undefined
    }
    await userEvent.type(await screen.findByLabelText('Tin nhắn cho Nguyễn Thị Lan'), 'Alo{Enter}')
    expect(
      await screen.findByText('Bạn gửi quá nhanh. Chờ một chút rồi gửi tiếp.'),
    ).toBeInTheDocument()

    hub.invokeImpl = (method, _id, body) =>
      method === 'SendMessage'
        ? message({
            id: 'ok',
            content: 'Alo',
            clientMessageId: (body as SendBody).clientMessageId,
            sentAt: '2026-11-11T12:20:00Z',
          })
        : undefined
    await userEvent.click(screen.getByRole('button', { name: 'Thử lại' }))
    await waitFor(() => expect(screen.queryByText(/Bạn gửi quá nhanh/)).not.toBeInTheDocument())
    expect(within(log()).getByText('Alo')).toBeInTheDocument()
  })

  it('hub chưa kết nối ⇒ gửi qua REST và hiện dải "Đang kết nối lại…"', async () => {
    hubManager.setFactory((name, opts) => {
      const hub = fakeHubFactory(name, opts) as FakeHub
      if (name === 'chat') hub.startImpl = () => Promise.reject(new Error('Failed to fetch'))
      return hub
    })
    signInStudent()
    mockChat()
    const posted: SendBody[] = []
    server.use(
      http.post(apiUrl('/api/conversations/:id/messages'), async ({ request }) => {
        const body = (await request.json()) as SendBody
        posted.push(body)
        return HttpResponse.json(
          message({
            id: 'rest',
            content: body.content,
            clientMessageId: body.clientMessageId,
            sentAt: '2026-11-11T12:30:00Z',
          }),
          { status: 201 },
        )
      }),
    )
    renderRoute(THREAD)
    expect(await screen.findByText('Đang kết nối lại… Tin nhắn vẫn gửi được.')).toBeInTheDocument()
    await userEvent.type(
      await screen.findByLabelText('Tin nhắn cho Nguyễn Thị Lan'),
      'Gửi qua REST{Enter}',
    )
    await waitFor(() => expect(posted).toHaveLength(1))
    expect(await within(log()).findByText('Gửi qua REST')).toBeInTheDocument()
    hubManager.setFactory(fakeHubFactory)
  })

  it('nối lại hub ⇒ tải lại lịch sử để lấp khoảng hở', async () => {
    signInStudent()
    const { messageRequests } = mockChat()
    renderRoute(THREAD)
    const hub = await connectedHub()
    await screen.findByText('Cô gửi đề nhé')
    const before = messageRequests.length
    act(() => {
      hub.simulateReconnecting()
      hub.simulateReconnected()
    })
    await waitFor(() => expect(messageRequests.length).toBeGreaterThan(before))
  })

  it('rời màn tin nhắn rồi quay lại ⇒ tải lại lịch sử (tin đến lúc hub chat đóng không bị thiếu)', async () => {
    signInStudent()
    let items = [message()]
    server.use(http.get(apiUrl('/api/bookings'), () => HttpResponse.json(paged([]))))
    mockChat()
    server.use(
      http.get(apiUrl('/api/conversations/:id/messages'), () =>
        HttpResponse.json({ items, hasMore: false, nextBefore: null }),
      ),
    )
    const { router } = renderRoute(THREAD)
    await connectedHub()
    expect(
      await within(await screen.findByRole('log')).findByText('Em chào cô'),
    ).toBeInTheDocument()

    await act(() => router.navigate('/hoc-vien/lich-hoc'))
    await screen.findByRole('heading', { level: 1, name: 'Lịch học' })
    // Tin mới tới khi đang ở trang khác (hub chat đã nhả, không nhận MessageReceived).
    items = [
      message({
        id: 'm9',
        senderId: tutorUser.id,
        content: 'Tin lúc vắng mặt',
        sentAt: '2026-11-11T13:00:00Z',
      }),
      ...items,
    ]
    await act(() => router.navigate(THREAD))
    expect(
      await within(await screen.findByRole('log')).findByText('Tin lúc vắng mặt'),
    ).toBeInTheDocument()
  })

  it('thông báo NewMessage ⇒ làm mới lịch sử của đúng hội thoại', async () => {
    signInStudent()
    const { messageRequests } = mockChat()
    const { queryClient } = renderRoute(THREAD)
    await connectedHub()
    await within(await screen.findByRole('log')).findByText('Cô gửi đề nhé')
    const before = messageRequests.length
    act(() =>
      fakeHub('notifications').emit('NotificationReceived', {
        id: 'n-msg',
        type: 'NewMessage',
        title: 'Lan gửi 1 tin nhắn',
        body: 'Cô gửi đề nhé',
        data: { conversationId: CONVERSATION_ID },
        createdAt: '2026-11-11T12:05:00Z',
        readAt: null,
        isRead: false,
        updatedAt: '2026-11-11T12:05:00Z',
      }),
    )
    await waitFor(() => expect(messageRequests.length).toBeGreaterThan(before))
    expect(queryClient.getQueryState(['conversations', 'messages', CONVERSATION_ID])).toBeDefined()
  })

  describe('đính kèm', () => {
    const created: string[] = []
    const origCreate = URL.createObjectURL
    const origRevoke = URL.revokeObjectURL
    beforeEach(() => {
      URL.createObjectURL = () => {
        const url = `blob:test/${created.length}`
        created.push(url)
        return url
      }
      URL.revokeObjectURL = () => {}
    })
    afterEach(() => {
      URL.createObjectURL = origCreate
      URL.revokeObjectURL = origRevoke
    })

    it('ảnh tải bằng blob có token (không đặt token lên URL)', async () => {
      signInStudent()
      let auth: string | null = null
      let url = ''
      mockChat({
        pages: [
          {
            items: [
              message({
                id: 'img',
                type: 'Image',
                content: null,
                attachment: {
                  id: 'att1',
                  fileName: 'bai-tap.png',
                  contentType: 'image/png',
                  sizeBytes: 2048,
                  isImage: true,
                },
              }),
            ],
            hasMore: false,
            nextBefore: null,
          },
        ],
      })
      server.use(
        http.get(apiUrl('/api/conversations/:id/attachments/:att'), ({ request }) => {
          auth = request.headers.get('Authorization')
          url = request.url
          return new HttpResponse(new Blob(['png']), { headers: { 'Content-Type': 'image/png' } })
        }),
      )
      renderRoute(THREAD)
      const button = await screen.findByRole('button', { name: 'Xem ảnh bai-tap.png' })
      expect(within(button).getByRole('presentation', { hidden: true })).toHaveAttribute(
        'src',
        expect.stringMatching(/^blob:/),
      )
      expect(auth).toMatch(/^Bearer /)
      expect(url).not.toMatch(/token/i)
    })

    it('tệp vượt hạn mức (429) ⇒ thông điệp hạn mức', async () => {
      signInStudent()
      mockChat()
      server.use(
        http.post(apiUrl('/api/conversations/:id/attachments'), () =>
          problem(429, 'chat.attachment_quota_exceeded'),
        ),
      )
      renderRoute(THREAD)
      await connectedHub()
      // Chờ khung soạn tin render xong (hub có thể kết nối trước khi hội thoại hiện ra).
      await screen.findByLabelText('Tin nhắn cho Nguyễn Thị Lan')
      const input = document.querySelector('input[type="file"]') as HTMLInputElement
      await userEvent.upload(input, new File(['pdf'], 'de-thi.pdf', { type: 'application/pdf' }))
      await userEvent.click(screen.getByRole('button', { name: 'Gửi' }))
      expect(await screen.findByText(/vượt hạn mức tải tệp/)).toBeInTheDocument()
    })
  })
})

describe('Mở hội thoại từ hồ sơ gia sư', () => {
  it('học viên bấm "Nhắn tin" ⇒ POST /api/conversations rồi vào hội thoại', async () => {
    signInStudent()
    let body: unknown
    server.use(
      http.get(apiUrl(`/api/tutors/${TUTOR_PROFILE_ID}`), () =>
        HttpResponse.json(tutorProfile({ id: TUTOR_PROFILE_ID })),
      ),
      http.get(apiUrl(`/api/tutors/${TUTOR_PROFILE_ID}/reviews`), () =>
        HttpResponse.json(paged([])),
      ),
      http.post(apiUrl('/api/conversations'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(conversation(), { status: 201 })
      }),
    )
    mockChat()
    const { router } = renderRoute(`/gia-su/${TUTOR_PROFILE_ID}`)
    const buttons = await screen.findAllByRole('button', { name: 'Nhắn tin hỏi trước' })
    await userEvent.click(buttons[0]!)
    await waitFor(() => expect(router.state.location.pathname).toBe(THREAD))
    expect(body).toEqual({ tutorId: TUTOR_PROFILE_ID, studentId: null })
  })
})
