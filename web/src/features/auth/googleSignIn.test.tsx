import { render, screen, waitFor } from '@testing-library/react'
import { http, HttpResponse } from 'msw'
import { MemoryRouter, useLocation } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

import { authResponse, studentUser, tutorUser } from '@/test/fixtures/auth'
import { apiUrl, problem, server } from '@/test/msw'

async function setup(clientId: string) {
  vi.resetModules()
  vi.stubEnv('VITE_GOOGLE_CLIENT_ID', clientId)
  const { GoogleSignInButton } = await import('./components/GoogleSignInButton')
  const client = new QueryClient()
  return render(
    <QueryClientProvider client={client}>
      <MemoryRouter>
        <GoogleSignInButton role="Tutor" />
      </MemoryRouter>
    </QueryClientProvider>,
  )
}

describe('GoogleSignInButton', () => {
  beforeEach(() => {
    delete window.google
  })
  afterEach(() => {
    vi.unstubAllEnvs()
    document.querySelectorAll('script[src*="gsi/client"]').forEach((n) => n.remove())
  })

  it('không render gì khi chưa cấu hình client id', async () => {
    await setup('')
    expect(screen.queryByTestId('google-signin')).toBeNull()
    expect(document.querySelector('script[src*="gsi/client"]')).toBeNull()
  })

  it('có client id: nạp GIS, khởi tạo với client id và dựng nút', async () => {
    const initialize = vi.fn()
    const renderButton = vi.fn()
    await setup('abc.apps.googleusercontent.com')
    expect(screen.getByTestId('google-signin')).toBeTruthy()
    window.google = { accounts: { id: { initialize, renderButton } } }
    document.querySelector<HTMLScriptElement>('script[src*="gsi/client"]')!.onload!(
      new Event('load'),
    )
    await waitFor(() => expect(renderButton).toHaveBeenCalled())
    expect(initialize).toHaveBeenCalledWith(
      expect.objectContaining({ client_id: 'abc.apps.googleusercontent.com', ux_mode: 'popup' }),
    )
  })

  it('script bị chặn: báo lỗi nhẹ, vẫn dùng được email', async () => {
    await setup('abc.apps.googleusercontent.com')
    document.querySelector<HTMLScriptElement>('script[src*="gsi/client"]')!.onerror!(
      new Event('error'),
    )
    expect((await screen.findByRole('alert')).textContent).toContain('Không tải được nút Google')
  })
})

function Where() {
  return <p data-testid="where">{useLocation().pathname}</p>
}

/** Dựng nút với GIS giả; trả về hàm giả lập Google gọi callback sau khi người dùng chọn tài khoản. */
async function setupWithCallback(props: { role?: 'Student' | 'Tutor'; next?: string | null } = {}) {
  vi.resetModules()
  vi.stubEnv('VITE_GOOGLE_CLIENT_ID', 'abc.apps.googleusercontent.com')
  const { GoogleSignInButton } = await import('./components/GoogleSignInButton')
  const initialize = vi.fn()
  window.google = { accounts: { id: { initialize, renderButton: vi.fn() } } }
  render(
    <QueryClientProvider client={new QueryClient()}>
      <MemoryRouter initialEntries={['/dang-nhap']}>
        <GoogleSignInButton {...props} />
        <Where />
      </MemoryRouter>
    </QueryClientProvider>,
  )
  await waitFor(() => expect(initialize).toHaveBeenCalled())
  const config = initialize.mock.calls[0]![0] as { callback: (r: { credential?: string }) => void }
  return (credential?: string) => config.callback({ credential })
}

describe('GoogleSignInButton sau khi Google trả credential', () => {
  beforeEach(() => {
    delete window.google
  })
  afterEach(() => {
    vi.unstubAllEnvs()
  })

  it('gửi idToken + vai trò tới /api/auth/google rồi chuyển về trang chủ của vai trò', async () => {
    let body: unknown
    server.use(
      http.post(apiUrl('/api/auth/google'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(authResponse(tutorUser))
      }),
    )
    const pick = await setupWithCallback({ role: 'Tutor' })
    pick('gid-token-1')
    await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/gia-su-cua-toi'))
    expect(body).toEqual({ idToken: 'gid-token-1', role: 'Tutor' })
  })

  it('không truyền vai trò thì gửi role null; học viên về lịch học', async () => {
    let body: unknown
    server.use(
      http.post(apiUrl('/api/auth/google'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(authResponse(studentUser))
      }),
    )
    const pick = await setupWithCallback()
    pick('gid-token-2')
    await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/hoc-vien/lich-hoc'))
    expect(body).toEqual({ idToken: 'gid-token-2', role: null })
  })

  it('có next thì chuyển tới next thay vì trang chủ vai trò', async () => {
    server.use(
      http.post(apiUrl('/api/auth/google'), () => HttpResponse.json(authResponse(studentUser))),
    )
    const pick = await setupWithCallback({ next: '/gia-su' })
    pick('gid-token-3')
    await waitFor(() => expect(screen.getByTestId('where').textContent).toBe('/gia-su'))
  })

  it('credential rỗng thì không gọi API', async () => {
    let calls = 0
    server.use(
      http.post(apiUrl('/api/auth/google'), () => {
        calls += 1
        return HttpResponse.json(authResponse())
      }),
    )
    const pick = await setupWithCallback()
    pick(undefined)
    pick('')
    await new Promise((r) => setTimeout(r, 50))
    expect(calls).toBe(0)
    expect(screen.getByTestId('where').textContent).toBe('/dang-nhap')
  })

  it('server từ chối token (401): hiện lỗi, không chuyển trang', async () => {
    server.use(
      http.post(apiUrl('/api/auth/google'), () =>
        problem(401, 'InvalidGoogleToken', { detail: 'Token Google không hợp lệ.' }),
      ),
    )
    const pick = await setupWithCallback()
    pick('bad-token')
    expect((await screen.findByRole('alert')).textContent).not.toBe('')
    expect(screen.getByTestId('where').textContent).toBe('/dang-nhap')
  })
})
