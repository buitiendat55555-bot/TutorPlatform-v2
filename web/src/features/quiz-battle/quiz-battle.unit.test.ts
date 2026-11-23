import { describe, expect, it } from 'vitest'

import { xpKindLabel } from '@/features/gamification/labels'

import { betterSample, clockSample, msUntil, secondsLeft } from './clock'
import { matchReducer, outcomeFor, xpFor, type MatchView } from './matchState'
import { joinCodeSchema, normalizeCode, questionFormSchema } from './schemas'
import type { MatchFinished, MatchStateDto, QuestionStarted } from './types'

const ME = 'me'
const OPP = 'opp'

function snapshot(over: Partial<MatchStateDto> = {}): MatchStateDto {
  return {
    matchId: 'm1',
    code: 'K7M2QX',
    subjectKey: null,
    questionCount: 5,
    status: 'Waiting',
    players: [
      { userId: ME, displayName: 'Minh', connected: true, ready: false, score: 0 },
      { userId: OPP, displayName: 'Lan', connected: true, ready: false, score: 0 },
    ],
    currentQuestion: null,
    hasAnsweredCurrent: false,
    serverTime: '2026-11-23T10:00:00Z',
    result: null,
    ...over,
  }
}

function question(index: number): QuestionStarted {
  return {
    matchId: 'm1',
    index,
    total: 5,
    text: `Câu ${index + 1}`,
    options: ['A', 'B', 'C', 'D'],
    startedAt: '2026-11-23T10:00:00Z',
    deadline: '2026-11-23T10:00:20Z',
    durationSeconds: 20,
  }
}

const finished = (over: Partial<MatchFinished> = {}): MatchFinished => ({
  matchId: 'm1',
  status: 'Finished',
  reason: 'Completed',
  winnerUserId: ME,
  isDraw: false,
  players: [],
  ...over,
})

describe('Đồng hồ trận đấu', () => {
  it('độ lệch = giờ server − điểm giữa chuyến đi-về', () => {
    const sent = Date.parse('2026-11-23T10:00:00Z')
    // Máy client chạy chậm 5 s: server đã 10:00:05.1 khi client mới 10:00:00.1.
    const s = clockSample('2026-11-23T10:00:05.100Z', sent, sent + 200)
    expect(s.rttMs).toBe(200)
    expect(s.offsetMs).toBe(5000)
  })

  it('giữ mẫu có RTT nhỏ hơn; mẫu cũ quá 60 s thì thay', () => {
    const a = { offsetMs: 100, rttMs: 50, takenAt: 0 }
    expect(betterSample(a, { offsetMs: 900, rttMs: 400, takenAt: 1000 })).toBe(a)
    const fresh = { offsetMs: 900, rttMs: 400, takenAt: 61_001 }
    expect(betterSample(a, fresh)).toBe(fresh)
  })

  it('thời gian còn lại theo deadline server, không âm; làm tròn lên', () => {
    const now = Date.parse('2026-11-23T10:00:10Z')
    expect(msUntil('2026-11-23T10:00:20Z', now, 0)).toBe(10_000)
    // Đồng hồ client chậm 3 s ⇒ server đã 10:00:13 ⇒ còn 7 s.
    expect(msUntil('2026-11-23T10:00:20Z', now, 3000)).toBe(7000)
    expect(msUntil('2026-11-23T10:00:05Z', now, 0)).toBe(0)
    expect(secondsLeft(200)).toBe(1)
    expect(secondsLeft(0)).toBe(0)
  })
})

