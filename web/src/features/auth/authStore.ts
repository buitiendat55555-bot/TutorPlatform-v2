import type { components } from '@/api/generated/schema'
import { isRole, type Role } from '@/app/navigation'

export type AuthResponse = components['schemas']['AuthResponse']
export type AuthUser = components['schemas']['AuthUserDto']

/**
 * Kho phiên đăng nhập (W1, ADR 0010).
 * - Access token **chỉ trong bộ nhớ** (biến module), không vào React state toàn cục; component
 *   đọc qua `useSyncExternalStore` (`useAuth`).
 * - Refresh token trong `localStorage['tp.rt']` vì API trả trong body (ADR 0002).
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

let accessToken: string | null = null
let accessTokenExpiresAt = 0
/** Refresh token đi kèm access token đang giữ trong bộ nhớ (để biết phiên trong tab đã theo kịp tp.rt chưa). */
let sessionRefreshToken: string | null = null
let state: AuthState = { status: 'unknown', user: null, activeRole: null }
const listeners = new Set<() => void>()

function emit(next: AuthState) {
  state = next
  listeners.forEach((l) => l())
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
  getRefreshToken: () => readStorage(REFRESH_TOKEN_KEY),
  getSessionRefreshToken: () => sessionRefreshToken,

  /** Lưu phiên mới (đăng nhập hoặc refresh thành công). */
  setSession(auth: AuthResponse) {
    accessToken = auth.accessToken
    accessTokenExpiresAt = Date.parse(auth.accessTokenExpiresAt) || 0
    sessionRefreshToken = auth.refreshToken
    writeStorage(REFRESH_TOKEN_KEY, auth.refreshToken)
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
    sessionRefreshToken = null
    writeStorage(REFRESH_TOKEN_KEY, null)
    emit({ status: 'anonymous', user: null, activeRole: null })
  },

  /** Không có refresh token lúc khởi động ⇒ khách. */
  markAnonymous() {
    if (state.status === 'unknown') emit({ status: 'anonymous', user: null, activeRole: null })
  },

  /** Chỉ dùng trong test: về trạng thái ban đầu. */
  reset() {
    accessToken = null
    accessTokenExpiresAt = 0
    sessionRefreshToken = null
    state = { status: 'unknown', user: null, activeRole: null }
    listeners.forEach((l) => l())
  },
}
