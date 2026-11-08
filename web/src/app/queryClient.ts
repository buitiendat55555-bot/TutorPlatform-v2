import { MutationCache, QueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'

/**
 * QueryClient dùng chung (W4, W7): lỗi mutation mặc định hiện toast (mutation tự xử lý thì đặt
 * `meta: { silent: true }`); query không retry khi lỗi 4xx (chỉ lỗi mạng/5xx).
 */
export function createQueryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 30_000,
        refetchOnWindowFocus: false,
        retry: (failureCount, error) => {
          if (isApiError(error) && error.status >= 400 && error.status < 500) return false
          return failureCount < 1
        },
      },
    },
    mutationCache: new MutationCache({
      onError: (error, _vars, _ctx, mutation) => {
        if (mutation.meta?.silent) return
        toast.error(getErrorMessage(error))
      },
    }),
  })
}
