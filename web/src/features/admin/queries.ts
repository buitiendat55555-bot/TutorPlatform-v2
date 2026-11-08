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
