import { describe, expect, it } from 'vitest'

import { resolveApiBaseUrl } from './baseUrl'

describe('resolveApiBaseUrl', () => {
  it('dùng VITE_API_BASE_URL (bỏ dấu / cuối)', () => {
    expect(resolveApiBaseUrl({ VITE_API_BASE_URL: 'https://api.vidu.vn/', DEV: false })).toBe(
      'https://api.vidu.vn',
    )
  })

  it('dev thiếu biến ⇒ localhost:5080', () => {
    expect(resolveApiBaseUrl({ DEV: true })).toBe('http://localhost:5080')
  })

  it('production thiếu biến ⇒ lỗi rõ, không âm thầm gọi localhost', () => {
    expect(() => resolveApiBaseUrl({ VITE_API_BASE_URL: ' ', DEV: false })).toThrow(
      /VITE_API_BASE_URL/,
    )
  })
})
