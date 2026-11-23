import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'
import { gamificationKeys } from '@/features/gamification'

export type Assignment = components['schemas']['AssignmentDto']
export type AssignmentSummary = components['schemas']['AssignmentSummaryDto']
export type AssignmentStatus = components['schemas']['AssignmentStatus']

export interface AssignmentListParams {
  status?: AssignmentStatus
  page: number
  pageSize: number
}

export const assignmentKeys = {
  all: ['assignments'] as const,
  lists: ['assignments', 'list'] as const,
  list: (params: AssignmentListParams) => ['assignments', 'list', params] as const,
  detail: (id: string) => ['assignments', 'detail', id] as const,
}

/** `GET /api/assignments`: backend tự lọc theo vai trò (học viên: bài của mình; gia sư: bài đã giao). */
export function useAssignments(params: AssignmentListParams) {
  return useQuery({
    queryKey: assignmentKeys.list(params),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/assignments', { params: { query: params }, signal })).data!,
    placeholderData: keepPreviousData,
  })
}

export function useAssignment(id: string) {
  return useQuery({
    queryKey: assignmentKeys.detail(id),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/assignments/{id}', { params: { path: { id } }, signal })).data!,
  })
}

/** Sau mỗi thao tác: ghi DTO mới vào chi tiết, làm mới danh sách. */
function useAssignmentChanged() {
  const queryClient = useQueryClient()
  return (a: Assignment, opts: { xp?: boolean } = {}) => {
    queryClient.setQueryData(assignmentKeys.detail(a.id), a)
    void queryClient.invalidateQueries({ queryKey: assignmentKeys.lists })
    if (opts.xp) void queryClient.invalidateQueries({ queryKey: gamificationKeys.all })
  }
}

export interface CreateAssignmentBody {
  title: string
  instructions: string
  dueAt: string
}

export function useCreateAssignment(bookingId: string) {
  const changed = useAssignmentChanged()
  return useMutation({
    mutationFn: async (body: CreateAssignmentBody) =>
      (
        await api.POST('/api/bookings/{bookingId}/assignments', {
          params: { path: { bookingId } },
          body,
        })
      ).data!,
    meta: { silent: true },
    onSuccess: (a) => changed(a),
  })
}

export function useSubmitAssignment(id: string) {
  const changed = useAssignmentChanged()
  return useMutation({
    mutationFn: async (text: string) =>
      (
        await api.PUT('/api/assignments/{id}/submission', {
          params: { path: { id } },
          body: { text },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: (a) => changed(a, { xp: true }),
  })
}

export function useAiGradeAssignment(id: string) {
  const changed = useAssignmentChanged()
  return useMutation({
    mutationFn: async () =>
      (await api.POST('/api/assignments/{id}/ai-grade', { params: { path: { id } } })).data!,
    meta: { silent: true },
    onSuccess: (a) => changed(a),
  })
}

export function useGradeAssignment(id: string) {
  const changed = useAssignmentChanged()
  return useMutation({
    mutationFn: async (body: { score: number; feedback: string | null }) =>
      (await api.POST('/api/assignments/{id}/grade', { params: { path: { id } }, body })).data!,
    meta: { silent: true },
    onSuccess: (a) => changed(a, { xp: true }),
  })
}
