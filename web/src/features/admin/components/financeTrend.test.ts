import { describe, expect, it } from 'vitest'

import { compactVnd, niceMax } from './trendScale'

describe('trục biểu đồ dòng tiền', () => {
  it('niceMax làm tròn lên mức 1–2–2,5–5 × 10ⁿ chia 4 vạch', () => {
    expect(niceMax(0)).toBe(1)
    expect(niceMax(1_500_000)).toBe(2_000_000)
    expect(niceMax(30_000)).toBe(40_000)
    expect(niceMax(900_000)).toBe(1_000_000)
  })

  it('compactVnd rút gọn nhãn trục', () => {
    expect(compactVnd(0)).toBe('0')
    expect(compactVnd(45_000)).toBe('45 N')
    expect(compactVnd(1_250_000)).toBe('1,3 tr')
    expect(compactVnd(2_000_000_000)).toBe('2 tỷ')
  })
})
