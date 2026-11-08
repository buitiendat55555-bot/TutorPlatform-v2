import { useQuery } from '@tanstack/react-query'
import { useEffect } from 'react'

import { api } from '@/api/client'

import { authStore } from './authStore'
import { useAuthState } from './useAuth'

/**
 * Kiểm lại người dùng hiện tại bằng `GET /api/users/me` (W8) để vai trò/tên trên giao diện khớp
 * DB (vd. vừa được cấp vai trò). Query key `['me']`.
 */
export function useMeSync() {
  const { status } = useAuthState()
  const me = useQuery({
    queryKey: ['me'],
    queryFn: async () => (await api.GET('/api/users/me')).data!,
    enabled: status === 'authenticated',
    staleTime: 5 * 60_000,
  })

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
