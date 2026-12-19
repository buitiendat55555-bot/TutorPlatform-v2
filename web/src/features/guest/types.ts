/** Hợp đồng khách vào lớp (Đợt 16) — khớp `GuestAccess.cs`/`LiveQuiz.cs` ở backend (JSON camelCase). */
export interface GuestJoined {
  token: string
  guestId: string
  name: string
  sessionId: string
  title: string
  subjectName: string
  tutorName: string
  expiresAt: string
}

export interface LiveQuizQuestion {
  index: number
  question: string
  options: string[]
  opensAt: string
  closesAt: string
  correctIndex: number | null
  explanation: string | null
}

export interface LiveQuizLeader {
  userId: string
  name: string
  score: number
  correctCount: number
  rank: number
}

export interface LiveQuizMyAnswer {
  questionIndex: number
  choice: number
  correct: boolean
  points: number
}

export interface LiveQuiz {
  quizId: string
  sessionId: string
  source: string
  startsAt: string
  endsAt: string
  serverNow: string
  stopped: boolean
  questions: LiveQuizQuestion[]
  leaderboard: LiveQuizLeader[]
  answeredCounts: number[]
  myAnswers: LiveQuizMyAnswer[]
}

export interface GuestRoom {
  guestId: string
  name: string
  sessionId: string
  title: string
  subjectName: string
  tutorName: string
  expiresAt: string
  liveQuiz: LiveQuiz | null
}

export interface LiveQuizScores {
  quizId: string
  sessionId: string
  leaderboard: LiveQuizLeader[]
  answeredCounts: number[]
}

export interface LiveQuizAnswerResult {
  quizId: string
  questionIndex: number
  choice: number
  correct: boolean
  points: number
  totalScore: number
}

export interface LiveQuizEnded {
  quizId: string
  sessionId: string
  endedAt: string
}

export type GuestReactionKind = 'understood' | 'slow_down'
