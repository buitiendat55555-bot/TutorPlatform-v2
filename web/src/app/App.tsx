import { RouterProvider } from 'react-router/dom'

import { AppProviders } from '@/app/providers'
import { createAppRouter } from '@/app/router'
import { initAuth } from '@/features/auth'

// Lắp xác thực vào client API và khôi phục phiên từ `tp.rt` trước khi render route (W2).
initAuth()
const router = createAppRouter()

export function App() {
  return (
    <AppProviders>
      <RouterProvider router={router} />
    </AppProviders>
  )
}
