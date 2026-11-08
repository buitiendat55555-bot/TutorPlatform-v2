import { Fragment, useEffect, useSyncExternalStore, type ReactNode } from 'react'
import { Navigate, Outlet, useLocation } from 'react-router'

import { ForbiddenPage } from '@/app/ForbiddenPage'
import type { Role } from '@/app/navigation'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { strings } from '@/lib/i18n/vi'

import { authStore } from './authStore'
import { retrySessionNow, sessionRecovery } from './refresh'
import { loginPath } from './safeNext'
import { useAuthState } from './useAuth'

function useSessionRecovery() {
  return useSyncExternalStore(
    sessionRecovery.subscribe,
    sessionRecovery.getState,
    sessionRecovery.getState,
  )
}

/**
 * Màn chờ dạng khung (W2) trong lúc khôi phục phiên từ `tp.rt`. Máy chủ/mạng lỗi tạm ⇒ báo đang
 * thử lại (phiên vẫn giữ) + nút thử ngay, thay vì đẩy người dùng về trang đăng nhập.
 */
export function SessionPending() {
  const recovery = useSessionRecovery()
  return (
    <div
      role="status"
      aria-live="polite"
      className="min-h-dvh md:grid md:grid-cols-[248px_minmax(0,1fr)]"
    >
      {recovery ? (
        <div className="fixed inset-x-4 top-4 z-50 mx-auto flex max-w-lg flex-col gap-2 rounded-card border border-warning bg-surface p-4 shadow-soft sm:flex-row sm:items-center sm:justify-between">
          <div className="flex flex-col gap-1">
            <p className="font-semibold text-foreground">{strings.auth.recovery.title}</p>
            <p className="text-sm text-muted-foreground">{strings.auth.recovery.body}</p>
          </div>
          <Button variant="secondary" size="sm" className="shrink-0" onClick={retrySessionNow}>
            {strings.auth.recovery.retry}
          </Button>
        </div>
      ) : (
        <span className="sr-only">{strings.auth.checking}</span>
      )}
      <div className="hidden flex-col gap-3 border-r border-border bg-surface p-5 md:flex">
        <Skeleton className="h-6 w-32" />
        <Skeleton className="mt-6 h-4 w-20" />
        {[0, 1, 2, 3, 4].map((i) => (
          <Skeleton key={i} className="h-9 w-full" />
        ))}
      </div>
      <div className="flex flex-col gap-6 p-6 md:p-8">
        <Skeleton className="h-9 w-64" />
        <Skeleton className="h-4 w-96 max-w-full" />
        <Skeleton className="h-40 w-full max-w-5xl rounded-card" />
      </div>
    </div>
  )
}

/**
 * Bảo vệ route (W8), dùng làm layout route. Chưa đăng nhập ⇒ `/dang-nhap?next=<đường dẫn>`;
 * có `roles` mà người dùng không có vai trò nào khớp ⇒ trang 403. Người nhiều vai trò vào trang
 * của vai trò khác ⇒ tự chuyển vai trò đang dùng. Quyền thật vẫn do API kiểm.
 */
export function RequireAuth({
  roles,
  children,
}: {
  roles?: readonly Role[]
  children?: ReactNode
}) {
  const { status, user, activeRole } = useAuthState()
  const location = useLocation()

  if (status === 'unknown') return <SessionPending />
  if (status === 'anonymous' || !user) {
    return <Navigate to={loginPath(location.pathname + location.search)} replace />
  }
  if (roles && !(activeRole && roles.includes(activeRole))) {
    const match = roles.find((r) => user.roles.includes(r))
    if (!match) return <ForbiddenPage />
    return (
      <RoleSwitch key={user.id} role={match}>
        {children ?? <Outlet />}
      </RoleSwitch>
    )
  }
  // Đổi sang người dùng khác (tab khác đăng nhập tài khoản khác) ⇒ dựng lại cây con: hub và
  // query của người mới được mở lại từ đầu.
  return <Fragment key={user.id}>{children ?? <Outlet />}</Fragment>
}

function RoleSwitch({ role, children }: { role: Role; children: ReactNode }) {
  useEffect(() => {
    if (authStore.getState().activeRole !== role) authStore.setActiveRole(role)
  }, [role])
  return <>{children}</>
}
