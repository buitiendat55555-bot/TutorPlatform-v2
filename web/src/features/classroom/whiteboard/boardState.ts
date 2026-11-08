import type { Stroke } from './tools'

export type BoardAction =
  | { type: 'reset'; strokes: Stroke[] }
  | { type: 'add'; stroke: Stroke }
  | { type: 'remove'; ids: readonly string[] }
  | { type: 'clear' }

/**
 * Danh sách nét theo thứ tự vẽ. `add` bỏ trùng theo `id` (nét gửi lúc mình đang join có thể vừa
 * nằm trong `strokes` của `JoinSession` vừa tới qua `StrokeDrawn` — hợp đồng §3).
 */
export function boardReducer(state: Stroke[], action: BoardAction): Stroke[] {
  switch (action.type) {
    case 'reset': {
      const seen = new Set<string>()
      return action.strokes.filter((s) => (seen.has(s.id) ? false : (seen.add(s.id), true)))
    }
    case 'add':
      return state.some((s) => s.id === action.stroke.id) ? state : [...state, action.stroke]
    case 'remove': {
      const ids = new Set(action.ids)
      return state.filter((s) => !ids.has(s.id))
    }
    case 'clear':
      return []
  }
}

let counter = 0

/** Id nét: 1–64 ký tự `[A-Za-z0-9_.:-]`, duy nhất trong phòng (gắn tiền tố người vẽ). */
export function newStrokeId(userId: string): string {
  counter = (counter + 1) % 1_000_000
  const who = userId.replace(/[^A-Za-z0-9]/g, '').slice(0, 12)
  return `${who}.${Date.now().toString(36)}.${counter.toString(36)}.${Math.random().toString(36).slice(2, 6)}`
}
