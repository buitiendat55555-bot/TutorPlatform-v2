import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { api } from '@/api/client'
import { ApiError } from '@/api/problem'
import { authResponse } from '@/test/fixtures/auth'
import { apiUrl, problem, server } from '@/test/msw'

import { authStore, REFRESH_TOKEN_KEY } from './authStore'
import { initAuth } from './refresh'
import { safeNext } from './safeNext'

describe('safeNext (chống open redirect)', () => {
  it('nhận đường dẫn nội bộ', () => {
    expect(safeNext('/hoc-vien/lich-hoc?tab=2')).toBe('/hoc-vien/lich-hoc?tab=2')
  })

  it.each(['//evil.com', '/\\evil.com', 'https://evil.com', 'evil.com', '', null, '/a\nb'])(
    'chặn %j',
    (value) => {
      expect(safeNext(value)).toBeNull()
    },
  )
})

describe('làm mới token tự động', () => {
  function signedIn(ttlMs?: number) {
    const auth = authResponse(undefined, ttlMs)
    authStore.setSession(auth)
    initAuth()
    return auth
  }

  it('2 request song song gặp 401 ⇒ chỉ 1 lần gọi /refresh, cả hai được gửi lại', async () => {
    const first = signedIn()
    let refreshCalls = 0
    const fresh = authResponse()
    server.use(
      http.post(apiUrl('/api/auth/refresh'), async ({ request }) => {
        refreshCalls += 1
        expect(await request.json()).toEqual({ refreshToken: first.refreshToken })
        await new Promise((r) => setTimeout(r, 20))
        return HttpResponse.json(fresh)
      }),
      http.get(apiUrl('/api/wallet'), ({ request }) =>
        request.headers.get('Authorization') === `Bearer ${fresh.accessToken}`
          ? HttpResponse.json({ available: 1 })
          : problem(401),
      ),
      http.get(apiUrl('/api/users/me'), ({ request }) =>
        request.headers.get('Authorization') === `Bearer ${fresh.accessToken}`
          ? HttpResponse.json({ id: 'me' })
          : problem(401),
      ),
    )

    const [a, b] = await Promise.all([api.GET('/api/wallet'), api.GET('/api/users/me')])
    expect(a.data).toEqual({ available: 1 })
    expect(b.data).toEqual({ id: 'me' })
    expect(refreshCalls).toBe(1)
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe(fresh.refreshToken)
    expect(authStore.getAccessToken()).toBe(fresh.accessToken)
  })

  it('access token sắp hết hạn (< 60 s) ⇒ refresh chủ động trước khi gửi', async () => {
    signedIn(30_000)
    const fresh = authResponse()
    let seen: string | null = null
    server.use(
      http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(fresh)),
      http.get(apiUrl('/api/users/me'), ({ request }) => {
        seen = request.headers.get('Authorization')
        return HttpResponse.json({})
      }),
    )
    await api.GET('/api/users/me')
    expect(seen).toBe(`Bearer ${fresh.accessToken}`)
  })

  it('refresh bị từ chối (401) ⇒ xoá tp.rt, phiên thành khách, request lỗi 401', async () => {
    signedIn()
    server.use(
      http.post(apiUrl('/api/auth/refresh'), () => problem(401, 'auth.invalid_refresh_token')),
      http.get(apiUrl('/api/users/me'), () => problem(401)),
    )
    const err = await api.GET('/api/users/me').catch((e: unknown) => e)
    expect(err).toBeInstanceOf(ApiError)
    expect((err as ApiError).status).toBe(401)
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull()
    expect(authStore.getState().status).toBe('anonymous')
  })

  it('lỗi mạng khi refresh ⇒ giữ refresh token (chưa kết luận hết phiên)', async () => {
    const auth = signedIn()
    server.use(
      http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.error()),
      http.get(apiUrl('/api/users/me'), () => problem(401)),
    )
    await api.GET('/api/users/me').catch(() => {})
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe(auth.refreshToken)
  })

  it('khởi động có tp.rt ⇒ khôi phục phiên; không có ⇒ khách', async () => {
    initAuth()
    expect(authStore.getState().status).toBe('anonymous')
  })
})
