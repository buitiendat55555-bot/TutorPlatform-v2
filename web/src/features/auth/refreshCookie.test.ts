import { waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it, type MockInstance, vi } from 'vitest'

import { api } from '@/api/client'
import { authResponse } from '@/test/fixtures/auth'
import { apiUrl, problem, server } from '@/test/msw'

import { authStore, REFRESH_TOKEN_KEY, SESSION_GENERATION_KEY } from './authStore'
import { initAuth, refreshSession, sessionRecovery } from './refresh'
import { signOutSession } from './useAuth'

/** Phản hồi giống server khi bật cookie: refresh token nằm trong `Set-Cookie`, body để rỗng. */
function cookieAuth(ttlMs?: number) {
  return { ...authResponse(undefined, ttlMs), refreshToken: '' }
}

interface Seen {
  path: string
  client: string | null
  credentials: RequestCredentials | undefined
  authorization: string | null
  body: unknown
}

/** Ghi lại mọi request tới các đường dẫn cho trước (theo thứ tự) để kiểm header/credentials/body. */
function record(
  handlers: Record<string, (req: Request) => Response | Promise<Response>>,
  method: 'post' | 'get' = 'post',
) {
  const seen: Seen[] = []
  server.use(
    ...Object.entries(handlers).map(([path, respond]) =>
      http[method](apiUrl(path), async ({ request }) => {
        const text = await request.clone().text()
        seen.push({
          path,
          client: request.headers.get('X-Client'),
          credentials: sentCredentials(request.url),
          authorization: request.headers.get('Authorization'),
          body: text ? JSON.parse(text) : undefined,
        })
        return respond(request)
      }),
    ),
  )
  return seen
}

/** Lắng nghe kênh `tp-auth` như một tab khác. */
function peerTab() {
  const channel = new BroadcastChannel('tp-auth')
  const received: unknown[] = []
  channel.onmessage = (e: MessageEvent) => received.push(e.data)
  return { received, post: (m: unknown) => channel.postMessage(m), close: () => channel.close() }
}

/**
 * `credentials` của Request thật truyền vào `fetch` (MSW dựng lại Request nên mất trường này): lấy
 * từ spy trên `globalThis.fetch`, lần gọi gần nhất tới đúng URL.
 */
let fetchSpy: MockInstance<typeof fetch> | null = null
function sentCredentials(url: string): RequestCredentials | undefined {
  const calls = fetchSpy?.mock.calls ?? []
  for (let i = calls.length - 1; i >= 0; i--) {
    const input = calls[i]?.[0]
    if (input instanceof Request && input.url === url) return input.credentials
  }
  return undefined
}

beforeEach(() => {
  fetchSpy = vi.spyOn(globalThis, 'fetch')
})
afterEach(() => {
  fetchSpy?.mockRestore()
  fetchSpy = null
})

const tick = (ms = 30) => new Promise((r) => setTimeout(r, ms))

describe('chế độ body (mặc định, VITE_REFRESH_COOKIE không bật)', () => {
  it('không gửi X-Client, không credentials include; vẫn lưu tp.rt', async () => {
    const auth = authResponse()
    const seen = record({ '/api/auth/login': () => HttpResponse.json(auth) })
    const { data } = await api.POST('/api/auth/login', {
      body: { email: 'a@vidu.vn', password: 'matkhau123' },
    })
    expect(seen[0]?.client).toBeNull()
    expect(seen[0]?.credentials).toBe('same-origin')
    authStore.setSession(data!)
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe(auth.refreshToken)
    expect(localStorage.getItem(SESSION_GENERATION_KEY)).toBeNull()
  })
})

