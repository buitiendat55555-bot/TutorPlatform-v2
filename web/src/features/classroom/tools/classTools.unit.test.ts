import { describe, expect, it } from 'vitest'

import {
  formatCountdown,
  isStale,
  raisedHands,
  receiveTimer,
  statusAt,
  understandingLevel,
  type BreakTimerDto,
} from './classToolsLogic'

const t0 = Date.parse('2030-01-07T12:00:00Z')
const dto = (over: Partial<BreakTimerDto> = {}): BreakTimerDto => ({
  sessionId: 's1',
  running: true,
  studyMinutes: 25,
  breakMinutes: 5,
  startedAt: new Date(t0).toISOString(),
  setByUserId: 't',
  serverNow: new Date(t0).toISOString(),
  revision: 1,
  ...over,
})

describe('đồng hồ giải lao (web)', () => {
  it('học → nghỉ → học theo chu kỳ, bù lệch đồng hồ máy theo serverNow', () => {
    const s = receiveTimer(dto(), t0)
    expect(statusAt(s, t0)).toEqual({ phase: 'study', remainingMs: 25 * 60_000 })
    expect(statusAt(s, t0 + 26 * 60_000).phase).toBe('rest')
    expect(statusAt(s, t0 + 31 * 60_000)).toEqual({ phase: 'study', remainingMs: 24 * 60_000 })
    // Máy chậm 30 giây so với server.
    const late = receiveTimer(dto({ serverNow: new Date(t0 + 30_000).toISOString() }), t0)
    expect(statusAt(late, t0).remainingMs).toBe(24.5 * 60_000)
    expect(statusAt(receiveTimer(dto({ running: false, startedAt: null }), t0), t0).phase).toBe(
      'idle',
    )
    expect(statusAt(null, t0).phase).toBe('idle')
  })

  it('gói tới trễ (số hiệu nhỏ hơn) bị bỏ; mm:ss làm tròn lên', () => {
    const current = receiveTimer(dto({ revision: 3 }), t0)
    expect(isStale(current, dto({ revision: 2 }))).toBe(true)
    expect(isStale(current, dto({ revision: 4 }))).toBe(false)
    expect(isStale(null, dto())).toBe(false)
    expect(formatCountdown(25 * 60_000)).toBe('25:00')
    expect(formatCountdown(59_001)).toBe('01:00')
    expect(formatCountdown(3_605_000)).toBe('1:00:05')
  })
})

describe('mức hiểu bài + giơ tay (web)', () => {
  const r = (
    kind: 'understood' | 'slow_down' | 'raise_hand' | 'lower_hand',
    at = t0,
    from = 'u1',
  ) => ({
    kind,
    fromUserId: from,
    at,
  })

  it('giống mobile: làm trơn, giảm theo thời gian, bỏ sau 5 phút', () => {
    expect(understandingLevel([], t0)).toBeNull()
    expect(understandingLevel([r('understood')], t0)).toBeCloseTo(2 / 3)
    expect(understandingLevel([r('slow_down')], t0)).toBeCloseTo(1 / 3)
    expect(understandingLevel([r('slow_down', t0 - 180_000), r('understood')], t0)).toBeCloseTo(
      2 / 3.25,
    )
    expect(understandingLevel([r('slow_down', t0 - 6 * 60_000)], t0)).toBeNull()
  })

  it('giơ tay theo từng người, hạ tay gần nhất thắng', () => {
    expect(
      raisedHands([r('raise_hand', t0, 'a'), r('raise_hand', t0, 'b'), r('lower_hand', t0, 'a')]),
    ).toEqual(['b'])
  })
})
