/** Đồng hồ giải lao + cảm xúc nhanh (khớp mobile `break_timer.dart`, `reactions.dart`; hợp đồng realtime). */

export interface BreakTimerDto {
  sessionId: string
  running: boolean
  studyMinutes: number
  breakMinutes: number
  startedAt: string | null
  setByUserId: string | null
  serverNow: string
  revision?: number
}

export type ReactionKind = 'understood' | 'slow_down' | 'raise_hand' | 'lower_hand'

export interface ReactionEvent {
  sessionId: string
  fromUserId: string
  kind: ReactionKind
  at: string
}

export interface ReceivedReaction {
  kind: ReactionKind
  fromUserId: string
  /** Giờ máy lúc nhận (ms) — không phụ thuộc lệch đồng hồ server. */
  at: number
}

/** Cấu hình đã nhận + lệch đồng hồ (giờ server − giờ máy lúc nhận). */
export interface TimerState {
  dto: BreakTimerDto
  offsetMs: number
}

export type BreakPhase = 'idle' | 'study' | 'rest'

export interface BreakStatus {
  phase: BreakPhase
  remainingMs: number
}

export function receiveTimer(dto: BreakTimerDto, receivedAtMs: number): TimerState {
  const server = Date.parse(dto.serverNow)
  return { dto, offsetMs: Number.isNaN(server) ? 0 : server - receivedAtMs }
}

/** Bỏ gói tới trễ: số hiệu nhỏ hơn số hiệu đang giữ. */
export function isStale(current: TimerState | null, next: BreakTimerDto): boolean {
  const a = current?.dto.revision ?? 0
  const b = next.revision ?? 0
  return b > 0 && b < a
}

export function statusAt(state: TimerState | null, nowMs: number): BreakStatus {
  const dto = state?.dto
  const started = dto?.startedAt ? Date.parse(dto.startedAt) : Number.NaN
  if (!dto || !dto.running || Number.isNaN(started)) return { phase: 'idle', remainingMs: 0 }
  const study = dto.studyMinutes * 60_000
  const cycle = study + dto.breakMinutes * 60_000
  const elapsed = Math.max(0, nowMs + state!.offsetMs - started)
  const pos = elapsed % cycle
  return pos < study
    ? { phase: 'study', remainingMs: study - pos }
    : { phase: 'rest', remainingMs: cycle - pos }
}

/** `mm:ss` (hoặc `h:mm:ss`), làm tròn lên giây. */
export function formatCountdown(ms: number): string {
  const total = Math.min(359_999, Math.max(0, Math.ceil(ms / 1000)))
  const h = Math.floor(total / 3600)
  const m = Math.floor((total % 3600) / 60)
  const s = total % 60
  const two = (v: number) => String(v).padStart(2, '0')
  return h > 0 ? `${h}:${two(m)}:${two(s)}` : `${two(m)}:${two(s)}`
}

export const HALF_LIFE_MS = 90_000
export const WINDOW_MS = 5 * 60_000

/**
 * Mức hiểu bài 0..1 (giống mobile): trung bình có trọng số giảm nửa sau 90 giây giữa "Đã hiểu" và
 * "Chậm lại", làm trơn Laplace; không có tín hiệu trong 5 phút ⇒ `null`.
 */
export function understandingLevel(reactions: ReceivedReaction[], nowMs: number): number | null {
  let up = 0
  let down = 0
  let any = false
  for (const r of reactions) {
    const age = nowMs - r.at
    if (age > WINDOW_MS) continue
    const w = 0.5 ** (Math.max(0, age) / HALF_LIFE_MS)
    if (r.kind === 'understood') {
      up += w
      any = true
    } else if (r.kind === 'slow_down') {
      down += w
      any = true
    }
  }
  return any ? (up + 1) / (up + down + 2) : null
}

/** Người đang giơ tay (theo lần giơ/hạ gần nhất của từng người). */
export function raisedHands(reactions: ReceivedReaction[]): string[] {
  const last = new Map<string, boolean>()
  for (const r of reactions) {
    if (r.kind === 'raise_hand') last.set(r.fromUserId, true)
    if (r.kind === 'lower_hand') last.set(r.fromUserId, false)
  }
  return [...last].filter(([, up]) => up).map(([id]) => id)
}
