import { api, configureAuth } from '@/api/client'
import { isApiError } from '@/api/problem'
import { configureRealtimeAuth } from '@/lib/realtime/hubManager'

import { authStore, type AuthResponse } from './authStore'

/**
 * Làm mới token tự động (W2).
 * - **Single-flight trong tab**: mọi lời gọi đồng thời dùng chung một Promise.
 * - **Giữa các tab**: `navigator.locks` (`tp-refresh`) xếp hàng; tab nào xong trước phát phiên mới
 *   qua `BroadcastChannel('tp-auth')`. Tab đang chờ khoá thấy `tp.rt` đã đổi thì **đợi phiên mới
 *   tới qua kênh** (localStorage đổi trước khi tin nhắn tới) thay vì dùng access token cũ hoặc
 *   refresh thừa; quá hạn đợi mới tự refresh bằng `tp.rt` mới (khớp ân hạn 30 s, ADR 0002).
 * - Chỉ **400/401/403** nghĩa là refresh token hết hiệu lực ⇒ xoá phiên + báo các tab.
 *   408/429 là lỗi tạm: giữ `tp.rt`, không gọi lại trước `Retry-After`, không đăng xuất tab nào.
 * - Lỗi mạng/5xx/408/429 **lúc khởi động** (trạng thái `unknown`): không coi là khách khi còn
 *   `tp.rt`; thử lại với backoff (`STARTUP_RETRY_DELAYS_MS`, hoặc ngay khi có mạng lại), màn chờ
 *   hiện "đang thử kết nối lại" + nút thử ngay (`useSessionRecovery`).
 */

/** Refresh chủ động khi access token còn dưới ngưỡng này. */
export const PROACTIVE_REFRESH_MS = 60_000
/** Mã lỗi của `/api/auth/refresh` nghĩa là refresh token không còn dùng được. */
export const SESSION_REJECTED_STATUSES: readonly number[] = [400, 401, 403]
/** Backoff khôi phục phiên lúc khởi động khi máy chủ/mạng lỗi tạm (lần cuối lặp lại). */
export const STARTUP_RETRY_DELAYS_MS = [1000, 2000, 5000, 10_000, 30_000] as const
/** 429/408 không kèm `Retry-After` ⇒ chờ mặc định. */
export const DEFAULT_RETRY_AFTER_MS = 5000
/** Thời gian đợi phiên mới từ tab khác qua BroadcastChannel sau khi thấy `tp.rt` đổi. */
export const CROSS_TAB_SYNC_WAIT_MS = 3000

type AuthMessage = { type: 'session'; auth: AuthResponse } | { type: 'logout' }

let inflight: Promise<string | null> | null = null
let channel: BroadcastChannel | null = null
/** Không gọi `/refresh` trước mốc này (server vừa trả 429/408). */
let retryNotBefore = 0

// ---- Khôi phục phiên lúc khởi động ----

export interface SessionRecovery {
  /** Số lần đã thử thất bại. */
  attempt: number
  /** Mốc (ms) lần thử kế tiếp. */
  nextRetryAt: number
}

let recovery: SessionRecovery | null = null
let recoveryTimer: ReturnType<typeof setTimeout> | null = null
const recoveryListeners = new Set<() => void>()

function setRecovery(next: SessionRecovery | null) {
  recovery = next
  recoveryListeners.forEach((l) => l())
}

export const sessionRecovery = {
  getState: (): SessionRecovery | null => recovery,
  subscribe(listener: () => void) {
    recoveryListeners.add(listener)
    return () => {
      recoveryListeners.delete(listener)
    }
  },
}

function stopRecovery() {
  if (recoveryTimer) clearTimeout(recoveryTimer)
  recoveryTimer = null
  if (recovery) setRecovery(null)
}

/** Lỗi tạm lúc khởi động ⇒ hẹn lần thử sau (backoff, tôn trọng `Retry-After`). */
function scheduleRecovery() {
  if (authStore.getState().status !== 'unknown') return stopRecovery()
  if (!authStore.getRefreshToken()) {
    stopRecovery()
    authStore.markAnonymous()
    return
  }
  const attempt = (recovery?.attempt ?? 0) + 1
  const backoff =
    STARTUP_RETRY_DELAYS_MS[Math.min(attempt, STARTUP_RETRY_DELAYS_MS.length) - 1] ?? 30_000
  const delay = Math.max(backoff, retryNotBefore - Date.now())
  if (recoveryTimer) clearTimeout(recoveryTimer)
  recoveryTimer = setTimeout(() => {
    recoveryTimer = null
    void refreshSession()
  }, delay)
  setRecovery({ attempt, nextRetryAt: Date.now() + delay })
}

/** Nút "Thử lại ngay" trên màn chờ, hoặc trình duyệt báo có mạng lại. */
export function retrySessionNow() {
  if (authStore.getState().status !== 'unknown') return
  if (recoveryTimer) clearTimeout(recoveryTimer)
  recoveryTimer = null
  retryNotBefore = 0
  void refreshSession()
}

