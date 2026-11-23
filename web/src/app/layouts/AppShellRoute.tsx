import { useMatches } from 'react-router'

import { AppShell } from '@/app/layouts/AppShell'
import { AccountMenu, RequireAuth, SidebarAccount, useAuthState, useMeSync } from '@/features/auth'
import { LevelChip } from '@/features/gamification'
import { NotificationCenter } from '@/features/notifications'

/** `handle` của route con để chỉnh khung: `flush` bỏ lề/giới hạn rộng (tin nhắn), `hideBottomNav`. */
export interface ShellHandle {
  flush?: boolean
  hideBottomNav?: boolean
}

function useShellHandle(): ShellHandle {
  const matches = useMatches()
  return matches.reduce<ShellHandle>(
    (acc, m) => ({ ...acc, ...((m.handle as ShellHandle | undefined) ?? {}) }),
    {},
  )
}

function AuthenticatedShell() {
  const { activeRole } = useAuthState()
  const handle = useShellHandle()
  useMeSync()
  if (!activeRole) return null
  return (
    <AppShell
      role={activeRole}
      flush={handle.flush}
      hideBottomNav={handle.hideBottomNav}
      sidebarFooter={
        <>
          <SidebarAccount />
          {activeRole !== 'Admin' && <LevelChip />}
        </>
      }
      topbarActions={
        <>
          <NotificationCenter />
          <AccountMenu />
        </>
      }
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
