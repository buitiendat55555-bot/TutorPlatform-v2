import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useSyncExternalStore } from 'react'

import { api } from '@/api/client'
import type { Role } from '@/app/navigation'
import { hubManager } from '@/lib/realtime/hubManager'

import { authStore, userRoles, type AuthResponse } from './authStore'
import { broadcastLogout, broadcastSession } from './refresh'

export function useAuthState() {
  return useSyncExternalStore(authStore.subscribe, authStore.getState, authStore.getState)
}

/** Phiên đăng nhập + hành động đăng nhập/đăng xuất/đổi vai trò cho component. */
export function useAuth() {
  const state = useAuthState()
  const queryClient = useQueryClient()

  const signIn = useCallback((auth: AuthResponse) => {
    authStore.setSession(auth)
    broadcastSession(auth)
  }, [])

  /** Đăng xuất (W1): thu hồi refresh token ở server (bỏ qua lỗi), xoá phiên + cache. */
  const signOut = useCallback(async () => {
    const refreshToken = authStore.getRefreshToken()
    if (refreshToken) {
      try {
        await api.POST('/api/auth/logout', { body: { refreshToken } })
      } catch {
        // Server không thu hồi được (mất mạng, token đã hết hạn): vẫn đăng xuất cục bộ.
      }
    }
    authStore.clearSession()
    broadcastLogout()
    hubManager.stopAll()
    queryClient.clear()
  }, [queryClient])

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
