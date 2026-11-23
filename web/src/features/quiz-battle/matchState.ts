import type {
  MatchFinished,
  MatchStartedEvent,
  MatchStateDto,
  MatchStatus,
  PlayerState,
  QuestionResult,
  QuestionStarted,
} from './types'

/**
 * Pha hiển thị của màn trận:
 * - `waiting`: phòng chờ (mã + sẵn sàng); `countdown`: sau `MatchStarted`, trước câu đầu;
 * - `question`: câu đang mở; `result`: kết quả câu vừa đóng (chờ câu kế);
 * - `between`: vào lại giữa hai câu mà chưa có kết quả câu trước; `finished`: tổng kết.
 */
export type MatchPhase = 'waiting' | 'countdown' | 'question' | 'result' | 'between' | 'finished'

export interface MatchView {
  matchId: string
  code: string
  subjectKey: string | null
  questionCount: number
  status: MatchStatus
  players: PlayerState[]
  phase: MatchPhase
  firstQuestionAt: string | null
  question: QuestionStarted | null
  /** Đáp án mình đã chọn cho câu đang mở (`null` khi chưa chọn hoặc vào lại mà không biết đã chọn gì). */
  myChoice: number | null
  answered: boolean
  opponentAnswered: boolean
  lastResult: QuestionResult | null
  finished: MatchFinished | null
}

export type MatchAction =
  | { type: 'joined'; state: MatchStateDto }
  | { type: 'opponentJoined'; userId: string; displayName: string }
  | { type: 'presence'; userId: string; connected: boolean }
  | { type: 'ready'; userId: string }
  | { type: 'started'; event: MatchStartedEvent }
  | { type: 'question'; question: QuestionStarted }
  | { type: 'opponentAnswered'; userId: string; questionIndex: number }
  | { type: 'pick'; choice: number; index: number }
  | { type: 'pickFailed'; index: number }
  | { type: 'result'; result: QuestionResult }
  | { type: 'finished'; result: MatchFinished }

export function fromSnapshot(s: MatchStateDto, prev: MatchView | null): MatchView {
  const q = s.currentQuestion
  const sameQuestion = q !== null && prev?.question?.index === q.index
  let phase: MatchPhase
  if (s.result || s.status === 'Finished' || s.status === 'Abandoned') phase = 'finished'
  else if (s.status === 'Waiting') phase = 'waiting'
  else if (q) phase = 'question'
  else if (prev?.lastResult) phase = 'result'
  else if (prev?.phase === 'countdown') phase = 'countdown'
  else phase = 'between'
  return {
    matchId: s.matchId,
    code: s.code,
    subjectKey: s.subjectKey,
    questionCount: Number(s.questionCount),
    status: s.status,
    players: s.players.map((p) => ({ ...p, score: Number(p.score) })),
    phase,
    firstQuestionAt: prev?.firstQuestionAt ?? null,
    question: q,
    myChoice: sameQuestion ? (prev?.myChoice ?? null) : null,
    answered: s.hasAnsweredCurrent || (sameQuestion && Boolean(prev?.answered)),
    opponentAnswered: sameQuestion ? Boolean(prev?.opponentAnswered) : false,
    lastResult: prev?.lastResult ?? null,
    finished: s.result ?? prev?.finished ?? null,
  }
}

function updatePlayer(v: MatchView, userId: string, patch: Partial<PlayerState>): PlayerState[] {
  return v.players.map((p) => (p.userId === userId ? { ...p, ...patch } : p))
}

/** Reducer thuần của màn trận (sự kiện hub + thao tác người chơi). `myId` để bỏ qua sự kiện của chính mình. */
export function matchReducer(myId: string) {
  return (v: MatchView | null, a: MatchAction): MatchView | null => {
    if (a.type === 'joined') return fromSnapshot(a.state, v)
    if (!v) return v
    // Đã tổng kết thì bỏ qua sự kiện muộn (trừ ảnh chụp `joined`).
    if (v.phase === 'finished' && a.type !== 'finished') return v
    switch (a.type) {
      case 'opponentJoined':
        if (v.players.some((p) => p.userId === a.userId)) return v
        return {
          ...v,
          players: [
            ...v.players,
            {
              userId: a.userId,
              displayName: a.displayName,
              connected: false,
              ready: false,
              score: 0,
            },
          ],
        }
      case 'presence':
        return {
          ...v,
          players: updatePlayer(
            v,
            a.userId,
            // Mất kết nối khi chưa bắt đầu ⇒ server bỏ trạng thái sẵn sàng (phải Ready lại).
            a.connected || v.status !== 'Waiting'
              ? { connected: a.connected }
              : { connected: false, ready: false },
          ),
        }
      case 'ready':
        return { ...v, players: updatePlayer(v, a.userId, { ready: true }) }
      case 'started':
        return {
          ...v,
          status: 'InProgress',
          phase: 'countdown',
          firstQuestionAt: a.event.firstQuestionAt,
          questionCount: Number(a.event.questionCount),
        }
      case 'question':
        if (v.question?.index === a.question.index && v.phase === 'question') return v
        return {
          ...v,
          status: 'InProgress',
          phase: 'question',
          question: a.question,
          myChoice: null,
          answered: false,
          opponentAnswered: false,
        }
      case 'opponentAnswered':
        if (a.userId === myId || v.question?.index !== a.questionIndex) return v
        return { ...v, opponentAnswered: true }
      case 'pick':
        if (v.phase !== 'question' || v.answered || v.question?.index !== a.index) return v
        return { ...v, myChoice: a.choice, answered: true }
      case 'pickFailed':
        if (v.question?.index !== a.index) return v
        return { ...v, myChoice: null, answered: false }
      case 'result':
        return {
          ...v,
          phase: 'result',
          lastResult: a.result,
          players: v.players.map((p) => {
            const r = a.result.players.find((x) => x.userId === p.userId)
            return r ? { ...p, score: Number(r.score) } : p
          }),
        }
      case 'finished':
        return {
          ...v,
          status: a.result.status,
          phase: 'finished',
          finished: a.result,
          players: v.players.map((p) => {
            const r = a.result.players.find((x) => x.userId === p.userId)
            return r ? { ...p, score: Number(r.score) } : p
          }),
        }
    }
  }
}

export type Outcome =
  'win' | 'loss' | 'draw' | 'winByForfeit' | 'lossByForfeit' | 'expired' | 'serverError'

/** Kết cục từ góc nhìn của mình. */
export function outcomeFor(f: MatchFinished, myId: string): Outcome {
  if (f.reason === 'Expired') return 'expired'
  if (f.reason === 'ServerError') return 'serverError'
  if (f.reason === 'OpponentDisconnected')
    return f.winnerUserId === myId ? 'winByForfeit' : 'lossByForfeit'
  if (f.isDraw) return 'draw'
  return f.winnerUserId === myId ? 'win' : 'loss'
}

/** XP gợi ý (theo hợp đồng 4.4): chơi hết +10, thắng thêm +25; trận bỏ dở không cộng. */
export const XP_PLAYED = 10
export const XP_WON = 25
export function xpFor(outcome: Outcome): number {
  if (outcome === 'win') return XP_PLAYED + XP_WON
  if (outcome === 'loss' || outcome === 'draw') return XP_PLAYED
  return 0
}

export const OPTION_KEYS = ['A', 'B', 'C', 'D'] as const
