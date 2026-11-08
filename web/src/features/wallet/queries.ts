import { keepPreviousData, useQuery } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type Wallet = components['schemas']['WalletDto']
export type WalletTransaction = components['schemas']['WalletTransactionDto']
export type JournalType = components['schemas']['JournalType']

export const walletKeys = {
  all: ['wallet'] as const,
  balance: ['wallet', 'balance'] as const,
  transactions: (page: number) => ['wallet', 'transactions', page] as const,
}

export function useWallet(enabled = true) {
  return useQuery({
    queryKey: walletKeys.balance,
    queryFn: async ({ signal }) => (await api.GET('/api/wallet', { signal })).data!,
    enabled,
  })
}

export const TRANSACTIONS_PAGE_SIZE = 20

export function useWalletTransactions(page: number) {
  return useQuery({
    queryKey: walletKeys.transactions(page),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/wallet/transactions', {
          params: { query: { page, pageSize: TRANSACTIONS_PAGE_SIZE } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}
