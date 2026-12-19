import { describe, expect, it } from 'vitest'

import {
  apiOrigins,
  buildCsp,
  buildPagesHeaders,
  isLanHostTemplate,
  PAGES_LINE_LIMIT,
} from './pagesHeaders.ts'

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

  it('img-src: self, data, blob, API và ảnh https (blog) — không mở http: hay *', () => {
    const csp = buildCsp({ apiBaseUrl: 'https://api.example.com' })
    expect(directive(csp, 'img-src')).toEqual([
      "'self'",
      'data:',
      'blob:',
      'https://api.example.com',
      'https:',
    ])
    expect(directive(csp, 'img-src')).not.toContain('http:')
    expect(directive(csp, 'img-src')).not.toContain('*')
    // Nới img-src không được kéo theo nguồn script/frame.
    expect(directive(csp, 'script-src')).toEqual(["'self'"])
    expect(directive(csp, 'default-src')).toEqual(["'self'"])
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

describe('CSP cho đăng nhập Google (GIS)', () => {
  it('mặc định không mở origin Google, COOP same-origin', () => {
    const csp = buildCsp({ apiBaseUrl: 'https://api.example.com' })
    expect(csp).not.toContain('accounts.google.com')
    expect(buildPagesHeaders({ apiBaseUrl: 'https://api.example.com' })).toContain(
      'Cross-Origin-Opener-Policy: same-origin\n',
    )
  })

  it('googleSignIn mở đúng script/frame/connect/style của GIS và COOP allow-popups', () => {
    const options = { apiBaseUrl: 'https://api.example.com', googleSignIn: true }
    const csp = buildCsp(options)
    expect(directive(csp, 'script-src')).toEqual([
      "'self'",
      'https://accounts.google.com/gsi/client',
    ])
    expect(directive(csp, 'frame-src')).toContain('https://accounts.google.com/gsi/')
    expect(directive(csp, 'connect-src')).toContain('https://accounts.google.com/gsi/')
    expect(directive(csp, 'style-src')).toContain('https://accounts.google.com/gsi/style')
    expect(csp).not.toContain('unsafe-eval')
    expect(buildPagesHeaders(options)).toContain(
      'Cross-Origin-Opener-Policy: same-origin-allow-popups',
    )
  })
})

describe('isLanHostTemplate (Đợt 17)', () => {
  it('nhận URL mẫu {host} của stack demo LAN, không nhận URL thật', () => {
    expect(isLanHostTemplate('http://{host}:5081')).toBe(true)
    expect(isLanHostTemplate('https://api.example.com')).toBe(false)
    expect(isLanHostTemplate('http://localhost:5080')).toBe(false)
  })
})
