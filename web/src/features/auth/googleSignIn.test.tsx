import { render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { QueryClient, QueryClientProvider } from '@tanstack/react-query'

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
