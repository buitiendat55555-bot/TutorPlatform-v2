import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'

import { api } from '@/api/client'
import { getErrorMessage } from '@/api/problem'
import { HOME_BY_ROLE } from '@/app/navigation'
import { strings } from '@/lib/i18n/vi'

import { authStore } from '../authStore'
import { googleClientId, isGoogleSignInEnabled, loadGoogleIdentity } from '../googleIdentity'
import { useAuth } from '../useAuth'

const t = strings.auth.google

interface Props {
  /** Vai trò khi Google tạo tài khoản mới (tài khoản đã có giữ nguyên vai trò). */
  role?: 'Student' | 'Tutor'
  /** Đích sau khi đăng nhập (đã qua `safeNext`). */
  next?: string | null
}

/** Nút "Đăng nhập bằng Google"; không render gì khi chưa cấu hình `VITE_GOOGLE_CLIENT_ID`. */
export function GoogleSignInButton({ role, next }: Props) {
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const holder = useRef<HTMLDivElement>(null)
  const [loadFailed, setLoadFailed] = useState(false)

  const login = useMutation({
    meta: { silent: true },
    mutationFn: async (idToken: string) =>
      (await api.POST('/api/auth/google', { body: { idToken, role: role ?? null } })).data!,
    onSuccess: (auth) => {
      signIn(auth)
      const active = authStore.getState().activeRole
      navigate(next ?? (active ? HOME_BY_ROLE[active] : '/'), { replace: true })
    },
  })
  // Callback GIS đăng ký một lần; đọc vai trò mới nhất qua ref cập nhật trong effect (không ghi ref lúc render).
  const loginRef = useRef(login.mutate)
  useEffect(() => {
    loginRef.current = login.mutate
  })

  useEffect(() => {
    if (!isGoogleSignInEnabled) return
    let cancelled = false
    loadGoogleIdentity()
      .then((id) => {
        if (cancelled || !holder.current) return
        id.initialize({
          client_id: googleClientId,
          ux_mode: 'popup',
          callback: ({ credential }) => {
            if (credential) loginRef.current(credential)
          },
        })
        id.renderButton(holder.current, {
          type: 'standard',
          theme: 'outline',
          size: 'large',
          text: 'continue_with',
          shape: 'rectangular',
          locale: 'vi',
          width: holder.current.clientWidth || 320,
        })
      })
      .catch(() => {
        if (!cancelled) setLoadFailed(true)
      })
    return () => {
      cancelled = true
    }
  }, [])

  if (!isGoogleSignInEnabled) return null

  return (
    <div className="mt-6" data-testid="google-signin">
      <div className="flex items-center gap-3 text-xs text-muted-foreground" aria-hidden="true">
        <span className="h-px flex-1 bg-border" />
        {t.divider}
        <span className="h-px flex-1 bg-border" />
      </div>
      <div ref={holder} className="mt-4 flex min-h-11 justify-center" aria-label={t.label} />
      {loadFailed && (
        <p role="alert" className="mt-2 text-sm text-danger">
          {t.loadError}
        </p>
      )}
      {login.isError && (
        <p role="alert" className="mt-2 text-sm text-danger">
          {getErrorMessage(login.error) || t.failed}
        </p>
      )}
    </div>
  )
}
