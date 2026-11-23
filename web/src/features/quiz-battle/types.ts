import type { components } from '@/api/generated/schema'

/** REST (sinh từ OpenAPI). */
export type QuizBattleSubject = components['schemas']['QuizBattleSubjectDto']
export type MatchTicket = components['schemas']['MatchTicketDto']
export type MyMatch = components['schemas']['MyMatchDto']
export type LeaderboardEntry = components['schemas']['LeaderboardEntryDto']
export type AdminQuestion = components['schemas']['AdminQuizBattleQuestionDto']
export type QuestionRequest = components['schemas']['QuizBattleQuestionRequest']
export type MatchStatus = components['schemas']['QuizBattleStatus']
export type LeaderboardPeriod = 'week' | 'all'

/**
 * Hub `/hubs/quiz-battle` — OpenAPI không mô tả hub nên kiểu viết tay theo
 * `docs/realtime-contract.md` mục 4 (nguồn sự thật: `Application/QuizBattle/QuizBattleDtos.cs`).
 */
export type EndReason = 'Completed' | 'OpponentDisconnected' | 'Expired' | 'ServerError'

export interface PlayerState {
  userId: string
  displayName: string
  connected: boolean
  ready: boolean
  score: number
}

export interface QuestionStarted {
  matchId: string
  index: number
  total: number
  text: string
  options: string[]
  startedAt: string
  deadline: string
  durationSeconds: number
}

export interface QuestionResultPlayer {
  userId: string
  choice: number | null
  correct: boolean
  points: number
  score: number
}

export interface QuestionResult {
  matchId: string
  index: number
  correctIndex: number
  explanation: string
  players: QuestionResultPlayer[]
}

export interface FinishedPlayer {
  userId: string
  displayName: string
  score: number
  correctCount: number
  rank: number
  isWinner: boolean
}

export interface MatchFinished {
  matchId: string
  status: 'Finished' | 'Abandoned'
  reason: EndReason
  winnerUserId: string | null
  isDraw: boolean
  players: FinishedPlayer[]
}

export interface MatchStateDto {
  matchId: string
  code: string
  subjectKey: string | null
  questionCount: number
  status: MatchStatus
  players: PlayerState[]
  currentQuestion: QuestionStarted | null
  hasAnsweredCurrent: boolean
  serverTime: string
  result: MatchFinished | null
}

export interface AnswerAck {
  questionIndex: number
  receivedAt: string
}

export interface OpponentJoinedEvent {
  matchId: string
  userId: string
  displayName: string
}
export interface PresenceEvent {
  matchId: string
  userId: string
  connected: boolean
}
export interface PlayerReadyEvent {
  matchId: string
  userId: string
}
export interface MatchStartedEvent {
  matchId: string
  startedAt: string
  questionCount: number
  firstQuestionAt: string
}
export interface OpponentAnsweredEvent {
  matchId: string
  questionIndex: number
  userId: string
}
