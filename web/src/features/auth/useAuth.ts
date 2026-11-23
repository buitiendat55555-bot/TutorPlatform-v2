import { useCallback, useSyncExternalStore } from 'react'

import { api } from '@/api/client'
import { isRefreshCookieMode } from '@/api/refreshCookieMode'
import type { Role } from '@/app/navigation'

import { authStore, userRoles, type AuthResponse } from './authStore'
import { broadcastLogout, broadcastSession, getValidAccessToken } from './refresh'

export function useAuthState() {
  return useSyncExternalStore(authStore.subscribe, authStore.getState, authStore.getState)
}

/** Thu hồi phiên ở server; mọi lỗi bị nuốt (đăng xuất cục bộ vẫn phải xảy ra). */
async function revokeOnServer() {
  try {
    if (isRefreshCookieMode()) {
      // Cookie HttpOnly: JS không xoá được, chỉ server thu hồi + xoá. `/logout` cần access token
      // ⇒ hết hạn (hoặc sắp) thì refresh bằng cookie trước, rồi logout với body rỗng.
      if (!authStore.canRefresh()) return
      await getValidAccessToken()
      await api.POST('/api/auth/logout', { body: { refreshToken: '' } })
      return
    }
    const refreshToken = authStore.getRefreshToken()
    if (refreshToken) await api.POST('/api/auth/logout', { body: { refreshToken } })
  } catch {
    // Server không thu hồi được (mất mạng, token đã hết hạn): vẫn đăng xuất cục bộ.
  }
}

/** Đăng xuất (W1): thu hồi refresh token ở server (bỏ qua lỗi), luôn xoá phiên cục bộ + báo các tab. */
export async function signOutSession() {
  await revokeOnServer()
  // Xoá cache + ngắt hub do `watchSessionChanges` (AppProviders) lo khi phiên chuyển sang khách.
  authStore.clearSession()
  broadcastLogout()
}

/** Phiên đăng nhập + hành động đăng nhập/đăng xuất/đổi vai trò cho component. */
export function useAuth() {
  const state = useAuthState()

  const signIn = useCallback((auth: AuthResponse) => {
    authStore.setSession(auth)
    broadcastSession(auth)
  }, [])

  const signOut = useCallback(() => signOutSession(), [])

  const switchRole = useCallback((role: Role) => authStore.setActiveRole(role), [])

  return {
    ...state,
    roles: userRoles(state.user),
    isAuthenticated: state.status === 'authenticated',
    signIn,
    signOut,
    switchRole,
  }
}
