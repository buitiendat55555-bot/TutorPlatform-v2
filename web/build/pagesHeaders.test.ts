import { describe, expect, it } from 'vitest'

import { apiOrigins, buildCsp, buildPagesHeaders, PAGES_LINE_LIMIT } from './pagesHeaders.ts'

const directive = (csp: string, name: string) =>
  csp
    .split('; ')
    .find((d) => d.startsWith(`${name} `) || d === name)
    ?.split(' ')
    .slice(1)

describe('_headers cho Cloudflare Pages', () => {
  it('connect-src chỉ gồm self + origin API + wss cùng host (bỏ path, dấu /)', () => {
    const csp = buildCsp({ apiBaseUrl: 'https://api.example.com/base/' })
    expect(directive(csp, 'connect-src')).toEqual([
      "'self'",
      'https://api.example.com',
      'wss://api.example.com',
    ])
    expect(directive(csp, 'script-src')).toEqual(["'self'"])
    expect(directive(csp, 'frame-ancestors')).toEqual(["'none'"])
    expect(directive(csp, 'object-src')).toEqual(["'none'"])
    expect(directive(csp, 'form-action')).toContain('https://sandbox.vnpayment.vn')
    expect(csp).toContain('upgrade-insecure-requests')
    expect(csp).not.toContain('unsafe-eval')
  })

  it('API cục bộ http ⇒ ws:// và không ép https', () => {
    expect(apiOrigins('http://localhost:5180')).toEqual({
      http: 'http://localhost:5180',
      ws: 'ws://localhost:5180',
      secure: false,
    })
    const csp = buildCsp({ apiBaseUrl: 'http://localhost:5180' })
    expect(csp).not.toContain('upgrade-insecure-requests')
    expect(buildPagesHeaders({ apiBaseUrl: 'http://localhost:5180' })).not.toContain(
      'Strict-Transport-Security',
    )
  })

  it('từ chối URL không hợp lệ hoặc http ngoài máy cục bộ', () => {
    expect(() => apiOrigins('api.example.com')).toThrow(/absolute URL/)
    expect(() => apiOrigins('http://api.example.com')).toThrow(/https/)
    expect(() => apiOrigins('ftp://api.example.com')).toThrow(/https/)
  })

  it('đủ header bảo mật, cache assets, mỗi dòng trong giới hạn của Pages', () => {
    const file = buildPagesHeaders({ apiBaseUrl: 'https://api.example.com' })
    for (const header of [
      'Content-Security-Policy:',
      'X-Content-Type-Options: nosniff',
      'Referrer-Policy: strict-origin-when-cross-origin',
      'Permissions-Policy: camera=(self), microphone=(self)',
      'X-Frame-Options: DENY',
      'Strict-Transport-Security: max-age=31536000',
    ])
      expect(file).toContain(header)
    expect(file).toMatch(/^\/assets\/\*\n {2}Cache-Control: public, max-age=31536000, immutable$/m)
    expect(file.split('\n').every((l) => l.length <= PAGES_LINE_LIMIT)).toBe(true)
  })
})
