import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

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

export type Withdrawal = components['schemas']['WithdrawalDto']
export type WithdrawalStatus = components['schemas']['WithdrawalStatus']
export type CreateWithdrawal = components['schemas']['CreateWithdrawalRequest']

export const withdrawalKeys = {
  all: ['withdrawals'] as const,
  list: (page: number) => ['withdrawals', page] as const,
}

export const WITHDRAWALS_PAGE_SIZE = 10

export function useMyWithdrawals(page: number) {
  return useQuery({
    queryKey: withdrawalKeys.list(page),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/withdrawals', {
          params: { query: { page, pageSize: WITHDRAWALS_PAGE_SIZE } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

/** Rút/huỷ rút đổi cả số dư ví (Available ⇄ WithdrawalHold) ⇒ làm mới ví + danh sách rút. */
function useWithdrawalChanged() {
  const queryClient = useQueryClient()
  return () => {
    void queryClient.invalidateQueries({ queryKey: withdrawalKeys.all })
    void queryClient.invalidateQueries({ queryKey: walletKeys.all })
  }
}

export function useCreateWithdrawal() {
  const changed = useWithdrawalChanged()
  return useMutation({
    mutationFn: async (body: CreateWithdrawal) =>
      (await api.POST('/api/withdrawals', { body })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useCancelWithdrawal() {
  const changed = useWithdrawalChanged()
  return useMutation({
    mutationFn: async (id: string) =>
      (await api.POST('/api/withdrawals/{id}/cancel', { params: { path: { id } } })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}
