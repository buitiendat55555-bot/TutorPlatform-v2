import { describe, expect, it } from 'vitest'

import { isGuestCode, normalizeGuestName } from './api'
import { applyScores, isTop3, mergeSnapshot, quizPhase, withMyAnswer } from './quizPhase'
import type { LiveQuiz } from './types'

const T0 = Date.parse('2026-12-19T13:00:00Z')
const at = (s: number) => new Date(T0 + s * 1000).toISOString()

function quiz(over: Partial<LiveQuiz> = {}): LiveQuiz {
  return {
    quizId: 'q1',
    sessionId: 's1',
    source: 'lecture',
    startsAt: at(0),
    endsAt: at(78),
    serverNow: at(-5),
    stopped: false,
    questions: [0, 1, 2].map((i) => ({
      index: i,
      question: `Câu ${i + 1}`,
      options: ['A', 'B', 'C', 'D'],
      opensAt: at(i * 26),
      closesAt: at(i * 26 + 20),
      correctIndex: null,
      explanation: null,
    })),
    leaderboard: [],
    answeredCounts: [0, 0, 0],
    myAnswers: [],
    ...over,
  }
}

describe('quizPhase', () => {
  it('đếm ngược → câu mở → xem đáp án → câu sau → kết thúc', () => {
    expect(quizPhase(quiz(), T0 - 3000)).toEqual({ kind: 'countdown', msLeft: 3000 })
    expect(quizPhase(quiz(), T0 + 5000)).toEqual({
      kind: 'question',
      index: 0,
      msLeft: 15000,
      totalMs: 20000,
    })
    expect(quizPhase(quiz(), T0 + 22000)).toEqual({ kind: 'reveal', index: 0, msLeft: 4000 })
    expect(quizPhase(quiz(), T0 + 27000)).toMatchObject({ kind: 'question', index: 1 })
    expect(quizPhase(quiz(), T0 + 75000)).toMatchObject({ kind: 'reveal', index: 2 })
    expect(quizPhase(quiz(), T0 + 78000)).toEqual({ kind: 'finished' })
  })

  it('gia sư dừng sớm ⇒ kết thúc ngay', () => {
    expect(quizPhase(quiz({ stopped: true }), T0 + 5000)).toEqual({ kind: 'finished' })
  })
})

describe('bảng xếp hạng và câu trả lời', () => {
  const board = [
    { userId: 'a', name: 'An', score: 150, correctCount: 1, rank: 1 },
    { userId: 'g', name: 'Lan (khách)', score: 0, correctCount: 0, rank: 2 },
  ]

  it('applyScores bỏ qua gói của lần kiểm tra khác', () => {
    const q = quiz()
    expect(
      applyScores(q, {
        quizId: 'khac',
        sessionId: 's1',
        leaderboard: board,
        answeredCounts: [2, 0, 0],
      }),
    ).toBe(q)
    expect(
      applyScores(q, {
        quizId: 'q1',
        sessionId: 's1',
        leaderboard: board,
        answeredCounts: [2, 0, 0],
      }).leaderboard,
    ).toBe(board)
  })

  it('top 3 cần có điểm', () => {
    expect(isTop3(board, 'a')).toBe(true)
    expect(isTop3(board, 'g')).toBe(false)
    expect(isTop3(board, 'x')).toBe(false)
  })

  it('withMyAnswer không trùng câu; mergeSnapshot giữ câu trả lời đã biết', () => {
    const mine = { questionIndex: 0, choice: 1, correct: true, points: 137 }
    const q = withMyAnswer(quiz(), mine)
    expect(withMyAnswer(q, { ...mine, choice: 2 }).myAnswers).toHaveLength(1)
    const merged = mergeSnapshot(q, quiz({ serverNow: at(21) }))
    expect(merged.myAnswers).toEqual([mine])
    expect(mergeSnapshot(q, quiz({ quizId: 'q2' })).myAnswers).toEqual([])
  })

  it('ảnh chụp cũ về sau sự kiện "dừng" không làm kiểm tra chạy lại', () => {
    const stopped = { ...quiz(), stopped: true, endsAt: at(30) }
    const late = mergeSnapshot(stopped, quiz({ serverNow: at(29) }))
    expect(late.stopped).toBe(true)
    expect(late.endsAt).toBe(at(30))
    expect(quizPhase(late, T0 + 29000)).toEqual({ kind: 'finished' })
  })
})

describe('mã và tên khách', () => {
  it('mã đúng 6 chữ số', () => {
    expect(isGuestCode('123456')).toBe(true)
    expect(isGuestCode('12345')).toBe(false)
    expect(isGuestCode('12a456')).toBe(false)
  })

  it('tên gộp khoảng trắng, chặn rỗng/quá dài/ký tự điều khiển', () => {
    expect(normalizeGuestName('  Cô   Lan ')).toBe('Cô Lan')
    expect(normalizeGuestName('   ')).toBeNull()
    expect(normalizeGuestName('a'.repeat(41))).toBeNull()
    expect(normalizeGuestName('An‮evil')).toBeNull()
    expect(normalizeGuestName('An\u0007')).toBeNull()
  })
})
