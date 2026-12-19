import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import { FakeHub, hubException } from '@/lib/realtime/FakeHub'
import { apiUrl, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { setGuestHubFactory } from './api'
import type { GuestJoined, GuestRoom, LiveQuiz } from './types'

const GUEST = '99999999-9999-4999-8999-999999999999'
const iso = (offsetMs: number) => new Date(Date.now() + offsetMs).toISOString()

const joined: GuestJoined = {
  token: 'tok-123',
  guestId: GUEST,
  name: 'Cô Lan',
  sessionId: 's1',
  title: 'Toán 9',
  subjectName: 'Toán',
  tutorName: 'Trần Minh Khoa',
  expiresAt: iso(30 * 60_000),
}

function quiz(startInMs: number, over: Partial<LiveQuiz> = {}): LiveQuiz {
  return {
    quizId: 'q1',
    sessionId: 's1',
    source: 'lecture',
    startsAt: iso(startInMs),
    endsAt: iso(startInMs + 78_000),
    serverNow: iso(0),
    stopped: false,
    questions: [0, 1, 2].map((i) => ({
      index: i,
      question: `Câu ${i + 1}: tổng hai nghiệm của x² − 5x + 6 = 0?`,
      options: ['5', '6', '−5', '1'],
      opensAt: iso(startInMs + i * 26_000),
      closesAt: iso(startInMs + i * 26_000 + 20_000),
      correctIndex: null,
      explanation: null,
    })),
    leaderboard: [
      { userId: 'st', name: 'Học viên An', score: 0, correctCount: 0, rank: 1 },
      { userId: GUEST, name: 'Cô Lan (khách)', score: 0, correctCount: 0, rank: 1 },
    ],
    answeredCounts: [0, 0, 0],
    myAnswers: [],
    ...over,
  }
}

const room = (liveQuiz: LiveQuiz | null = null): GuestRoom => ({
  guestId: GUEST,
  name: 'Cô Lan',
  sessionId: 's1',
  title: 'Toán 9',
  subjectName: 'Toán',
  tutorName: 'Trần Minh Khoa',
  expiresAt: joined.expiresAt,
  liveQuiz,
})

let hub: FakeHub
let hubUrl = ''

beforeEach(() => {
  localStorage.clear()
  hub = new FakeHub('classroom')
  hub.invokeImpl = (method) => (method === 'Join' ? room() : undefined)
  setGuestHubFactory((url) => {
    hubUrl = url
    return hub
  })
})

afterEach(() => setGuestHubFactory(null))

async function joinFromQr(user = userEvent.setup()) {
  renderRoute('/khach/123456')
  expect(await screen.findByRole('heading', { name: 'Vào lớp học thử' })).toBeInTheDocument()
  expect(screen.getByLabelText('Mã vào lớp')).toHaveValue('123456')
  await user.type(screen.getByLabelText('Tên của bạn'), '  Cô   Lan ')
  await user.click(screen.getByRole('button', { name: 'Vào lớp' }))
  return user
}

describe('Khách vào lớp bằng mã QR', () => {
  it('nhập tên → vào lớp không cần tài khoản, nối hub bằng token khách', async () => {
    let body: unknown
    server.use(
      http.post(apiUrl('/api/classroom/guest/join'), async ({ request }) => {
        body = await request.json()
        expect(request.headers.get('Authorization')).toBeNull()
        return HttpResponse.json(joined)
      }),
    )
    await joinFromQr()

    expect(await screen.findByText('Chờ gia sư bắt đầu kiểm tra nhanh')).toBeInTheDocument()
    expect(body).toEqual({ code: '123456', name: 'Cô Lan' })
    expect(hubUrl).toContain('/hubs/classroom-guest?guest=tok-123')
    expect(screen.getByText('Bạn là Cô Lan')).toBeInTheDocument()
    // Tải lại trang trong cùng tab vẫn giữ phiên.
    expect(localStorage.getItem('tp.guest.123456')).toContain('tok-123')
  })

  it('Đợt 18: quét lại mã / mở tab mới dùng lại phiên đã lưu, không chiếm thêm chỗ khách', async () => {
    let joins = 0
    server.use(
      http.post(apiUrl('/api/classroom/guest/join'), () => {
        joins++
        return HttpResponse.json(joined)
      }),
    )
    // Tab trước đã vào lớp (localStorage dùng chung giữa các tab/lần mở trình duyệt).
    localStorage.setItem('tp.guest.123456', JSON.stringify(joined))
    renderRoute('/khach/123456')

    expect(await screen.findByText('Chờ gia sư bắt đầu kiểm tra nhanh')).toBeInTheDocument()
    expect(hubUrl).toContain('/hubs/classroom-guest?guest=tok-123')
    expect(joins).toBe(0)
  })

  it('Đợt 18: phiên đã hết hạn bị xoá, khách nhập tên lại', async () => {
    localStorage.setItem(
      'tp.guest.123456',
      JSON.stringify({ ...joined, expiresAt: new Date(Date.now() - 60_000).toISOString() }),
    )
    renderRoute('/khach/123456')
    expect(await screen.findByRole('heading', { name: 'Vào lớp học thử' })).toBeInTheDocument()
    expect(localStorage.getItem('tp.guest.123456')).toBeNull()
  })

  it('kiểm tra tên/mã trước khi gửi; mã sai hiện lỗi của server', async () => {
    server.use(
      http.post(apiUrl('/api/classroom/guest/join'), () =>
        HttpResponse.json(
          { status: 404, code: 'classroom.guest_invite_not_found' },
          { status: 404 },
        ),
      ),
    )
    const user = userEvent.setup()
    renderRoute('/khach')
    await screen.findByRole('heading', { name: 'Vào lớp học thử' })
    await user.click(screen.getByRole('button', { name: 'Vào lớp' }))
    expect(screen.getByText('Mã gồm đúng 6 chữ số.')).toBeInTheDocument()
    expect(screen.getByText('Bạn nhập tên từ 1 đến 40 ký tự.')).toBeInTheDocument()

    await user.type(screen.getByLabelText('Mã vào lớp'), '65a4321')
    expect(screen.getByLabelText('Mã vào lớp')).toHaveValue('654321')
    await user.type(screen.getByLabelText('Tên của bạn'), 'Lan')
    await user.click(screen.getByRole('button', { name: 'Vào lớp' }))
    expect(
      await screen.findByText('Mã vào lớp không đúng hoặc đã hết hạn. Hỏi lại gia sư mã mới.'),
    ).toBeInTheDocument()
  })

  it('thả cảm xúc gửi qua hub khách', async () => {
    server.use(http.post(apiUrl('/api/classroom/guest/join'), () => HttpResponse.json(joined)))
    const user = await joinFromQr()
    await screen.findByText('Chờ gia sư bắt đầu kiểm tra nhanh')
    await user.click(screen.getByRole('button', { name: 'Đã hiểu' }))
    await user.click(screen.getByRole('button', { name: 'Chậm lại' }))
    expect(hub.calls('SendReaction').map((c) => c.args)).toEqual([['understood'], ['slow_down']])
  })

  it('kiểm tra nhanh: đếm ngược, trả lời, bảng xếp hạng trực tiếp, top 3 có pháo giấy', async () => {
    server.use(http.post(apiUrl('/api/classroom/guest/join'), () => HttpResponse.json(joined)))
    hub.invokeImpl = (method, ...args) => {
      if (method === 'Join') return room()
      if (method === 'AnswerLiveQuiz')
        return {
          quizId: args[0],
          questionIndex: args[1],
          choice: args[2],
          correct: true,
          points: 140,
          totalScore: 140,
        }
      return null
    }
    const user = await joinFromQr()
    await screen.findByText('Chờ gia sư bắt đầu kiểm tra nhanh')

    act(() => hub.emit('GuestLiveQuizStarted', quiz(4_000)))
    expect(await screen.findByText('Chuẩn bị!')).toBeInTheDocument()
    expect(screen.getByRole('timer')).toHaveTextContent(/^[1-4]$/)

    // Câu đã mở (gói mới từ server: câu 1 đang mở 18 s nữa).
    act(() => hub.emit('GuestLiveQuizStarted', quiz(-2_000)))
    const options = await screen.findByRole('list', { name: /Câu 1/ })
    await user.click(within(options).getByRole('button', { name: 'Đáp án A: 5' }))
    expect(hub.calls('AnswerLiveQuiz')[0]?.args).toEqual(['q1', 0, 0])
    expect(
      await screen.findByText('Đã chốt đáp án. Chờ hết giờ để xem kết quả.'),
    ).toBeInTheDocument()
    expect(within(options).getByRole('button', { name: 'Đáp án B: 6' })).toBeDisabled()

    act(() =>
      hub.emit('GuestLiveQuizScoresChanged', {
        quizId: 'q1',
        sessionId: 's1',
        leaderboard: [
          { userId: GUEST, name: 'Cô Lan (khách)', score: 140, correctCount: 1, rank: 1 },
          { userId: 'st', name: 'Học viên An', score: 0, correctCount: 0, rank: 2 },
        ],
        answeredCounts: [1, 0, 0],
      }),
    )

    // Gia sư dừng ⇒ kết quả; khách hạng 1 ⇒ con dấu + pháo giấy.
    act(() => hub.emit('GuestLiveQuizEnded', { quizId: 'q1', sessionId: 's1', endedAt: iso(0) }))
    expect(await screen.findByText('Kết thúc!')).toBeInTheDocument()
    expect(screen.getByText('Bạn đứng hạng 1! Vào top 3 rồi.')).toBeInTheDocument()
    expect(screen.getByTestId('confetti')).toBeInTheDocument()
    expect(screen.getByText('140 điểm')).toBeInTheDocument()
    // Hỏi server lấy đáp án các câu (chỉ lộ khi đã đóng).
    await waitFor(() => expect(hub.calls('GetLiveQuiz').length).toBeGreaterThan(0))
  })

  it('không vào top 3 ⇒ không có pháo giấy', async () => {
    server.use(http.post(apiUrl('/api/classroom/guest/join'), () => HttpResponse.json(joined)))
    hub.invokeImpl = (method) =>
      method === 'Join'
        ? room(
            quiz(-80_000, {
              leaderboard: [1, 2, 3]
                .map((r) => ({
                  userId: `s${r}`,
                  name: `Học viên ${r}`,
                  score: 200 - r,
                  correctCount: 2,
                  rank: r,
                }))
                .concat({
                  userId: GUEST,
                  name: 'Cô Lan (khách)',
                  score: 100,
                  correctCount: 1,
                  rank: 4,
                }),
            }),
          )
        : null
    await joinFromQr()
    expect(await screen.findByText('Bạn đứng hạng 4 với 100 điểm.')).toBeInTheDocument()
    expect(screen.queryByTestId('confetti')).not.toBeInTheDocument()
  })

  it('gia sư thu hồi lời mời ⇒ khách được mời ra; phiên hết hạn ⇒ báo quét lại', async () => {
    server.use(http.post(apiUrl('/api/classroom/guest/join'), () => HttpResponse.json(joined)))
    await joinFromQr()
    await screen.findByText('Chờ gia sư bắt đầu kiểm tra nhanh')
    act(() => hub.emit('GuestSessionEnded', { sessionId: 's1' }))
    expect(
      await screen.findByText('Gia sư đã kết thúc lớp học thử. Cảm ơn bạn đã tham gia!'),
    ).toBeInTheDocument()
  })

  it('token không còn hợp lệ ⇒ báo hết hạn', async () => {
    server.use(http.post(apiUrl('/api/classroom/guest/join'), () => HttpResponse.json(joined)))
    hub.invokeImpl = () => {
      throw hubException('classroom.guest_unauthorized')
    }
    await joinFromQr()
    expect(
      await screen.findByText('Phiên khách đã hết hạn. Quét lại mã QR nếu gia sư mời lại.'),
    ).toBeInTheDocument()
  })
})
