import { describe, expect, it } from 'vitest'

import { resolveApiBaseUrl } from './baseUrl'

describe('resolveApiBaseUrl', () => {
  it('dùng VITE_API_BASE_URL (bỏ dấu / cuối)', () => {
    expect(resolveApiBaseUrl({ VITE_API_BASE_URL: 'https://api.vidu.vn/', DEV: false })).toBe(
      'https://api.vidu.vn',
    )
  })

  it('{host} lấy theo máy đang mở trang (stack demo LAN)', () => {
    const env = { VITE_API_BASE_URL: 'http://{host}:5080', DEV: false }
    expect(resolveApiBaseUrl(env, '192.168.1.5')).toBe('http://192.168.1.5:5080')
    expect(resolveApiBaseUrl(env, 'localhost')).toBe('http://localhost:5080')
    expect(resolveApiBaseUrl(env, '')).toBe('http://localhost:5080')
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
