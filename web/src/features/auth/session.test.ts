import { act, screen, waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it, vi } from 'vitest'

import { api } from '@/api/client'
import { parseRetryAfter } from '@/api/problem'
import { hubManager } from '@/lib/realtime/hubManager'
import { authResponse, meResponse, studentUser, tutorUser } from '@/test/fixtures/auth'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { authStore, REFRESH_TOKEN_KEY } from './authStore'
import { initAuth, refreshSession, retrySessionNow, sessionRecovery } from './refresh'

/** "Tab khác": một kênh `tp-auth` riêng, như tab thứ hai của cùng trình duyệt. */
function otherTab() {
  const channel = new BroadcastChannel('tp-auth')
  return {
    post: (msg: unknown) => channel.postMessage(msg),
    close: () => channel.close(),
  }
}

function countRefreshCalls(respond: () => Response) {
  const calls = { count: 0 }
  server.use(
    http.post(apiUrl('/api/auth/refresh'), () => {
      calls.count += 1
      return respond()
    }),
  )
  return calls
}

describe('Retry-After', () => {
  it('đọc số giây hoặc ngày HTTP', () => {
    expect(parseRetryAfter('12')).toBe(12_000)
    const now = Date.parse('2026-11-08T00:00:00Z')
    expect(parseRetryAfter('Sun, 08 Nov 2026 00:00:30 GMT', now)).toBe(30_000)
    expect(parseRetryAfter('abc')).toBeUndefined()
    expect(parseRetryAfter(null)).toBeUndefined()
  })
})

describe('refresh: chỉ 400/401/403 mới xoá phiên', () => {
  function signedIn() {
    const auth = authResponse()
    authStore.setSession(auth)
    initAuth()
    return auth
  }

  it.each([400, 401, 403])('%i ⇒ xoá tp.rt, thành khách', async (status) => {
    signedIn()
    countRefreshCalls(() => problem(status, 'auth.invalid_refresh_token'))
    expect(await refreshSession()).toBeNull()
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull()
    expect(authStore.getState().status).toBe('anonymous')
  })

  it.each([408, 429, 404, 500, 503])('%i ⇒ lỗi tạm: giữ tp.rt, vẫn đăng nhập', async (status) => {
    const auth = signedIn()
    countRefreshCalls(() => problem(status))
    await refreshSession()
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe(auth.refreshToken)
    expect(authStore.getState().status).toBe('authenticated')
  })

  it('429 + Retry-After ⇒ không gọi lại /refresh trước hạn, không báo logout cho tab khác', async () => {
    const auth = signedIn()
    const received: unknown[] = []
    const peer = new BroadcastChannel('tp-auth')
    peer.onmessage = (e) => received.push(e.data)
    const calls = countRefreshCalls(
      () =>
        new HttpResponse(JSON.stringify({ status: 429, code: 'rate_limited' }), {
          status: 429,
          headers: { 'Content-Type': 'application/problem+json', 'Retry-After': '30' },
        }),
    )
    await refreshSession()
    await refreshSession()
    await refreshSession()
    expect(calls.count).toBe(1)
    // Token cũ còn hạn thì vẫn dùng được trong lúc chờ.
    expect(await refreshSession()).toBe(auth.accessToken)
    await new Promise((r) => setTimeout(r, 20))
    expect(received).toEqual([])
    peer.close()
  })
})

