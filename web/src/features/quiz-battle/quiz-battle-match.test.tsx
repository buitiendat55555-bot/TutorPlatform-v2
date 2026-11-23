import { act, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import { paged } from '@/test/fixtures/admin'
import { studentUser } from '@/test/fixtures/auth'
import { signInStudent } from '@/test/fixtures/booking'
import { FakeHub, fakeHubFactory, fakeHubs, hubException } from '@/lib/realtime/FakeHub'
import { hubManager } from '@/lib/realtime/hubManager'
import { apiUrl, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import type { MatchFinished, MatchStateDto, QuestionResult, QuestionStarted } from './types'

const MATCH_ID = '88888888-8888-4888-8888-888888888888'
const PATH = `/dau-tri/${MATCH_ID}`
const ME = studentUser.id
const OPP = '33333333-3333-4333-8333-333333333333'

const iso = (offsetMs: number) => new Date(Date.now() + offsetMs).toISOString()

function state(over: Partial<MatchStateDto> = {}): MatchStateDto {
  return {
    matchId: MATCH_ID,
    code: 'K7M2QX',
    subjectKey: 'toan',
    questionCount: 5,
    status: 'Waiting',
    players: [
      { userId: ME, displayName: 'Minh Anh', connected: true, ready: false, score: 0 },
      { userId: OPP, displayName: 'Bảo Ngọc', connected: true, ready: false, score: 0 },
    ],
    currentQuestion: null,
    hasAnsweredCurrent: false,
    serverTime: iso(0),
    result: null,
    ...over,
  }
}

function question(index = 0, over: Partial<QuestionStarted> = {}): QuestionStarted {
  return {
    matchId: MATCH_ID,
    index,
    total: 5,
    text: 'Nghiệm của phương trình 2x + 6 = 14 là?',
    options: ['x = 3', 'x = 4', 'x = 5', 'x = 10'],
    startedAt: iso(0),
    deadline: iso(20_000),
    durationSeconds: 20,
    ...over,
  }
}

function result(over: Partial<QuestionResult> = {}): QuestionResult {
  return {
    matchId: MATCH_ID,
    index: 0,
    correctIndex: 1,
    explanation: '2x = 14 − 6 = 8 nên x = 4.',
    players: [
      { userId: ME, choice: 1, correct: true, points: 140, score: 140 },
      { userId: OPP, choice: 0, correct: false, points: 0, score: 0 },
    ],
    ...over,
  }
}

function finished(over: Partial<MatchFinished> = {}): MatchFinished {
  return {
    matchId: MATCH_ID,
    status: 'Finished',
    reason: 'Completed',
    winnerUserId: ME,
    isDraw: false,
    players: [
      {
        userId: ME,
        displayName: 'Minh Anh',
        score: 520,
        correctCount: 4,
        rank: 1,
        isWinner: true,
      },
      {
        userId: OPP,
        displayName: 'Bảo Ngọc',
        score: 310,
        correctCount: 3,
        rank: 2,
        isWinner: false,
      },
    ],
    ...over,
  }
}

type Impl = (method: string, ...args: unknown[]) => unknown

/** Hub giả lập sẵn `invokeImpl` trước khi màn hình kết nối (JoinMatch chạy ngay khi nối). */
function useQuizHub(impl: Impl) {
  hubManager.setFactory((name, opts) => {
    const hub = fakeHubFactory(name, opts) as FakeHub
    // Đồng hồ server = đồng hồ test lúc trả lời (không lệch) để đếm ngược dễ đoán.
    if (name === 'quiz-battle')
      hub.invokeImpl = (method, ...args) => {
        const value = impl(method, ...args)
        return method === 'JoinMatch' ? { ...(value as MatchStateDto), serverTime: iso(0) } : value
      }
    return hub
  })
}

async function connectedHub() {
  await waitFor(() => expect(hubManager.isConnected('quiz-battle')).toBe(true))
  return fakeHubs.get('quiz-battle')!
}

beforeEach(() => {
  signInStudent()
  server.use(
    http.get(apiUrl('/api/quiz-battle/subjects'), () =>
      HttpResponse.json([{ key: 'toan', name: 'Toán', questionCount: 12 }]),
    ),
    http.get(apiUrl('/api/quiz-battle/matches/mine'), () => HttpResponse.json(paged([]))),
    http.get(apiUrl('/api/quiz-battle/leaderboard'), () => HttpResponse.json(paged([]))),
  )
})

afterEach(() => {
  hubManager.setFactory(fakeHubFactory)
})

describe('Đấu trí — trận đấu', () => {
  it('một trận đầy đủ: chờ → sẵn sàng → đếm ngược → trả lời bằng phím → kết quả → thắng', async () => {
    let snapshot = state()
    useQuizHub((method) => {
      if (method === 'JoinMatch') return snapshot
      if (method === 'SubmitAnswer') return { questionIndex: 0, receivedAt: iso(0) }
      return undefined
    })
    renderRoute(PATH)
    expect(
      await screen.findByRole('heading', { name: 'Phòng đấu đã sẵn sàng' }),
    ).toBeInTheDocument()
    expect(screen.getByText('K7M2QX')).toBeInTheDocument()
    expect(screen.getByText('Toán', { exact: false })).toBeInTheDocument()
    const hub = await connectedHub()
    expect(hub.calls('JoinMatch')[0]?.args).toEqual([MATCH_ID])

    await userEvent.click(screen.getByRole('button', { name: 'Sẵn sàng' }))
    expect(await screen.findByText('Bạn đã sẵn sàng. Đang chờ Bảo Ngọc…')).toBeInTheDocument()
    expect(hub.calls('Ready')).toHaveLength(1)

    act(() => hub.emit('PlayerReady', { matchId: MATCH_ID, userId: OPP }))
    act(() =>
      hub.emit('MatchStarted', {
        matchId: MATCH_ID,
        startedAt: iso(0),
        questionCount: 5,
        firstQuestionAt: iso(3000),
      }),
    )
    expect(await screen.findByText('Chuẩn bị')).toBeInTheDocument()
    expect(screen.getByText('3')).toBeInTheDocument()

    snapshot = state({ status: 'InProgress', currentQuestion: question() })
    act(() => hub.emit('QuestionStarted', question()))
    expect(
      await screen.findByRole('heading', { name: 'Nghiệm của phương trình 2x + 6 = 14 là?' }),
    ).toBeInTheDocument()
    expect(screen.getByText('Câu 1/5')).toBeInTheDocument()
    expect(screen.getByText(/Còn (19|20) giây/)).toBeInTheDocument()
    expect(screen.getByText('Đang suy nghĩ…')).toBeInTheDocument()

    // Sự kiện của chính mình bị bỏ qua; của đối thủ ⇒ "đã trả lời".
    act(() => hub.emit('OpponentAnswered', { matchId: MATCH_ID, questionIndex: 0, userId: ME }))
    expect(screen.getByText('Đang suy nghĩ…')).toBeInTheDocument()
    act(() => hub.emit('OpponentAnswered', { matchId: MATCH_ID, questionIndex: 0, userId: OPP }))
    expect(await screen.findByText('Đã trả lời')).toBeInTheDocument()

    await userEvent.keyboard('2')
    await waitFor(() => expect(hub.calls('SubmitAnswer')[0]?.args).toEqual([0, 1]))
    expect(await screen.findByText('Đã khoá đáp án. Đang chờ kết quả…')).toBeInTheDocument()
    const picked = screen.getByRole('button', { name: 'Đáp án B: x = 4' })
    expect(picked).toHaveAttribute('aria-pressed', 'true')
    expect(picked).toBeDisabled()
    // Phím khác sau khi khoá không gửi thêm.
    await userEvent.keyboard('3')
    expect(hub.calls('SubmitAnswer')).toHaveLength(1)

    act(() => hub.emit('QuestionResult', result()))
    expect(await screen.findAllByText('Chính xác! +140 điểm')).not.toHaveLength(0)
    expect(screen.getByText('2x = 14 − 6 = 8 nên x = 4.')).toBeInTheDocument()
    expect(screen.getByText('Đáp án đúng: B. x = 4')).toBeInTheDocument()
    expect(screen.getByText('Bảo Ngọc: sai')).toBeInTheDocument()
    const board = screen.getByRole('region', { name: 'Điểm số' })
    expect(within(board).getByText('140')).toBeInTheDocument()

    act(() => hub.emit('MatchFinished', finished()))
    expect(await screen.findByRole('heading', { name: 'Bạn thắng!' })).toBeInTheDocument()
    expect(screen.getByText('+35 XP')).toBeInTheDocument()
    expect(screen.getByText('Trả lời 4/5 câu đúng.')).toBeInTheDocument()
    const table = screen.getByRole('table', { name: 'Kết quả trận đấu' })
    expect(within(table).getByText('520 điểm')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Đấu trận khác' })).toHaveAttribute('href', '/dau-tri')
  })

  it('bấm đáp án bằng chuột; hết giờ không trả lời ⇒ "Bạn chưa trả lời kịp"', async () => {
    useQuizHub((method) =>
      method === 'JoinMatch'
        ? state({ status: 'InProgress', currentQuestion: question(1, { deadline: iso(0) }) })
        : undefined,
    )
    renderRoute(PATH)
    expect(await screen.findByText('Câu 2/5')).toBeInTheDocument()
    expect(await screen.findByText('Hết giờ. Đang chờ kết quả…')).toBeInTheDocument()
    const hub = await connectedHub()
    act(() =>
      hub.emit(
        'QuestionResult',
        result({
          index: 1,
          players: [
            { userId: ME, choice: null, correct: false, points: 0, score: 0 },
            { userId: OPP, choice: 1, correct: true, points: 120, score: 120 },
          ],
        }),
      ),
    )
    expect(await screen.findAllByText('Bạn chưa trả lời kịp')).not.toHaveLength(0)
    expect(screen.getByText('Bảo Ngọc: đúng, +120')).toBeInTheDocument()
  })

  it('hoà ⇒ "Hoà", +10 XP', async () => {
    useQuizHub((method) => (method === 'JoinMatch' ? state({ status: 'InProgress' }) : undefined))
    renderRoute(PATH)
    const hub = await connectedHub()
    await waitFor(() => expect(hub.calls('JoinMatch')).toHaveLength(1))
    act(() => hub.emit('MatchFinished', finished({ isDraw: true, winnerUserId: null })))
    expect(await screen.findByRole('heading', { name: 'Hoà' })).toBeInTheDocument()
    expect(screen.getByText('+10 XP')).toBeInTheDocument()
    expect(screen.getByText('Hai bạn bằng điểm nhau, không ai thắng.')).toBeInTheDocument()
  })

  it('đối thủ ngắt kết nối ⇒ cảnh báo, rồi thắng do xử thua (không XP)', async () => {
    useQuizHub((method) =>
      method === 'JoinMatch'
        ? state({ status: 'InProgress', currentQuestion: question() })
        : undefined,
    )
    renderRoute(PATH)
    await screen.findByText('Câu 1/5')
    const hub = await connectedHub()
    act(() =>
      hub.emit('PlayerPresenceChanged', { matchId: MATCH_ID, userId: OPP, connected: false }),
    )
    expect(
      await screen.findByText(
        'Bảo Ngọc vừa mất kết nối. Nếu không quay lại trong 30 giây, bạn sẽ thắng.',
      ),
    ).toBeInTheDocument()
    expect(
      within(screen.getByRole('region', { name: 'Điểm số' })).getByText('Mất kết nối'),
    ).toBeInTheDocument()

    act(() =>
      hub.emit('MatchFinished', finished({ status: 'Abandoned', reason: 'OpponentDisconnected' })),
    )
    expect(
      await screen.findByRole('heading', { name: 'Bạn thắng vì đối thủ rời trận' }),
    ).toBeInTheDocument()
    expect(screen.queryByText(/\+\d+ XP/)).not.toBeInTheDocument()
    expect(screen.getByText(/không cộng XP và không tính vào bảng xếp hạng/)).toBeInTheDocument()
  })

  it('rớt mạng ⇒ dải "đang nối lại"; nối lại ⇒ JoinMatch lần nữa, giữ khoá đáp án', async () => {
    let answered = false
    useQuizHub((method) => {
      if (method === 'JoinMatch')
        return state({
          status: 'InProgress',
          currentQuestion: question(),
          hasAnsweredCurrent: answered,
        })
      return undefined
    })
    renderRoute(PATH)
    await screen.findByText('Câu 1/5')
    const hub = await connectedHub()
    await waitFor(() => expect(hub.calls('JoinMatch')).toHaveLength(1))

    act(() => hub.simulateReconnecting())
    expect(
      await screen.findByText('Mất kết nối, đang nối lại… Trận vẫn được giữ trong 30 giây.'),
    ).toBeInTheDocument()

    // Trong lúc rớt, đáp án đã được nộp từ thiết bị khác.
    answered = true
    act(() => hub.simulateReconnected())
    await waitFor(() => expect(hub.calls('JoinMatch')).toHaveLength(2))
    expect(await screen.findByText('Đã khoá đáp án. Đang chờ kết quả…')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Đáp án A: x = 3' })).toBeDisabled()
    expect(
      screen.queryByText('Mất kết nối, đang nối lại… Trận vẫn được giữ trong 30 giây.'),
    ).not.toBeInTheDocument()
  })

  it('gửi đáp án lỗi (hết giờ theo server) ⇒ giữ khoá, báo lỗi', async () => {
    useQuizHub((method) => {
      if (method === 'JoinMatch')
        return state({ status: 'InProgress', currentQuestion: question() })
      if (method === 'SubmitAnswer') throw hubException('quiz_battle.question_closed')
      return undefined
    })
    renderRoute(PATH)
    await screen.findByText('Câu 1/5')
    await connectedHub()
    await userEvent.click(screen.getByRole('button', { name: 'Đáp án C: x = 5' }))
    expect(await screen.findByText('Câu này đã hết giờ trả lời.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Đáp án C: x = 5' })).toBeDisabled()
  })

  it('không phải trận của mình ⇒ "Không tìm thấy trận đấu"', async () => {
    useQuizHub((method) => {
      if (method === 'JoinMatch') throw hubException('quiz_battle.match_not_found')
      return undefined
    })
    renderRoute(PATH)
    expect(await screen.findByText('Không tìm thấy trận đấu')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Về sảnh' })).toHaveAttribute('href', '/dau-tri')
  })

  it('rời trận giữa chừng phải xác nhận ⇒ LeaveMatch rồi về sảnh', async () => {
    useQuizHub((method) =>
      method === 'JoinMatch'
        ? state({ status: 'InProgress', currentQuestion: question() })
        : undefined,
    )
    const { router } = renderRoute(PATH)
    await screen.findByText('Câu 1/5')
    const hub = await connectedHub()
    await userEvent.click(screen.getByRole('button', { name: 'Rời trận' }))
    const dialog = await screen.findByRole('alertdialog', { name: 'Rời trận đấu?' })
    await userEvent.click(within(dialog).getByRole('button', { name: 'Ở lại' }))
    expect(hub.calls('LeaveMatch')).toHaveLength(0)
    expect(router.state.location.pathname).toBe(PATH)

    await userEvent.click(screen.getByRole('button', { name: 'Rời trận' }))
    await userEvent.click(
      within(await screen.findByRole('alertdialog')).getByRole('button', { name: 'Rời trận' }),
    )
    await waitFor(() => expect(router.state.location.pathname).toBe('/dau-tri'))
    expect(hub.calls('LeaveMatch')).toHaveLength(1)
  })

  it('đối thủ mới vào phòng chờ ⇒ cập nhật ghế; trận đã kết thúc ⇒ thẳng tổng kết', async () => {
    let snap = state({ players: [state().players[0]!] })
    useQuizHub((method) => (method === 'JoinMatch' ? snap : undefined))
    renderRoute(PATH)
    expect(await screen.findByText('Ghế trống')).toBeInTheDocument()
    const hub = await connectedHub()
    act(() =>
      hub.emit('OpponentJoined', { matchId: MATCH_ID, userId: OPP, displayName: 'Bảo Ngọc' }),
    )
    expect(await screen.findAllByText('Bảo Ngọc')).not.toHaveLength(0)
    expect(screen.queryByText('Ghế trống')).not.toBeInTheDocument()

    // Vào lại trận đã xong ⇒ ảnh chụp mang kết quả đã lưu.
    snap = state({ status: 'Finished', result: finished({ winnerUserId: OPP }) })
    act(() => hub.simulateReconnecting())
    act(() => hub.simulateReconnected())
    expect(await screen.findByRole('heading', { name: 'Bạn thua' })).toBeInTheDocument()
    expect(screen.getByText('+10 XP')).toBeInTheDocument()
  })
})
