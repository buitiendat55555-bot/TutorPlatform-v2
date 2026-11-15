import { queryOptions, useQuery } from '@tanstack/react-query'
import { useEffect } from 'react'

import { api } from '@/api/client'

import { authStore } from './authStore'
import { useAuthState } from './useAuth'

/** `GET /api/users/me` (query key `['me']`): tên, vai trò, `avatarUrl` của người đang đăng nhập. */
export const meQueryOptions = queryOptions({
  queryKey: ['me'] as const,
  queryFn: async ({ signal }) => (await api.GET('/api/users/me', { signal })).data!,
  staleTime: 5 * 60_000,
})

/** Người dùng hiện tại từ API (chỉ khi đã đăng nhập). */
export function useMe() {
  const { status } = useAuthState()
  return useQuery({ ...meQueryOptions, enabled: status === 'authenticated' })
}

/**
 * Kiểm lại người dùng hiện tại bằng `GET /api/users/me` (W8) để vai trò/tên trên giao diện khớp
 * DB (vd. vừa được cấp vai trò).
 */
export function useMeSync() {
  const me = useMe()

  useEffect(() => {
    const data = me.data
    const current = authStore.getState().user
    if (!data || !current) return
    const changed =
      data.fullName !== current.fullName ||
      data.email !== current.email ||
      data.roles.join() !== current.roles.join()
    if (changed) {
      authStore.updateUser({
        id: data.id,
        email: data.email,
        fullName: data.fullName,
        roles: data.roles,
      })
    }
  }, [me.data])
}
