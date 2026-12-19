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
  /** Đợt 17: hỏi đáp + các câu mình đã thích. */
  qna?: QnaState | null
  /** Vé máy chiếu (chỉ xem). */
  presenter?: boolean
  /** Đợt 17: bình chọn nhanh hiện hành + lựa chọn của mình. */
  poll?: PollState | null
}

/** Hỏi đáp kiểu Slido (Đợt 17) — không có tên người hỏi. */
export interface QnaQuestion {
  id: string
  text: string
  likes: number
  answered: boolean
  fromGuest: boolean
  createdAt: string
}

export interface Qna {
  sessionId: string
  questions: QnaQuestion[]
}

export interface QnaState {
  qna: Qna
  liked: string[]
}

/** Bình chọn nhanh (Đợt 17): 2–4 lựa chọn, ẩn danh, đổi được khi còn mở. */
export interface PollOption {
  index: number
  text: string
  votes: number
}

export interface Poll {
  sessionId: string
  pollId: string
  question: string
  options: PollOption[]
  totalVotes: number
  closed: boolean
  createdAt: string
}

export interface PollState {
  sessionId: string
  poll: Poll | null
  myVote: number | null
}

/** `POST /api/classroom/guest/present` — vé máy chiếu cho `/trinh-chieu/:code`. */
export interface GuestPresenter {
  token: string
  sessionId: string
  code: string
  title: string
  subjectName: string
  tutorName: string
  expiresAt: string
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
