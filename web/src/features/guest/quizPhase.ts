import type { LiveQuiz, LiveQuizLeader, LiveQuizMyAnswer, LiveQuizScores } from './types'

/**
 * Giai đoạn kiểm tra nhanh tại thời điểm `now` (giờ server ước lượng), suy hoàn toàn từ các mốc
 * server gửi (`startsAt`, `opensAt`/`closesAt` từng câu, `endsAt`): đếm ngược → câu i mở → xem
 * đáp án câu i → … → kết thúc. Client không tự đặt giờ nên mọi máy đồng bộ với nhau.
 */
export type QuizPhase =
  | { kind: 'countdown'; msLeft: number }
  | { kind: 'question'; index: number; msLeft: number; totalMs: number }
  | { kind: 'reveal'; index: number; msLeft: number }
  | { kind: 'finished' }

export function quizPhase(quiz: LiveQuiz, now: number): QuizPhase {
  const ends = Date.parse(quiz.endsAt)
  if (quiz.stopped || now >= ends) return { kind: 'finished' }
  const starts = Date.parse(quiz.startsAt)
  if (now < starts) return { kind: 'countdown', msLeft: starts - now }
  for (const q of quiz.questions) {
    const opens = Date.parse(q.opensAt)
    const closes = Date.parse(q.closesAt)
    if (now < opens) return { kind: 'reveal', index: q.index - 1, msLeft: opens - now }
    if (now < closes)
      return { kind: 'question', index: q.index, msLeft: closes - now, totalMs: closes - opens }
  }
  const last = quiz.questions.at(-1)
  return last ? { kind: 'reveal', index: last.index, msLeft: ends - now } : { kind: 'finished' }
}

/** Độ lệch giờ server − giờ máy (ms) từ `serverNow` của gói tin vừa nhận. */
export const clockOffset = (serverNow: string, receivedAt: number) =>
  Date.parse(serverNow) - receivedAt

export const secondsLeft = (ms: number) => Math.max(0, Math.ceil(ms / 1000))

/** Áp bảng xếp hạng mới (bỏ qua gói của lần kiểm tra khác). */
export function applyScores(quiz: LiveQuiz, scores: LiveQuizScores): LiveQuiz {
  if (scores.quizId !== quiz.quizId) return quiz
  return { ...quiz, leaderboard: scores.leaderboard, answeredCounts: scores.answeredCounts }
}

/** Thêm câu trả lời của mình (không trùng câu). */
export function withMyAnswer(quiz: LiveQuiz, answer: LiveQuizMyAnswer): LiveQuiz {
  if (quiz.myAnswers.some((a) => a.questionIndex === answer.questionIndex)) return quiz
  return { ...quiz, myAnswers: [...quiz.myAnswers, answer] }
}

/**
 * Gộp ảnh chụp mới (đáp án các câu đã đóng) mà không mất câu trả lời mình đã biết. Ảnh chụp có thể
 * về SAU sự kiện "gia sư dừng" (server chụp trước lúc dừng) ⇒ đã dừng thì giữ dừng và giữ `endsAt` sớm.
 */
export function mergeSnapshot(current: LiveQuiz | null, next: LiveQuiz): LiveQuiz {
  if (!current || current.quizId !== next.quizId) return next
  const mine = [...next.myAnswers]
  for (const a of current.myAnswers)
    if (!mine.some((m) => m.questionIndex === a.questionIndex)) mine.push(a)
  const stopped = current.stopped || next.stopped
  const endsAt =
    current.stopped && Date.parse(current.endsAt) < Date.parse(next.endsAt)
      ? current.endsAt
      : next.endsAt
  return { ...next, myAnswers: mine, stopped, endsAt }
}

export function myEntry(leaderboard: LiveQuizLeader[], guestId: string) {
  return leaderboard.find((e) => e.userId === guestId)
}

/** Top 3 thật sự: có điểm và hạng ≤ 3. */
export function isTop3(leaderboard: LiveQuizLeader[], guestId: string) {
  const me = myEntry(leaderboard, guestId)
  return !!me && me.score > 0 && me.rank <= 3
}

export const OPTION_KEYS = ['A', 'B', 'C', 'D'] as const