describe('chế độ cookie (VITE_REFRESH_COOKIE=true)', () => {
  let getItem: MockInstance<Storage['getItem']>
  let setItem: MockInstance<Storage['setItem']>

  beforeEach(() => {
    vi.stubEnv('VITE_REFRESH_COOKIE', 'true')
    getItem = vi.spyOn(Storage.prototype, 'getItem')
    setItem = vi.spyOn(Storage.prototype, 'setItem')
  })

  afterEach(() => {
    vi.unstubAllEnvs()
    vi.restoreAllMocks()
  })

  /** Không bao giờ đọc/ghi `tp.rt` (chỉ được xoá bản sót lại). */
  function expectNoRefreshTokenStorage() {
    expect(getItem.mock.calls.filter(([k]) => k === REFRESH_TOKEN_KEY)).toEqual([])
    expect(setItem.mock.calls.filter(([k]) => k === REFRESH_TOKEN_KEY)).toEqual([])
  }

  it('/api/auth/* gửi X-Client: web + credentials include; API khác thì không', async () => {
    const auth = cookieAuth()
    const seen = record({ '/api/auth/login': () => HttpResponse.json(auth) })
    const seenGet = record({ '/api/wallet': () => HttpResponse.json({ available: 0 }) }, 'get')
    const { data } = await api.POST('/api/auth/login', {
      body: { email: 'a@vidu.vn', password: 'matkhau123' },
    })
    expect(seen[0]).toMatchObject({ client: 'web', credentials: 'include' })

    // refreshToken rỗng trong body vẫn là phiên hợp lệ.
    authStore.setSession(data!)
    expect(authStore.getState().status).toBe('authenticated')
    await api.GET('/api/wallet')
    expect(seenGet[0]?.client).toBeNull()
    expect(seenGet[0]?.credentials).toBe('same-origin')
    expectNoRefreshTokenStorage()
  })

  it('khởi động: refresh body rỗng bằng cookie ⇒ khôi phục phiên, không đụng tp.rt', async () => {
    localStorage.setItem(REFRESH_TOKEN_KEY, 'rt-cu-tu-che-do-body')
    setItem.mockClear()
    const fresh = cookieAuth()
    const seen = record({ '/api/auth/refresh': () => HttpResponse.json(fresh) })

    initAuth()
    await waitFor(() => expect(authStore.getState().status).toBe('authenticated'))
    expect(seen).toHaveLength(1)
    expect(seen[0]).toMatchObject({
      client: 'web',
      credentials: 'include',
      authorization: null,
      body: { refreshToken: '' },
    })
    expect(authStore.getAccessToken()).toBe(fresh.accessToken)
    expectNoRefreshTokenStorage()
    // Refresh token cũ sót trong localStorage bị xoá; mã thế hệ phiên không phải token.
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull()
    expect(localStorage.getItem(SESSION_GENERATION_KEY)).toBeTruthy()
    expect(localStorage.getItem(SESSION_GENERATION_KEY)).not.toBe(fresh.accessToken)
  })

  it('khởi động không có cookie (401) ⇒ khách, không hẹn thử lại, không báo logout tab khác', async () => {
    const peer = peerTab()
    const seen = record({
      '/api/auth/refresh': () => problem(401, 'auth.invalid_refresh_token'),
    })
    initAuth()
    await waitFor(() => expect(authStore.getState().status).toBe('anonymous'))
    expect(sessionRecovery.getState()).toBeNull()

    // Khách duyệt trang công khai: không bắn thêm /refresh.
    server.use(http.get(apiUrl('/api/catalog/subjects'), () => HttpResponse.json([])))
    await api.GET('/api/catalog/subjects')
    await tick()
    expect(seen).toHaveLength(1)
    expect(peer.received).toEqual([])
    peer.close()
    expectNoRefreshTokenStorage()
  })

  it('đang đăng nhập mà refresh bị từ chối ⇒ khách và báo logout cho tab khác', async () => {
    authStore.setSession(cookieAuth(30_000))
    record({ '/api/auth/refresh': () => problem(401, 'auth.invalid_refresh_token') })
    initAuth()
    const peer = peerTab()
    await waitFor(() => expect(authStore.getState().status).toBe('anonymous'))
    await tick()
    expect(peer.received).toContainEqual({ type: 'logout' })
    expect(localStorage.getItem(SESSION_GENERATION_KEY)).toBeNull()
    peer.close()
  })

  it('tin nhắn phiên gửi tab khác có mã thế hệ, không chở refresh token', async () => {
    record({
      // Giả sử server lỡ trả token trong body: web vẫn không lưu/không phát đi.
      '/api/auth/refresh': () => HttpResponse.json({ ...cookieAuth(), refreshToken: 'lo-ra' }),
    })
    const peer = peerTab()
    initAuth()
    await waitFor(() => expect(authStore.getState().status).toBe('authenticated'))
    await waitFor(() => expect(peer.received).toHaveLength(1))
    const msg = peer.received[0] as {
      type: string
      generation?: string
      auth: { refreshToken: string }
    }
    expect(msg.type).toBe('session')
    expect(msg.auth.refreshToken).toBe('')
    expect(msg.generation).toBe(localStorage.getItem(SESSION_GENERATION_KEY))
    expect(JSON.stringify(peer.received)).not.toContain('lo-ra')
    peer.close()
    expectNoRefreshTokenStorage()
  })

  it('tab chờ khoá thấy tp.sgen đổi ⇒ đợi phiên qua kênh, không refresh thừa', async () => {
    authStore.setSession(cookieAuth())
    const seen = record({ '/api/auth/refresh': () => HttpResponse.json(cookieAuth()) })
    initAuth()
    await refreshSession()
    seen.length = 0
    const fresh = cookieAuth()
    const peer = peerTab()

    let release: () => void = () => {}
    const held = new Promise<void>((r) => (release = r))
    const original = Object.getOwnPropertyDescriptor(navigator, 'locks')
    Object.defineProperty(navigator, 'locks', {
      configurable: true,
      value: { request: async (_: string, fn: () => Promise<unknown>) => (await held, fn()) },
    })
    try {
      const pending = refreshSession()
      // Tab khác refresh xong: ghi mã thế hệ mới rồi mới phát kênh.
      localStorage.setItem(SESSION_GENERATION_KEY, 'gen-tab-khac')
      release()
      await tick()
      peer.post({ type: 'session', auth: fresh, generation: 'gen-tab-khac' })
      expect(await pending).toBe(fresh.accessToken)
      expect(seen).toHaveLength(0)
      expect(authStore.getSessionMarkerInTab()).toBe('gen-tab-khac')
    } finally {
      if (original) Object.defineProperty(navigator, 'locks', original)
      else delete (navigator as { locks?: unknown }).locks
      peer.close()
    }
    expectNoRefreshTokenStorage()
  })

  it('tab khác đăng nhập ⇒ tab khách nhận phiên mà không ghi tp.rt', async () => {
    record({ '/api/auth/refresh': () => problem(401) })
    initAuth()
    await waitFor(() => expect(authStore.getState().status).toBe('anonymous'))
    const peer = peerTab()
    const auth = cookieAuth()
    peer.post({ type: 'session', auth, generation: 'gen-1' })
    await waitFor(() => expect(authStore.getState().status).toBe('authenticated'))
    expect(authStore.getAccessToken()).toBe(auth.accessToken)
    peer.close()
    expectNoRefreshTokenStorage()
  })

  it('đăng xuất khi access token đã hết hạn ⇒ refresh bằng cookie trước rồi logout', async () => {
    authStore.setSession(cookieAuth(-1000))
    const fresh = cookieAuth()
    const seen = record({
      '/api/auth/refresh': () => HttpResponse.json(fresh),
      '/api/auth/logout': (req) =>
        req.headers.get('Authorization') === `Bearer ${fresh.accessToken}`
          ? new HttpResponse(null, { status: 204 })
          : problem(401),
    })
    initAuth()
    await waitFor(() => expect(seen.some((s) => s.path === '/api/auth/refresh')).toBe(true))
    seen.length = 0
    authStore.setSession(cookieAuth(-1000))

    await signOutSession()
    expect(seen.map((s) => s.path)).toEqual(['/api/auth/refresh', '/api/auth/logout'])
    expect(seen[1]).toMatchObject({
      client: 'web',
      credentials: 'include',
      authorization: `Bearer ${fresh.accessToken}`,
      body: { refreshToken: '' },
    })
    expect(authStore.getState().status).toBe('anonymous')
    expect(authStore.getAccessToken()).toBeNull()
    expectNoRefreshTokenStorage()
  })

  it('đăng xuất lỗi mạng/server ⇒ vẫn xoá phiên cục bộ và báo tab khác', async () => {
    authStore.setSession(cookieAuth())
    initAuth()
    record({ '/api/auth/logout': () => HttpResponse.error() })
    const peer = peerTab()
    await signOutSession()
    expect(authStore.getState().status).toBe('anonymous')
    expect(localStorage.getItem(SESSION_GENERATION_KEY)).toBeNull()
    await waitFor(() => expect(peer.received).toContainEqual({ type: 'logout' }))
    peer.close()
  })
})
