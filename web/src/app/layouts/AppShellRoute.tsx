import { AppShell } from '@/app/layouts/AppShell'
import { AccountMenu, RequireAuth, SidebarAccount, useAuthState, useMeSync } from '@/features/auth'

function AuthenticatedShell() {
  const { activeRole } = useAuthState()
  useMeSync()
  if (!activeRole) return null
  return (
    <AppShell
      role={activeRole}
      sidebarFooter={<SidebarAccount />}
      topbarActions={<AccountMenu />}
    />
  )
}

/** Layout route cho mọi trang sau đăng nhập: bắt đăng nhập rồi dựng AppShell theo vai trò. */
export function AppShellRoute() {
  return (
    <RequireAuth>
      <AuthenticatedShell />
    </RequireAuth>
  )
}
