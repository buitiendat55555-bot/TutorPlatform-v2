import type { AiMessage } from './api'
import type { AnswerState } from './components/AnswerBlock'
import type { LiveTurn } from './useAssistantStream'

export interface Turn {
  key: string
  question: string
  questionAt?: string
  answer?: AiMessage
}

/** Ghép tin user + tin assistant kế tiếp thành một "đề mục + khối trả lời". */
export function pairTurns(messages: AiMessage[]): Turn[] {
  const turns: Turn[] = []
  for (const m of messages) {
    if (m.role === 'User') turns.push({ key: m.id, question: m.content, questionAt: m.createdAt })
    else {
      const last = turns[turns.length - 1]
      if (last && !last.answer) last.answer = m
      else turns.push({ key: m.id, question: '', answer: m })
    }
  }
  return turns
}

export const STATE_OF: Record<AiMessage['status'], AnswerState> = {
  Completed: 'done',
  Cancelled: 'stopped',
  TimedOut: 'timeout',
  Failed: 'failed',
  Moderated: 'moderated',
}

export function liveState(turn: LiveTurn): AnswerState {
  switch (turn.phase) {
    case 'error':
      return turn.errorCode === 'ai.timeout' ? 'timeout' : 'failed'
    case 'idle':
      return 'done'
    default:
      return turn.phase
  }
}
