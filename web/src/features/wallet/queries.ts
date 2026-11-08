import { useQuery } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type Wallet = components['schemas']['WalletDto']

export const walletKeys = {
  all: ['wallet'] as const,
  balance: ['wallet', 'balance'] as const,
}

export function useWallet(enabled = true) {
  return useQuery({
    queryKey: walletKeys.balance,
    queryFn: async ({ signal }) => (await api.GET('/api/wallet', { signal })).data!,
    enabled,
  })
}
