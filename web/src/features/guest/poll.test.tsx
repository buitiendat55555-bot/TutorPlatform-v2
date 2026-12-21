import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import { FakeHub } from '@/lib/realtime/FakeHub'
import { apiUrl, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { setGuestHubFactory } from './api'
import type { GuestJoined, GuestPresenter, GuestRoom, LiveQuiz, Poll } from './types'

const iso = (offsetMs: number) => new Date(Date.now() + offsetMs).toISOString()
const expiresAt = iso(30 * 60_000)

const joined: GuestJoined = {
  token: 'tok-poll',
  guestId: 'g1',
  name: 'Cô Lan',
  sessionId: 's1',
  title: 'Toán 9',
  subjectName: 'Toán',
  tutorName: 'Trần Minh Khoa',
  expiresAt,
}

const poll = (votes: number[], over: Partial<Poll> = {}): Poll => ({
  sessionId: 's1',
  pollId: 'p1',
  question: 'x² + 1 = 0 có mấy nghiệm?',
  options: ['0', '1', '2'].map((text, index) => ({ index, text, votes: votes[index] ?? 0 })),
  totalVotes: votes.reduce((a, b) => a + b, 0),
  closed: false,
  createdAt: iso(0),
  ...over,
})

const room = (over: Partial<GuestRoom> = {}): GuestRoom => ({
  guestId: 'g1',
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

beforeEach(() => {
  localStorage.clear()
  hub = new FakeHub('classroom')
  setGuestHubFactory(() => hub)
})

afterEach(() => setGuestHubFactory(null))

describe('Bình chọn nhanh (khách)', () => {
  it('chọn rồi đổi ý, kết quả cập nhật trực tiếp, bình chọn mới bỏ lựa chọn cũ, đóng thì hết nút', async () => {
    localStorage.setItem('tp.guest.123456', JSON.stringify(joined))
    hub.invokeImpl = (method, ...args) => {
      if (method === 'Join')
        return room({ poll: { sessionId: 's1', poll: poll([1, 0, 0]), myVote: null } })
      if (method === 'VotePoll') {
        const i = args[1] as number
        const votes = [1, 0, 0]
        votes[i]! += 1
        return { sessionId: 's1', poll: poll(votes), myVote: i }
      }
      return undefined
    }
    const user = userEvent.setup()
    renderRoute('/khach/123456')

    const section = await screen.findByRole('region', { name: 'Bình chọn nhanh' })
    expect(within(section).getByText('x² + 1 = 0 có mấy nghiệm?')).toBeInTheDocument()
    expect(within(section).getByLabelText('0: 100%, 1 lượt chọn')).toBeInTheDocument()

    await user.click(within(section).getByRole('radio', { name: 'Chọn: 2' }))
    await waitFor(() => expect(hub.calls('VotePoll')[0]?.args).toEqual(['p1', 2]))
    expect(within(section).getByRole('radio', { name: 'Chọn: 2' })).toHaveAttribute(
      'aria-checked',
      'true',
    )
    expect(within(section).getByLabelText('2: 50%, 1 lượt chọn')).toBeInTheDocument()

    // Người khác chọn ⇒ phần trăm đổi ngay; lựa chọn của mình giữ nguyên.
    act(() => hub.emit('GuestPollChanged', poll([1, 0, 3])))
    expect(within(section).getByLabelText('2: 75%, 3 lượt chọn')).toBeInTheDocument()
    expect(within(section).getByRole('radio', { name: 'Chọn: 2' })).toHaveAttribute(
      'aria-checked',
      'true',
    )

    // Gia sư mở bình chọn mới ⇒ chưa chọn gì.
    act(() =>
      hub.emit('GuestPollChanged', poll([0, 0, 0], { pollId: 'p2', question: 'Hiểu bài chưa?' })),
    )
    expect(within(section).getByText('Hiểu bài chưa?')).toBeInTheDocument()
    expect(within(section).getByRole('radio', { name: 'Chọn: 2' })).toHaveAttribute(
      'aria-checked',
      'false',
    )

    act(() => hub.emit('GuestPollChanged', poll([0, 2, 0], { pollId: 'p2', closed: true })))
    expect(within(section).getByText('Đã đóng')).toBeInTheDocument()
    expect(within(section).queryByRole('radio')).not.toBeInTheDocument()
  })

  it('không có bình chọn ⇒ không hiện khối bình chọn', async () => {
    localStorage.setItem('tp.guest.123456', JSON.stringify(joined))
    hub.invokeImpl = (method) => (method === 'Join' ? room() : undefined)
    renderRoute('/khach/123456')
    expect(await screen.findByRole('region', { name: 'Hỏi đáp ẩn danh' })).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Bình chọn nhanh' })).not.toBeInTheDocument()
  })
})

describe('Bình chọn trên màn trình chiếu', () => {
  const presenter: GuestPresenter = {
    token: 'present-1',
    sessionId: 's1',
    code: '123456',
    title: 'Toán 9',
    subjectName: 'Toán',
    tutorName: 'Trần Minh Khoa',
    expiresAt,
  }
  const quiz = (startsAt: string): LiveQuiz => ({
    quizId: 'lq',
    sessionId: 's1',
    source: 'lecture',
    startsAt,
    endsAt: iso(60_000),
    serverNow: iso(0),
    stopped: false,
    questions: [],
    leaderboard: [{ userId: 'a', name: 'Học viên An', score: 950, correctCount: 1, rank: 1 }],
    answeredCounts: [],
    myAnswers: [],
  })

  it('cột giữa hiện hoạt động mới nhất: bình chọn mở sau kiểm tra nhanh thì thay bảng xếp hạng', async () => {
    server.use(
      http.post(apiUrl('/api/classroom/guest/present'), () => HttpResponse.json(presenter)),
    )
    hub.invokeImpl = (method) =>
      method === 'Join' ? room({ presenter: true, liveQuiz: quiz(iso(-60_000)) }) : undefined
    renderRoute('/trinh-chieu/123456#k=K7QM2XDP')

    expect(await screen.findByText('Học viên An')).toBeInTheDocument()
    act(() => hub.emit('GuestPollChanged', poll([3, 1, 0])))
    const panel = await screen.findByRole('region', { name: 'Bình chọn nhanh' })
    expect(within(panel).getByText('x² + 1 = 0 có mấy nghiệm?')).toBeInTheDocument()
    expect(within(panel).getByLabelText('0: 75%, 3 lượt chọn')).toBeInTheDocument()
    expect(within(panel).queryByRole('radio')).not.toBeInTheDocument()
    expect(screen.queryByText('Học viên An')).not.toBeInTheDocument()

    // Kiểm tra nhanh mới bắt đầu sau bình chọn ⇒ bảng xếp hạng trở lại.
    act(() => hub.emit('GuestLiveQuizStarted', quiz(iso(5_000))))
    expect(await screen.findByText('Học viên An')).toBeInTheDocument()
  })
})
