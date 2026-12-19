import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type AdminTutorSummary = components['schemas']['AdminTutorSummaryDto']
export type AdminTutorDetail = components['schemas']['AdminTutorDetailDto']
export type TutorStatus = components['schemas']['TutorStatus']
export type TutorCertificate = components['schemas']['TutorCertificateDto']
export type UserSummary = components['schemas']['UserSummaryDto']

export const ADMIN_PAGE_SIZE = 20

/** Khoá Query của admin (W4): gốc `['admin', <tài nguyên>, params]`. */
export const adminKeys = {
  all: ['admin'] as const,
  tutors: ['admin', 'tutors'] as const,
  tutorList: (p: { status: TutorStatus; page: number }) => ['admin', 'tutors', 'list', p] as const,
  tutor: (id: string) => ['admin', 'tutors', 'detail', id] as const,
  users: ['admin', 'users'] as const,
  userList: (p: { search: string; role: string; page: number }) =>
    ['admin', 'users', 'list', p] as const,
}

// ---------- Duyệt gia sư ----------

export function useAdminTutors(params: { status: TutorStatus; page: number; pageSize?: number }) {
  const { status, page, pageSize = ADMIN_PAGE_SIZE } = params
  return useQuery({
    queryKey: adminKeys.tutorList({ status, page }),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/tutors', {
          params: { query: { status, page, pageSize } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

export function useAdminTutor(id: string) {
  return useQuery({
    queryKey: adminKeys.tutor(id),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/admin/tutors/{id}', { params: { path: { id } }, signal })).data!,
  })
}

function useTutorReviewed() {
  const queryClient = useQueryClient()
  return () => {
    void queryClient.invalidateQueries({ queryKey: adminKeys.tutors })
    // Hồ sơ đổi trạng thái ⇒ kết quả tìm kiếm công khai đổi theo.
    void queryClient.invalidateQueries({ queryKey: ['tutors'] })
  }
}

export function useApproveTutor(id: string) {
  const changed = useTutorReviewed()
  return useMutation({
    mutationFn: async () => {
      await api.POST('/api/admin/tutors/{id}/approve', { params: { path: { id } } })
    },
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useRejectTutor(id: string) {
  const changed = useTutorReviewed()
  return useMutation({
    mutationFn: async (reason: string) => {
      await api.POST('/api/admin/tutors/{id}/reject', {
        params: { path: { id } },
        body: { reason },
      })
    },
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

/** Tải tệp bằng cấp qua API có token (W13) rồi trả blob — không đặt token lên URL. */
export async function fetchAdminCertificate(tutorId: string, certId: string): Promise<Blob> {
  const { data } = await api.GET('/api/admin/tutors/{id}/certificates/{certId}/file', {
    params: { path: { id: tutorId, certId } },
    parseAs: 'blob',
  })
  return data as Blob
}

// ---------- Người dùng ----------

export function useAdminUsers(params: { search: string; role: string; page: number }) {
  return useQuery({
    queryKey: adminKeys.userList(params),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/users', {
          params: {
            query: {
              page: params.page,
              pageSize: ADMIN_PAGE_SIZE,
              ...(params.search ? { search: params.search } : {}),
              ...(params.role ? { role: params.role } : {}),
            },
          },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

export function useSetUserLock() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, lock }: { id: string; lock: boolean }) => {
      if (lock) await api.POST('/api/admin/users/{id}/lock', { params: { path: { id } } })
      else await api.POST('/api/admin/users/{id}/unlock', { params: { path: { id } } })
    },
    meta: { silent: true },
    onSuccess: () => void queryClient.invalidateQueries({ queryKey: adminKeys.users }),
  })
}

// ---------- Tài chính: thanh toán, khiếu nại, rút tiền, đối soát ----------

export type AdminPayment = components['schemas']['AdminPaymentDto']
export type PaymentStatus = components['schemas']['PaymentStatus']
export type Dispute = components['schemas']['DisputeDto']
export type DisputeStatus = components['schemas']['DisputeStatus']
export type AdminWithdrawal = components['schemas']['AdminWithdrawalDto']
export type WithdrawalStatus = components['schemas']['WithdrawalStatus']
export type FinanceSummary = components['schemas']['FinanceSummaryDto']
export type IntegrityReport = components['schemas']['IntegrityReportDto']
export type FinanceTrend = components['schemas']['FinanceTrendDto']
export type DisputeAction = 'release' | 'refund'

export interface PaymentFilter {
  status: PaymentStatus | ''
  from: string
  to: string
  page: number
}

export const financeKeys = {
  payments: (f: PaymentFilter) => ['admin', 'payments', f] as const,
  disputes: ['admin', 'disputes'] as const,
  disputeList: (p: { status: DisputeStatus; page: number }) =>
    ['admin', 'disputes', 'list', p] as const,
  withdrawals: ['admin', 'withdrawals'] as const,
  withdrawalList: (p: { status: WithdrawalStatus; page: number }) =>
    ['admin', 'withdrawals', 'list', p] as const,
  withdrawal: (id: string) => ['admin', 'withdrawals', 'detail', id] as const,
  finance: ['admin', 'finance'] as const,
  summary: (r: { from: string; to: string }) => ['admin', 'finance', 'summary', r] as const,
  integrity: ['admin', 'finance', 'integrity'] as const,
}

export function useAdminPayments(f: PaymentFilter) {
  return useQuery({
    queryKey: financeKeys.payments(f),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/payments', {
          params: {
            query: {
              page: f.page,
              pageSize: ADMIN_PAGE_SIZE,
              ...(f.status ? { status: f.status } : {}),
              ...(f.from ? { from: f.from } : {}),
              ...(f.to ? { to: f.to } : {}),
            },
          },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

export function useAdminDisputes(params: {
  status: DisputeStatus
  page: number
  pageSize?: number
}) {
  const { status, page, pageSize = ADMIN_PAGE_SIZE } = params
  return useQuery({
    queryKey: financeKeys.disputeList({ status, page }),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/disputes', {
          params: { query: { status, page, pageSize } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

/** Tiền thay đổi ⇒ làm mới mọi số liệu tài chính của admin. */
function useMoneyChanged() {
  const queryClient = useQueryClient()
  return () => {
    for (const key of [
      financeKeys.disputes,
      financeKeys.withdrawals,
      financeKeys.finance,
      ['admin', 'payments'],
    ])
      void queryClient.invalidateQueries({ queryKey: key })
  }
}

export function useResolveDispute() {
  const changed = useMoneyChanged()
  return useMutation({
    mutationFn: async ({ id, action, note }: { id: string; action: DisputeAction; note: string }) =>
      (
        await api.POST('/api/admin/disputes/{id}/resolve', {
          params: { path: { id } },
          body: { action, note },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useAdminWithdrawals(params: {
  status: WithdrawalStatus
  page: number
  pageSize?: number
}) {
  const { status, page, pageSize = ADMIN_PAGE_SIZE } = params
  return useQuery({
    queryKey: financeKeys.withdrawalList({ status, page }),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/withdrawals', {
          params: { query: { status, page, pageSize } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

/** Chi tiết có số tài khoản đầy đủ — chỉ tải khi admin mở hộp duyệt chuyển khoản, không cache lâu. */
export function useAdminWithdrawal(id: string | null) {
  return useQuery({
    queryKey: financeKeys.withdrawal(id ?? ''),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/withdrawals/{id}', {
          params: { path: { id: id! } },
          signal,
        })
      ).data!,
    enabled: id !== null,
    staleTime: 0,
    gcTime: 0,
  })
}

export function useApproveWithdrawal() {
  const changed = useMoneyChanged()
  return useMutation({
    mutationFn: async ({ id, reference }: { id: string; reference: string | null }) =>
      (
        await api.POST('/api/admin/withdrawals/{id}/approve', {
          params: { path: { id } },
          body: { reference },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useRejectWithdrawal() {
  const changed = useMoneyChanged()
  return useMutation({
    mutationFn: async ({ id, reason }: { id: string; reason: string }) =>
      (
        await api.POST('/api/admin/withdrawals/{id}/reject', {
          params: { path: { id } },
          body: { reason },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

/** Xu hướng 30 ngày (mặc định phía API) cho biểu đồ trang tổng quan. */
export function useFinanceTrend() {
  return useQuery({
    queryKey: ['admin', 'finance', 'trend'] as const,
    queryFn: async ({ signal }) => (await api.GET('/api/admin/finance/trend', { signal })).data!,
  })
}

export function useFinanceSummary(range: { from: string; to: string }) {
  return useQuery({
    queryKey: financeKeys.summary(range),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/finance/summary', {
          params: {
            query: {
              ...(range.from ? { from: range.from } : {}),
              ...(range.to ? { to: range.to } : {}),
            },
          },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

/** Kiểm toàn vẹn sổ cái: chạy khi admin bấm (không tự chạy lúc vào trang). */
export function useLedgerIntegrity() {
  return useQuery({
    queryKey: financeKeys.integrity,
    queryFn: async ({ signal }) =>
      (await api.GET('/api/admin/finance/integrity', { signal })).data!,
    enabled: false,
    staleTime: Infinity,
  })
}

// ---------- Trợ giảng AI ----------

export type AiOverview = components['schemas']['AiAdminOverviewDto']
export type AiOverviewDay = components['schemas']['AiAdminDayDto']
export type AiHealth = components['schemas']['AiAdminHealthDto']

export const aiAdminKeys = {
  overview: (days: number) => ['admin', 'ai', 'overview', days] as const,
}

/** `GET /api/admin/ai/overview?days=` — chỉ số liệu tổng hợp, không có nội dung hội thoại. */
export function useAiOverview(days: number) {
  return useQuery({
    queryKey: aiAdminKeys.overview(days),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/admin/ai/overview', { params: { query: { days } }, signal })).data!,
    placeholderData: keepPreviousData,
    // Trạng thái máy chạy mô hình đổi theo thời gian thực ⇒ làm mới mỗi phút khi trang mở.
    refetchInterval: 60_000,
  })
}