describe('khởi động khi máy chủ/mạng lỗi tạm', () => {
  afterEach(() => vi.useRealTimers())

  it('còn tp.rt mà lỗi mạng ⇒ không thành khách; thử lại có backoff; thành công ⇒ đăng nhập', async () => {
    localStorage.setItem(REFRESH_TOKEN_KEY, 'rt-start')
    let fail = true
    const fresh = authResponse()
    const calls = countRefreshCalls(() => (fail ? HttpResponse.error() : HttpResponse.json(fresh)))
    initAuth()
    await waitFor(() => expect(sessionRecovery.getState()?.attempt).toBe(1))
    expect(authStore.getState().status).toBe('unknown')
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe('rt-start')

    // Request của trang công khai trong lúc chờ hẹn không bắn thêm /refresh.
    server.use(http.get(apiUrl('/api/catalog/subjects'), () => HttpResponse.json([])))
    await api.GET('/api/catalog/subjects').catch(() => {})
    expect(calls.count).toBe(1)

    fail = false
    act(() => retrySessionNow())
    await waitFor(() => expect(authStore.getState().status).toBe('authenticated'))
    expect(sessionRecovery.getState()).toBeNull()
    expect(calls.count).toBe(2)
  })

  it('hẹn tự thử lại theo backoff (1 s) khi không bấm gì', async () => {
    vi.useFakeTimers({ shouldAdvanceTime: true })
    localStorage.setItem(REFRESH_TOKEN_KEY, 'rt-start')
    let fail = true
    const calls = countRefreshCalls(() => (fail ? problem(503) : HttpResponse.json(authResponse())))
    initAuth()
    await vi.waitFor(() => expect(sessionRecovery.getState()?.attempt).toBe(1))
    fail = false
    await vi.advanceTimersByTimeAsync(1000)
    await vi.waitFor(() => expect(authStore.getState().status).toBe('authenticated'))
    expect(calls.count).toBe(2)
  })

  it('màn chờ của trang cần đăng nhập báo "chưa kết nối được" + nút thử lại', async () => {
    localStorage.setItem(REFRESH_TOKEN_KEY, 'rt-start')
    countRefreshCalls(() => HttpResponse.error())
    renderRoute('/hoc-vien/lich-hoc')
    expect(await screen.findByText('Chưa kết nối được máy chủ')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Thử lại ngay' })).toBeInTheDocument()
  })
})

describe('đồng bộ giữa các tab', () => {
  it('tab chờ khoá thấy tp.rt đã đổi ⇒ đợi phiên mới qua kênh, không refresh thừa', async () => {
    authStore.setSession(authResponse())
    const calls = countRefreshCalls(() => HttpResponse.json(authResponse()))
    initAuth()
    // Lần refresh lúc khởi động của chính tab này xong trước.
    await refreshSession()
    calls.count = 0
    const fresh = authResponse()
    const tab = otherTab()

    // Giả lập navigator.locks: tab khác đang giữ khoá, refresh xong (ghi tp.rt) rồi mới phát kênh.
    let release: () => void = () => {}
    const held = new Promise<void>((r) => (release = r))
    const original = Object.getOwnPropertyDescriptor(navigator, 'locks')
    Object.defineProperty(navigator, 'locks', {
      configurable: true,
      value: { request: async (_: string, fn: () => Promise<unknown>) => (await held, fn()) },
    })
    try {
      const pending = refreshSession()
      localStorage.setItem(REFRESH_TOKEN_KEY, fresh.refreshToken)
      release()
      await new Promise((r) => setTimeout(r, 30))
      tab.post({ type: 'session', auth: fresh })
      expect(await pending).toBe(fresh.accessToken)
      expect(calls.count).toBe(0)
    } finally {
      if (original) Object.defineProperty(navigator, 'locks', original)
      else delete (navigator as { locks?: unknown }).locks
      tab.close()
    }
  })

  it('tab khác đăng xuất rồi tài khoản khác đăng nhập ⇒ cache và hub của người trước bị xoá', async () => {
    signInStudent()
    server.use(
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 }),
      ),
    )
    const { queryClient } = renderRoute('/hoc-vien/lich-hoc')
    await screen.findByRole('heading', { level: 1, name: 'Lịch học' })
    await waitFor(() => expect(queryClient.getQueryData(['me'])).toBeTruthy())
    await waitFor(() => expect(hubManager.getStatus('notifications')).toBe('connected'))
    const stopAll = vi.spyOn(hubManager, 'stopAll')

    const tab = otherTab()
    tab.post({ type: 'logout' })
    await waitFor(() => expect(authStore.getState().status).toBe('anonymous'))
    expect(queryClient.getQueryCache().getAll()).toHaveLength(0)
    expect(stopAll).toHaveBeenCalled()

    server.use(http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))))
    tab.post({ type: 'session', auth: authResponse(tutorUser) })
    await waitFor(() => expect(authStore.getState().user?.id).toBe(tutorUser.id))
    const me = queryClient.getQueryData<{ id: string }>(['me'])
    expect(me?.id).not.toBe(studentUser.id)
    tab.close()
  })

  it('đổi thẳng sang người dùng khác (không qua đăng xuất) ⇒ cũng xoá cache + ngắt hub', async () => {
    signInStudent()
    const { queryClient } = renderRoute('/thong-bao')
    await waitFor(() => expect(queryClient.getQueryData(['me'])).toBeTruthy())
    const stopAll = vi.spyOn(hubManager, 'stopAll')
    const tab = otherTab()
    server.use(http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(tutorUser))))
    tab.post({ type: 'session', auth: authResponse(tutorUser) })
    await waitFor(() => expect(authStore.getState().user?.id).toBe(tutorUser.id))
    expect(stopAll).toHaveBeenCalled()
    expect(queryClient.getQueryData<{ id: string }>(['me'])?.id).not.toBe(studentUser.id)
    tab.close()
  })
})
