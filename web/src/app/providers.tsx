import { QueryClientProvider, type QueryClient } from '@tanstack/react-query'
import { useEffect, useState, type ReactNode } from 'react'

import { createQueryClient } from '@/app/queryClient'
import { Toaster } from '@/components/ui/sonner'
import { TooltipProvider } from '@/components/ui/tooltip'
import { watchSessionChanges } from '@/features/auth/sessionReset'
import { hubManager } from '@/lib/realtime/hubManager'

/** Provider dùng chung cho toàn ứng dụng (TanStack Query, tooltip, toast). */
export function AppProviders({
  children,
  queryClient: injected,
}: {
  children: ReactNode
  queryClient?: QueryClient
}) {
  const [queryClient] = useState(() => injected ?? createQueryClient())
  // Hết phiên hoặc đổi người dùng (kể cả do tab khác) ⇒ không để lại dữ liệu/kết nối của người trước.
  useEffect(
    () =>
      watchSessionChanges(() => {
        hubManager.stopAll()
        queryClient.clear()
      }),
    [queryClient],
  )
  return (
    <QueryClientProvider client={queryClient}>
      <TooltipProvider delayDuration={300}>
        {children}
        <Toaster />
      </TooltipProvider>
    </QueryClientProvider>
  )
}