// ---- Refresh ----

function broadcast(message: AuthMessage) {
  channel?.postMessage(message)
}

async function withCrossTabLock<T>(fn: () => Promise<T>): Promise<T> {
  const locks = typeof navigator !== 'undefined' ? navigator.locks : undefined
  if (!locks?.request) return fn()
  return locks.request('tp-refresh', fn) as Promise<T>
}

/**
 * Đợi phiên ứng với refresh token `rt` có trong bộ nhớ (tab khác phát qua kênh). Trả access token
 * mới, `null` nếu trong lúc đợi phiên bị xoá, `undefined` nếu quá hạn.
 */
function waitForSyncedSession(rt: string, timeoutMs: number): Promise<string | null | undefined> {
  if (authStore.getSessionRefreshToken() === rt) return Promise.resolve(authStore.getAccessToken())
  return new Promise((resolve) => {
    let done = false
    const finish = (value: string | null | undefined) => {
      if (done) return
      done = true
      unsubscribe()
      clearTimeout(timer)
      resolve(value)
    }
    const unsubscribe = authStore.subscribe(() => {
      if (authStore.getSessionRefreshToken() === rt) finish(authStore.getAccessToken())
      else if (!authStore.getRefreshToken()) finish(null)
    })
    const timer = setTimeout(() => finish(undefined), timeoutMs)
  })
}

function stillValidAccessToken(): string | null {
  return authStore.getAccessTokenExpiresAt() > Date.now() ? authStore.getAccessToken() : null
}

async function doRefresh(): Promise<string | null> {
  const before = authStore.getRefreshToken()
  if (!before) {
    stopRecovery()
    authStore.clearSession()
    return null
  }
  const starting = authStore.getState().status === 'unknown'
  // Đang hẹn thử lại lúc khởi động ⇒ không để mỗi request của trang công khai gọi refresh.
  if (starting && recoveryTimer) return null
  if (Date.now() < retryNotBefore) {
    if (starting) scheduleRecovery()
    return stillValidAccessToken()
  }

  return withCrossTabLock(async () => {
    const current = authStore.getRefreshToken()
    if (!current) {
      stopRecovery()
      authStore.clearSession()
      return null
    }
    // Tab khác đã refresh trong lúc chờ khoá ⇒ dùng phiên nó vừa phát (đợi tin nhắn tới).
    if (current !== before) {
      const synced = await waitForSyncedSession(current, CROSS_TAB_SYNC_WAIT_MS)
      if (synced !== undefined) return synced
    }
    const rt = authStore.getRefreshToken()
    if (!rt) return null

    try {
      const { data } = await api.POST('/api/auth/refresh', { body: { refreshToken: rt } })
      if (!data) throw new Error('Empty refresh response')
      retryNotBefore = 0
      stopRecovery()
      authStore.setSession(data)
      broadcast({ type: 'session', auth: data })
      return data.accessToken
    } catch (error) {
      if (isApiError(error) && SESSION_REJECTED_STATUSES.includes(error.status)) {
        stopRecovery()
        authStore.clearSession()
        broadcast({ type: 'logout' })
        return null
      }
      if (isApiError(error) && (error.status === 429 || error.status === 408)) {
        retryNotBefore = Date.now() + (error.retryAfterMs ?? DEFAULT_RETRY_AFTER_MS)
      }
      // Lỗi tạm (mạng, 5xx, 408, 429, 4xx khác): chưa kết luận hết phiên.
      if (authStore.getState().status === 'unknown') scheduleRecovery()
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
    if (msg?.type === 'session') {
      stopRecovery()
      authStore.setSession(msg.auth)
    } else if (msg?.type === 'logout' && authStore.getState().status !== 'anonymous') {
      stopRecovery()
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
let unsubscribeStore: (() => void) | null = null

function onOnline() {
  if (recoveryTimer) retrySessionNow()
}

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
  // Đăng nhập ở form (hoặc tab khác) trong lúc đang hẹn thử lại ⇒ bỏ hẹn.
  unsubscribeStore = authStore.subscribe(() => {
    if (authStore.getState().status !== 'unknown' && (recovery || recoveryTimer)) stopRecovery()
  })
  if (typeof window !== 'undefined') window.addEventListener('online', onOnline)
  if (authStore.getRefreshToken()) void refreshSession()
  else authStore.markAnonymous()
}

/** Chỉ dùng trong test. */
export function resetAuthForTests() {
  initialized = false
  inflight = null
  retryNotBefore = 0
  if (recoveryTimer) clearTimeout(recoveryTimer)
  recoveryTimer = null
  recovery = null
  recoveryListeners.clear()
  unsubscribeStore?.()
  unsubscribeStore = null
  if (typeof window !== 'undefined') window.removeEventListener('online', onOnline)
  channel?.close()
  channel = null
  authStore.reset()
  configureAuth(null)
}