describe('Reducer trận đấu', () => {
  const reduce = matchReducer(ME)
  const base = () => reduce(null, { type: 'joined', state: snapshot() }) as MatchView

  it('ảnh chụp Waiting ⇒ pha chờ; sẵn sàng; bắt đầu ⇒ đếm ngược', () => {
    let v = base()
    expect(v.phase).toBe('waiting')
    v = reduce(v, { type: 'ready', userId: OPP })!
    expect(v.players.find((p) => p.userId === OPP)?.ready).toBe(true)
    v = reduce(v, {
      type: 'started',
      event: {
        matchId: 'm1',
        startedAt: '2026-11-23T10:00:00Z',
        questionCount: 5,
        firstQuestionAt: '2026-11-23T10:00:03Z',
      },
    })!
    expect(v.phase).toBe('countdown')
    expect(v.firstQuestionAt).toBe('2026-11-23T10:00:03Z')
  })

  it('đối thủ mất kết nối khi đang chờ ⇒ mất trạng thái sẵn sàng', () => {
    let v = reduce(base(), { type: 'ready', userId: OPP })!
    v = reduce(v, { type: 'presence', userId: OPP, connected: false })!
    expect(v.players.find((p) => p.userId === OPP)).toMatchObject({
      connected: false,
      ready: false,
    })
  })

  it('chọn đáp án khoá câu; OpponentAnswered của chính mình bị bỏ qua', () => {
    let v = reduce(base(), { type: 'question', question: question(0) })!
    v = reduce(v, { type: 'opponentAnswered', userId: ME, questionIndex: 0 })!
    expect(v.opponentAnswered).toBe(false)
    v = reduce(v, { type: 'opponentAnswered', userId: OPP, questionIndex: 0 })!
    expect(v.opponentAnswered).toBe(true)
    v = reduce(v, { type: 'pick', choice: 2, index: 0 })!
    expect(v).toMatchObject({ myChoice: 2, answered: true })
    // Chọn lần hai bị bỏ qua.
    v = reduce(v, { type: 'pick', choice: 1, index: 0 })!
    expect(v.myChoice).toBe(2)
    // Lỗi gửi ⇒ mở khoá lại.
    v = reduce(v, { type: 'pickFailed', index: 0 })!
    expect(v).toMatchObject({ myChoice: null, answered: false })
  })

  it('kết quả câu cập nhật điểm; câu mới xoá lựa chọn', () => {
    let v = reduce(base(), { type: 'question', question: question(0) })!
    v = reduce(v, { type: 'pick', choice: 1, index: 0 })!
    v = reduce(v, {
      type: 'result',
      result: {
        matchId: 'm1',
        index: 0,
        correctIndex: 1,
        explanation: '',
        players: [
          { userId: ME, choice: 1, correct: true, points: 140, score: 140 },
          { userId: OPP, choice: null, correct: false, points: 0, score: 0 },
        ],
      },
    })!
    expect(v.phase).toBe('result')
    expect(v.players.find((p) => p.userId === ME)?.score).toBe(140)
    v = reduce(v, { type: 'question', question: question(1) })!
    expect(v).toMatchObject({ phase: 'question', myChoice: null, answered: false })
  })

  it('vào lại giữa câu: giữ lựa chọn cũ của cùng câu, đã trả lời theo server', () => {
    let v = reduce(base(), { type: 'question', question: question(2) })!
    v = reduce(v, { type: 'pick', choice: 3, index: 2 })!
    v = reduce(v, {
      type: 'joined',
      state: snapshot({
        status: 'InProgress',
        currentQuestion: question(2),
        hasAnsweredCurrent: true,
      }),
    })!
    expect(v).toMatchObject({ phase: 'question', myChoice: 3, answered: true })
    // Ảnh chụp ở câu khác ⇒ không mang lựa chọn cũ sang.
    v = reduce(v, {
      type: 'joined',
      state: snapshot({ status: 'InProgress', currentQuestion: question(3) }),
    })!
    expect(v).toMatchObject({ myChoice: null, answered: false })
  })

  it('đã tổng kết thì bỏ qua sự kiện muộn', () => {
    let v = reduce(base(), { type: 'finished', result: finished() })!
    v = reduce(v, { type: 'question', question: question(4) })!
    expect(v.phase).toBe('finished')
  })
})

