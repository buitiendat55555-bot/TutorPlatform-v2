import { useNavigate } from 'react-router'

import { HOME_BY_ROLE, type Role } from '@/app/navigation'

import { useAuth } from './useAuth'

/** Hành động dùng chung: đổi vai trò ⇒ về trang chủ của vai trò; đăng xuất ⇒ về trang chủ. */
export function useAccountActions() {
  const auth = useAuth()
  const navigate = useNavigate()
  return {
    ...auth,
    changeRole(role: Role) {
      auth.switchRole(role)
      navigate(HOME_BY_ROLE[role])
    },
    async logout() {
      await auth.signOut()
      navigate('/', { replace: true })
    },
  }
}
