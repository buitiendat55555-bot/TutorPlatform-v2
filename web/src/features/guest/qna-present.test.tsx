import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import { FakeHub, hubException } from '@/lib/realtime/FakeHub'
import { apiUrl, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { guestJoinUrl, normalizeQuestion, setGuestHubFactory } from './api'
import type { GuestJoined, GuestPresenter, GuestRoom, LiveQuiz, Qna } from './types'

const GUEST = '99999999-9999-4999-8999-999999999999'
const iso = (offsetMs: number) => new Date(Date.now() + offsetMs).toISOString()
const expiresAt = iso(30 * 60_000)

const joined: GuestJoined = {
  token: 'tok-123',
  guestId: GUEST,
  name: 'Cô Lan',
  sessionId: 's1',
  title: 'Toán 9',
  subjectName: 'Toán',
  tutorName: 'Trần Minh Khoa',
  expiresAt,
}

const presenter: GuestPresenter = {
  token: 'present-1',
  sessionId: 's1',
  code: '123456',
  title: 'Toán 9 — Vi-ét',
  subjectName: 'Toán',
  tutorName: 'Trần Minh Khoa',
  expiresAt,
}

const qna = (questions: Partial<Qna['questions'][number]>[]): Qna => ({
  sessionId: 's1',
  questions: questions.map((q, i) => ({
    id: `q${i + 1}`,
    text: `Câu hỏi ${i + 1}?`,
    likes: 0,
    answered: false,
    fromGuest: false,
    createdAt: iso(-i * 1000),
    ...q,
  })),
})

const room = (over: Partial<GuestRoom> = {}): GuestRoom => ({
  guestId: GUEST,
  name: 'Cô Lan',
  sessionId: 's1',
  title: 'Toán 9',
  subjectName: 'Toán',
  tutorName: 'Trần Minh Khoa',
  expiresAt,
  liveQuiz: null,
  ...over,
})

let hub: FakeHub
let hubUrl = ''

beforeEach(() => {
  localStorage.clear()
  hub = new FakeHub('classroom')
  hubUrl = ''
  setGuestHubFactory((url) => {
    hubUrl = url
    return hub
  })
})

afterEach(() => setGuestHubFactory(null))

describe('Hỏi đáp ẩn danh (khách)', () => {
  it('gửi câu hỏi, thích để đẩy lên, nhận danh sách mới trực tiếp', async () => {
    localStorage.setItem('tp.guest.123456', JSON.stringify(joined))
    const start = qna([{ text: 'Vì sao Δ < 0 thì vô nghiệm?', likes: 2 }])
    hub.invokeImpl = (method, ...args) => {
      if (method === 'Join') return room({ qna: { qna: start, liked: [] } })
      if (method === 'AskQuestion')
        return qna([
          { text: 'Vì sao Δ < 0 thì vô nghiệm?', likes: 2 },
          { text: args[0] as string, fromGuest: true },
        ])
      if (method === 'LikeQuestion')
        return {
          qna: qna([
            { text: 'Câu của khách?', fromGuest: true, likes: 3, id: 'q2' },
            { text: 'Vì sao Δ < 0 thì vô nghiệm?', likes: 2, id: 'q1' },
          ]),
          liked: ['q2'],
        }
      return undefined
    }
    const user = userEvent.setup()
    renderRoute('/khach/123456')

    const section = await screen.findByRole('region', { name: 'Hỏi đáp ẩn danh' })
    expect(await within(section).findByText('Vì sao Δ < 0 thì vô nghiệm?')).toBeInTheDocument()

    // Quá ngắn ⇒ báo lỗi, không gọi hub.
    await user.type(within(section).getByLabelText('Câu hỏi của bạn'), 'ab')
    await user.click(within(section).getByRole('button', { name: 'Gửi câu hỏi' }))
    expect(within(section).getByRole('alert')).toHaveTextContent('3 đến 200')
    expect(hub.calls('AskQuestion')).toHaveLength(0)

    await user.clear(within(section).getByLabelText('Câu hỏi của bạn'))
    await user.type(within(section).getByLabelText('Câu hỏi của bạn'), '  Câu   của khách? ')
    await user.click(within(section).getByRole('button', { name: 'Gửi câu hỏi' }))
    await waitFor(() => expect(hub.calls('AskQuestion')[0]?.args).toEqual(['Câu của khách?']))
    expect(within(section).getByLabelText('Câu hỏi của bạn')).toHaveValue('')
    expect(within(section).getByText('khách')).toBeInTheDocument()

    await user.click(within(section).getByRole('button', { name: 'Thích câu hỏi: Câu của khách?' }))
    expect(hub.calls('LikeQuestion')[0]?.args).toEqual(['q2', true])
    const liked = await within(section).findByRole('button', {
      name: 'Bỏ thích câu hỏi: Câu của khách?',
    })
    expect(liked).toHaveAttribute('aria-pressed', 'true')

    // Gia sư đánh dấu đã trả lời ⇒ sự kiện tới, hiện "Đã trả lời".
    act(() => hub.emit('GuestQnaChanged', qna([{ text: 'Câu của khách?', answered: true }])))
    expect(await within(section).findByText('Đã trả lời')).toBeInTheDocument()
  })

  it('lỗi gửi quá nhanh hiện thông báo tiếng Việt, giữ nguyên chữ đã nhập', async () => {
    localStorage.setItem('tp.guest.123456', JSON.stringify(joined))
    hub.invokeImpl = (method) => {
      if (method === 'Join') return room()
      if (method === 'AskQuestion') throw hubException('classroom.qna_too_fast')
      return undefined
    }
    const user = userEvent.setup()
    renderRoute('/khach/123456')
    const section = await screen.findByRole('region', { name: 'Hỏi đáp ẩn danh' })
    expect(within(section).getByText(/Chưa có câu hỏi nào/)).toBeInTheDocument()
    await user.type(within(section).getByLabelText('Câu hỏi của bạn'), 'Câu thứ hai?')
    await user.click(within(section).getByRole('button', { name: 'Gửi câu hỏi' }))
    expect(await screen.findByText('Đợi vài giây rồi gửi câu hỏi tiếp nhé.')).toBeInTheDocument()
    expect(within(section).getByLabelText('Câu hỏi của bạn')).toHaveValue('Câu thứ hai?')
  })

  it('chuẩn hoá câu hỏi như backend', () => {
    expect(normalizeQuestion('  a   b  ')).toBe('a b')
    expect(normalizeQuestion('ab')).toBeNull()
    expect(normalizeQuestion('x'.repeat(201))).toBeNull()
    expect(normalizeQuestion('Câu​hỏi')).toBeNull()
    expect(guestJoinUrl('http://192.168.1.8:5174/', '123456')).toBe(
      'http://192.168.1.8:5174/khach/123456',
    )
  })
})

const leaderQuiz = (): LiveQuiz => ({
  quizId: 'lq',
  sessionId: 's1',
  source: 'lecture',
  startsAt: iso(-10_000),
  endsAt: iso(60_000),
  serverNow: iso(0),
  stopped: false,
  questions: [],
  leaderboard: [
    { userId: 'a', name: 'Học viên An', score: 950, correctCount: 1, rank: 1 },
    { userId: 'b', name: 'Thầy Hùng (khách)', score: 700, correctCount: 1, rank: 2 },
  ],
  answeredCounts: [],
  myAnswers: [],
})

const PRESENT_KEY = 'K7QM2XDP'

describe('Trang trình chiếu /trinh-chieu/:code', () => {
  it('đổi mã lấy vé máy chiếu, hiện QR + mã, bảng xếp hạng và câu hỏi chưa trả lời', async () => {
    let body: unknown
    server.use(
      http.post(apiUrl('/api/classroom/guest/present'), async ({ request }) => {
        body = await request.json()
        expect(request.headers.get('Authorization')).toBeNull()
        return HttpResponse.json(presenter)
      }),
    )
    hub.invokeImpl = (method) =>
      method === 'Join'
        ? room({
            presenter: true,
            title: 'Toán 9 — Vi-ét',
            qna: {
              qna: qna([
                { text: 'Công thức nghiệm kép?', likes: 4 },
                { text: 'Câu đã trả lời', answered: true },
              ]),
              liked: [],
            },
          })
        : undefined
    renderRoute(`/trinh-chieu/123456#k=${PRESENT_KEY}`)

    expect(await screen.findByRole('heading', { name: 'Toán 9 — Vi-ét' })).toBeInTheDocument()
    expect(body).toEqual({ code: '123456', key: PRESENT_KEY })
    // Hub mở trong effect, chạy sau khi tiêu đề đã hiện ⇒ chờ thay vì đọc ngay.
    await waitFor(() => expect(hubUrl).toContain('guest=present-1'))
    expect(screen.getByTestId('present-code')).toHaveTextContent('123456')
    expect(document.querySelector('svg title')?.textContent).toBe(
      `${window.location.origin}/khach/123456`,
    )
    const qnaPanel = screen.getByRole('region', { name: 'Câu hỏi nổi bật' })
    expect(await within(qnaPanel).findByText('Công thức nghiệm kép?')).toBeInTheDocument()
    expect(within(qnaPanel).queryByText('Câu đã trả lời')).not.toBeInTheDocument()
    expect(within(qnaPanel).queryByRole('button')).not.toBeInTheDocument()
    expect(
      within(screen.getByRole('region', { name: 'Bảng xếp hạng kiểm tra nhanh' })).getByText(
        /khi gia sư bắt đầu/,
      ),
    ).toBeInTheDocument()

    act(() => hub.emit('GuestLiveQuizStarted', leaderQuiz()))
    const board = screen.getByRole('region', { name: 'Bảng xếp hạng kiểm tra nhanh' })
    expect(await within(board).findByText('Thầy Hùng (khách)')).toBeInTheDocument()
    expect(within(board).getByText('950 điểm')).toBeInTheDocument()
  })

  it('mã hết hạn ⇒ báo rõ và cho thử lại; mã sai dạng ⇒ hướng dẫn', async () => {
    server.use(
      http.post(apiUrl('/api/classroom/guest/present'), () =>
        HttpResponse.json(
          { status: 404, code: 'classroom.guest_invite_not_found', title: 'Not found' },
          { status: 404 },
        ),
      ),
    )
    renderRoute(`/trinh-chieu/123456#k=${PRESENT_KEY}`)
    expect(await screen.findByText(/Mã đã hết hạn/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument()
  })

  it('Đợt 19: chỉ có mã (không có khoá máy chiếu) ⇒ không xin vé, hướng dẫn mở link trên thẻ mời', async () => {
    let called = false
    server.use(
      http.post(apiUrl('/api/classroom/guest/present'), () => {
        called = true
        return HttpResponse.json(presenter)
      }),
    )
    renderRoute('/trinh-chieu/123456')
    expect(await screen.findByText(/thiếu khoá máy chiếu/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Thử lại' })).not.toBeInTheDocument()
    expect(called).toBe(false)
  })

  it('Đợt 19: khoá sai dạng ⇒ coi như thiếu khoá', async () => {
    renderRoute('/trinh-chieu/123456#k=ngan-qua')
    expect(await screen.findByText(/thiếu khoá máy chiếu/)).toBeInTheDocument()
  })

  it('đường dẫn không có mã hợp lệ', async () => {
    renderRoute('/trinh-chieu/abc')
    expect(await screen.findByText(/cần mã 6 chữ số/)).toBeInTheDocument()
  })
})
