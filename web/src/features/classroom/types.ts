import type { Stroke } from './whiteboard/tools'

/** Sự kiện/kiểu dữ liệu của `/hubs/classroom` (docs/realtime-contract.md §3). */
export interface Participant {
  userId: string
  fullName: string
}

export interface ClassroomJoined {
  sessionId: string
  strokes: Stroke[]
  participants: Participant[]
  breakTimer?: import('./tools/classToolsLogic').BreakTimerDto | null
}

export interface PeerEvent {
  sessionId: string
  userId: string
  fullName?: string
}

export interface StrokeDrawnEvent {
  sessionId: string
  userId: string
  stroke: Stroke
}

export interface StrokeUndoneEvent {
  sessionId: string
  userId: string
  strokeId: string
}

export interface SignalEvent {
  sessionId: string
  fromUserId: string
  type: 'offer' | 'answer' | 'ice' | 'hangup'
  payload: unknown
}

export interface SnapshotDto {
  id: string
  strokeCount: number
  createdAt: string
}
