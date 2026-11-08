import { api, configureAuth } from '@/api/client'
import { isApiError } from '@/api/problem'
import { configureRealtimeAuth } from '@/lib/realtime/hubManager'

import { authStore, type AuthResponse } from './authStore'

/**
 * Làm mới token tự động (W2).
 * - **Single-flight trong tab**: mọi lời gọi đồng thời dùng chung một Promise.
 * - **Giữa các tab**: `navigator.locks` (`tp-refresh`) xếp hàng; tab nào xong trước phát phiên mới
 *   qua `BroadcastChannel('tp-auth')`, tab đang chờ thấy refresh token đã đổi thì dùng luôn
 *   (khớp ân hạn 30 s của backend, ADR 0002).
 * - Refresh bị từ chối (401/400) ⇒ xoá phiên cục bộ; `RequireAuth` chuyển về `/dang-nhap?next=`.
 *   Lỗi mạng ⇒ giữ phiên (người dùng thử lại khi có mạng).
 */

/** Refresh chủ động khi access token còn dưới ngưỡng này. */
export const PROACTIVE_REFRESH_MS = 60_000

type AuthMessage = { type: 'session'; auth: AuthResponse } | { type: 'logout' }

let inflight: Promise<string | null> | null = null
let channel: BroadcastChannel | null = null

function broadcast(message: AuthMessage) {
  channel?.postMessage(message)
}

async function withCrossTabLock<T>(fn: () => Promise<T>): Promise<T> {
  const locks = typeof navigator !== 'undefined' ? navigator.locks : undefined
  if (!locks?.request) return fn()
  return locks.request('tp-refresh', fn) as Promise<T>
}

async function doRefresh(): Promise<string | null> {
  const before = authStore.getRefreshToken()
  if (!before) {
    authStore.clearSession()
    return null
  }

  return withCrossTabLock(async () => {
    // Tab khác đã refresh trong lúc chờ khoá ⇒ dùng phiên nó vừa phát.
    const current = authStore.getRefreshToken()
    if (current !== before && authStore.getState().status === 'authenticated') {
      return authStore.getAccessToken()
    }
    if (!current) {
      authStore.clearSession()
      return null
    }

    try {
      const { data } = await api.POST('/api/auth/refresh', { body: { refreshToken: current } })
      if (!data) throw new Error('Phản hồi refresh rỗng')
      authStore.setSession(data)
      broadcast({ type: 'session', auth: data })
      return data.accessToken
    } catch (error) {
      if (isApiError(error) && !error.isNetworkError && error.status < 500) {
        authStore.clearSession()
        broadcast({ type: 'logout' })
        return null
      }
      // Lỗi mạng/5xx: chưa kết luận hết phiên.
      if (authStore.getState().status === 'unknown') authStore.markAnonymous()
      return null
    }
  })
}

/** Refresh một lần cho mọi lời gọi đồng thời; trả access token mới hoặc `null`. */
export function refreshSession(): Promise<string | null> {
  if (!inflight) {
    inflight = doRefresh().finally(() => {
      inflight = null
    })
  }
  return inflight
}

/** Token để gắn vào request: refresh chủ động nếu sắp hết hạn (hoặc chưa có mà còn refresh token). */
export async function getValidAccessToken(): Promise<string | null> {
  const token = authStore.getAccessToken()
  const expiresAt = authStore.getAccessTokenExpiresAt()
  if (token && expiresAt - Date.now() > PROACTIVE_REFRESH_MS) return token
  if (!authStore.getRefreshToken()) return token
  return (await refreshSession()) ?? null
}

/** Gặp 401: nếu token đã được làm mới bởi lời gọi khác thì dùng luôn, không refresh thêm. */
export async function refreshAfterUnauthorized(failedToken: string | null): Promise<string | null> {
  const token = authStore.getAccessToken()
  if (token && token !== failedToken) return token
  return refreshSession()
}

/** Đồng bộ đăng nhập/đăng xuất giữa các tab. */
function startCrossTabSync() {
  if (channel || typeof BroadcastChannel === 'undefined') return
  channel = new BroadcastChannel('tp-auth')
  channel.onmessage = (event: MessageEvent<AuthMessage>) => {
    const msg = event.data
    if (msg?.type === 'session') authStore.setSession(msg.auth)
    else if (msg?.type === 'logout' && authStore.getState().status !== 'anonymous') {
      authStore.clearSession()
    }
  }
}

export function broadcastSession(auth: AuthResponse) {
  broadcast({ type: 'session', auth })
}

export function broadcastLogout() {
  broadcast({ type: 'logout' })
}

let initialized = false

/**
 * Lắp xác thực vào client API và khôi phục phiên lúc khởi động: có `tp.rt` thì refresh trước khi
 * route bảo vệ render (trạng thái `unknown` ⇒ màn hình chờ), không có thì là khách.
 */
export function initAuth() {
  configureAuth({ getAccessToken: getValidAccessToken, refreshAfterUnauthorized })
  configureRealtimeAuth(getValidAccessToken)
  if (initialized) return
  initialized = true
  startCrossTabSync()
  if (authStore.getRefreshToken()) void refreshSession()
  else authStore.markAnonymous()
}

/** Chỉ dùng trong test. */
export function resetAuthForTests() {
  initialized = false
  inflight = null
  channel?.close()
  channel = null
  authStore.reset()
  configureAuth(null)
}
