import type { components } from '@/api/generated/schema'
import { isRefreshCookieMode } from '@/api/refreshCookieMode'
import { isRole, type Role } from '@/app/navigation'

export type AuthResponse = components['schemas']['AuthResponse']
export type AuthUser = components['schemas']['AuthUserDto']

/**
 * Kho phiên đăng nhập (W1, ADR 0010).
 * - Access token **chỉ trong bộ nhớ** (biến module), không vào React state toàn cục; component
 *   đọc qua `useSyncExternalStore` (`useAuth`).
 * - Refresh token trong `localStorage['tp.rt']` vì API trả trong body (ADR 0002).
 *   Chế độ cookie (`VITE_REFRESH_COOKIE=true`, ADR 0017): refresh token là cookie HttpOnly, JS
 *   **không** thấy và không đọc/ghi `tp.rt`; thay vào đó `tp.sgen` giữ một mã thế hệ phiên ngẫu
 *   nhiên (không bí mật) để các tab biết tab khác vừa refresh xong (`refresh.ts`).
 * - Vai trò đang dùng (người có nhiều vai trò) ở `localStorage['tp.role']`.
 */
export type AuthStatus = 'unknown' | 'authenticated' | 'anonymous'

export interface AuthState {
  status: AuthStatus
  user: AuthUser | null
  /** Vai trò đang dùng để dựng menu; luôn thuộc `user.roles` khi đã đăng nhập. */
  activeRole: Role | null
}

export const REFRESH_TOKEN_KEY = 'tp.rt'
export const ACTIVE_ROLE_KEY = 'tp.role'
/** Chế độ cookie: mã thế hệ phiên (đổi mỗi lần đăng nhập/refresh), KHÔNG phải token. */
export const SESSION_GENERATION_KEY = 'tp.sgen'

let accessToken: string | null = null
let accessTokenExpiresAt = 0
/**
 * Dấu phiên đi kèm access token đang giữ trong bộ nhớ (để biết phiên trong tab đã theo kịp dấu
 * trong localStorage chưa): chế độ body là refresh token (`tp.rt`), chế độ cookie là `tp.sgen`.
 */
let sessionMarker: string | null = null
let state: AuthState = { status: 'unknown', user: null, activeRole: null }
const listeners = new Set<() => void>()

function emit(next: AuthState) {
  state = next
  listeners.forEach((l) => l())
}

function newGeneration(): string {
  try {
    return globalThis.crypto.randomUUID()
  } catch {
    // Không phải secure context (http không phải localhost): chỉ cần khác nhau, không cần bí mật.
    return `${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`
  }
}

function markerKey(): string {
  return isRefreshCookieMode() ? SESSION_GENERATION_KEY : REFRESH_TOKEN_KEY
}

function readStorage(key: string): string | null {
  try {
    return localStorage.getItem(key)
  } catch {
    return null
  }
}

function writeStorage(key: string, value: string | null) {
  try {
    if (value === null) localStorage.removeItem(key)
    else localStorage.setItem(key, value)
  } catch {
    // Trình duyệt chặn lưu trữ: phiên chỉ sống trong tab hiện tại.
  }
}

export function userRoles(user: AuthUser | null): Role[] {
  return (user?.roles ?? []).filter(isRole)
}

function pickActiveRole(user: AuthUser): Role | null {
  const roles = userRoles(user)
  const stored = readStorage(ACTIVE_ROLE_KEY)
  if (isRole(stored) && roles.includes(stored)) return stored
  // Ưu tiên Admin > Tutor > Student khi chưa chọn.
  return roles.includes('Admin') ? 'Admin' : roles.includes('Tutor') ? 'Tutor' : (roles[0] ?? null)
}

export const authStore = {
  getState: (): AuthState => state,

  subscribe(listener: () => void) {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },

  getAccessToken: () => accessToken,
  getAccessTokenExpiresAt: () => accessTokenExpiresAt,
  /** Refresh token để gửi trong body; chế độ cookie luôn `null` (token chỉ nằm trong cookie HttpOnly). */
  getRefreshToken: (): string | null =>
    isRefreshCookieMode() ? null : readStorage(REFRESH_TOKEN_KEY),
  /**
   * Còn khả năng làm mới phiên không. Chế độ body: có `tp.rt`. Chế độ cookie: JS không biết cookie
   * còn hay không ⇒ còn khi chưa kết luận là khách (`unknown` lúc khởi động hoặc đã đăng nhập).
   */
  canRefresh: (): boolean =>
    isRefreshCookieMode() ? state.status !== 'anonymous' : !!readStorage(REFRESH_TOKEN_KEY),
  /** Dấu phiên dùng chung giữa các tab (localStorage). */
  getSessionMarker: (): string | null => readStorage(markerKey()),
  /** Dấu phiên của access token đang giữ trong tab này. */
  getSessionMarkerInTab: () => sessionMarker,

  /**
   * Lưu phiên mới (đăng nhập hoặc refresh thành công). Chế độ cookie: bỏ qua `refreshToken` trong
   * body (rỗng); `generation` có khi nhận từ tab khác (tab đó đã ghi localStorage), thiếu thì sinh mới.
   */
  setSession(auth: AuthResponse, generation?: string) {
    accessToken = auth.accessToken
    accessTokenExpiresAt = Date.parse(auth.accessTokenExpiresAt) || 0
    if (isRefreshCookieMode()) {
      if (generation) {
        sessionMarker = generation
      } else {
        sessionMarker = newGeneration()
        writeStorage(SESSION_GENERATION_KEY, sessionMarker)
      }
    } else {
      sessionMarker = auth.refreshToken
      writeStorage(REFRESH_TOKEN_KEY, auth.refreshToken)
    }
    emit({ status: 'authenticated', user: auth.user, activeRole: pickActiveRole(auth.user) })
  },

  /** Cập nhật thông tin người dùng (từ `GET /api/users/me`) mà không đổi token. */
  updateUser(user: AuthUser) {
    if (state.status !== 'authenticated') return
    emit({ status: 'authenticated', user, activeRole: pickActiveRole(user) })
  },

  setActiveRole(role: Role) {
    if (!userRoles(state.user).includes(role)) return
    writeStorage(ACTIVE_ROLE_KEY, role)
    emit({ ...state, activeRole: role })
  },

  /** Xoá phiên cục bộ (đăng xuất, refresh thất bại). */
  clearSession() {
    accessToken = null
    accessTokenExpiresAt = 0
    sessionMarker = null
    writeStorage(markerKey(), null)
    emit({ status: 'anonymous', user: null, activeRole: null })
  },

  /** Không có refresh token lúc khởi động ⇒ khách. */
  markAnonymous() {
    if (state.status === 'unknown') emit({ status: 'anonymous', user: null, activeRole: null })
  },

  /**
   * Chế độ cookie: xoá `tp.rt` sót lại từ lúc web còn chạy chế độ body (refresh token còn hạn nằm
   * trong localStorage là đúng thứ XSS lấy được — ADR 0017 M1). Chỉ xoá, không đọc giá trị.
   */
  discardLegacyRefreshToken() {
    if (isRefreshCookieMode()) writeStorage(REFRESH_TOKEN_KEY, null)
  },

  /** Chỉ dùng trong test: về trạng thái ban đầu. */
  reset() {
    accessToken = null
    accessTokenExpiresAt = 0
    sessionMarker = null
    state = { status: 'unknown', user: null, activeRole: null }
    listeners.forEach((l) => l())
  },
}
