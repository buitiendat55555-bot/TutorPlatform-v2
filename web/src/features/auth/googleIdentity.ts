/**
 * Google Identity Services (GIS): nạp `accounts.google.com/gsi/client` theo nhu cầu và dựng nút đăng nhập.
 * Nút chỉ hiện khi build có `VITE_GOOGLE_CLIENT_ID` (id công khai, không phải bí mật).
 */
const GSI_SRC = 'https://accounts.google.com/gsi/client'

interface GsiCredentialResponse {
  credential?: string
}

interface GsiId {
  initialize(config: {
    client_id: string
    callback: (response: GsiCredentialResponse) => void
    ux_mode?: 'popup'
    auto_select?: boolean
  }): void
  renderButton(parent: HTMLElement, options: Record<string, unknown>): void
}

declare global {
  interface Window {
    google?: { accounts?: { id?: GsiId } }
  }
}

export const googleClientId: string = (import.meta.env.VITE_GOOGLE_CLIENT_ID ?? '').trim()

export const isGoogleSignInEnabled = googleClientId.length > 0

let loading: Promise<GsiId> | null = null

/** Nạp script một lần; reject (và cho thử lại) nếu bị chặn/mất mạng. */
export function loadGoogleIdentity(): Promise<GsiId> {
  const ready = window.google?.accounts?.id
  if (ready) return Promise.resolve(ready)
  loading ??= new Promise<GsiId>((resolve, reject) => {
    const script = document.createElement('script')
    script.src = GSI_SRC
    script.async = true
    script.onload = () => {
      const id = window.google?.accounts?.id
      if (id) resolve(id)
      else reject(new Error('Google Identity Services unavailable'))
    }
    script.onerror = () => reject(new Error('Failed to load Google Identity Services'))
    document.head.appendChild(script)
  }).catch((error: unknown) => {
    loading = null
    document.querySelector(`script[src="${GSI_SRC}"]`)?.remove()
    throw error
  })
  return loading
}

export type { GsiCredentialResponse }