describe('Kết cục + XP', () => {
  it('thắng/thua/hoà/xử thua/hết hạn', () => {
    expect(outcomeFor(finished(), ME)).toBe('win')
    expect(outcomeFor(finished({ winnerUserId: OPP }), ME)).toBe('loss')
    expect(outcomeFor(finished({ isDraw: true, winnerUserId: null }), ME)).toBe('draw')
    expect(outcomeFor(finished({ status: 'Abandoned', reason: 'OpponentDisconnected' }), ME)).toBe(
      'winByForfeit',
    )
    expect(
      outcomeFor(
        finished({ status: 'Abandoned', reason: 'OpponentDisconnected', winnerUserId: OPP }),
        ME,
      ),
    ).toBe('lossByForfeit')
    expect(outcomeFor(finished({ status: 'Abandoned', reason: 'Expired' }), ME)).toBe('expired')
    expect([xpFor('win'), xpFor('loss'), xpFor('draw'), xpFor('winByForfeit')]).toEqual([
      35, 10, 10, 0,
    ])
  })
})

describe('Nhãn XP của Đấu trí', () => {
  it('hai loại cộng điểm mới có nhãn tiếng Việt', () => {
    expect(xpKindLabel('QuizBattlePlayed')).toBe('Chơi hết một trận Đấu trí')
    expect(xpKindLabel('QuizBattleWon')).toBe('Thắng trận Đấu trí')
  })
})

describe('Kiểm tra dữ liệu', () => {
  it('mã phòng: chuẩn hoá hoa, bỏ khoảng trắng; từ chối I/O/0/1', () => {
    expect(normalizeCode(' k7m 2qx ')).toBe('K7M2QX')
    expect(joinCodeSchema.safeParse({ code: 'k7m-2qx' }).success).toBe(true)
    expect(joinCodeSchema.safeParse({ code: 'K7M2Q0' }).success).toBe(false)
    expect(joinCodeSchema.safeParse({ code: 'ABC' }).success).toBe(false)
  })

  it('câu hỏi: 4 đáp án khác nhau + đáp án đúng', () => {
    const ok = {
      subjectKey: 'toan',
      gradeLevelKey: '',
      text: '2 + 2 = ?',
      options: ['3', '4', '5', '6'],
      correctIndex: '1',
      explanation: 'Cộng hai số.',
      isActive: true,
    }
    expect(questionFormSchema.safeParse(ok).success).toBe(true)
    const dup = questionFormSchema.safeParse({ ...ok, options: ['3', '4', ' 4 ', '6'] })
    expect(dup.success).toBe(false)
    expect(dup.error?.issues[0]?.path).toEqual(['options', 2])
    expect(questionFormSchema.safeParse({ ...ok, correctIndex: '' }).success).toBe(false)
    expect(questionFormSchema.safeParse({ ...ok, options: ['3', '', '5', '6'] }).success).toBe(
      false,
    )
  })
})

describe('Đồng hồ trận đấu: biên', () => {
  it('đồng hồ máy đi lùi (sentAt > receivedAt) ⇒ RTT kẹp về 0, không âm', () => {
    const s = clockSample('2026-11-23T10:00:00Z', 1000, 900)
    expect(s.rttMs).toBe(0)
  })

  it('RTT bằng nhau ⇒ lấy mẫu mới (phản ánh độ lệch gần đây hơn)', () => {
    const a = { offsetMs: 100, rttMs: 80, takenAt: 0 }
    const b = { offsetMs: 140, rttMs: 80, takenAt: 5000 }
    expect(betterSample(a, b)).toBe(b)
  })

  it('đúng 60 s chưa hết hạn mẫu; không có mẫu cũ ⇒ nhận mẫu mới', () => {
    const a = { offsetMs: 100, rttMs: 10, takenAt: 0 }
    const worse = { offsetMs: 900, rttMs: 500, takenAt: 60_000 }
    expect(betterSample(a, worse)).toBe(a)
    expect(betterSample(null, worse)).toBe(worse)
  })

  it('làm tròn lên theo giây: 1000 ms ⇒ 1, 1001 ms ⇒ 2', () => {
    expect(secondsLeft(1000)).toBe(1)
    expect(secondsLeft(1001)).toBe(2)
  })
})
