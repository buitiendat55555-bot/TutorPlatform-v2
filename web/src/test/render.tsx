import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider, type RouteObject } from 'react-router'

import { AppProviders } from '@/app/providers'
import { createQueryClient } from '@/app/queryClient'
import { routes as appRoutes } from '@/app/router'
import { initAuth } from '@/features/auth'

/**
 * Render ứng dụng tại một đường dẫn bằng memory router với đủ provider như khi chạy thật.
 * Trả thêm `router` (đọc `router.state.location`) và `queryClient`.
 */
export function renderRoute(path = '/', options: { routes?: RouteObject[] } = {}) {
  initAuth()
  const router = createMemoryRouter(options.routes ?? appRoutes, { initialEntries: [path] })
  const queryClient = createQueryClient()
  const result = render(
    <AppProviders queryClient={queryClient}>
      <RouterProvider router={router} />
    </AppProviders>,
  )
  return { ...result, router, queryClient }
}
