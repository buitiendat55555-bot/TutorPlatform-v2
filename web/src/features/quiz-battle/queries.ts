import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { api } from '@/api/client'

import type { LeaderboardPeriod, QuestionRequest } from './types'

export const HISTORY_PAGE_SIZE = 10
export const LEADERBOARD_PAGE_SIZE = 10
export const QUESTION_PAGE_SIZE = 20

export interface QuestionListParams {
  subjectKey: string
  /** `undefined` ⇒ mọi trạng thái. */
  isActive: boolean | undefined
  page: number
}

export const quizBattleKeys = {
  all: ['quiz-battle'] as const,
  subjects: ['quiz-battle', 'subjects'] as const,
  mine: (page: number) => ['quiz-battle', 'mine', page] as const,
  leaderboard: (period: LeaderboardPeriod, page: number) =>
    ['quiz-battle', 'leaderboard', period, page] as const,
  adminAll: ['admin', 'quiz-battle'] as const,
  adminList: (p: QuestionListParams) => ['admin', 'quiz-battle', 'list', p] as const,
}

/** Môn chơi được (đủ câu hỏi cho một trận). */
export function useBattleSubjects() {
  return useQuery({
    queryKey: quizBattleKeys.subjects,
    queryFn: async ({ signal }) => (await api.GET('/api/quiz-battle/subjects', { signal })).data!,
    staleTime: 5 * 60_000,
  })
}

export function useMyMatches(page: number) {
  return useQuery({
    queryKey: quizBattleKeys.mine(page),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/quiz-battle/matches/mine', {
          params: { query: { page, pageSize: HISTORY_PAGE_SIZE } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

export function useLeaderboard(period: LeaderboardPeriod, page: number) {
  return useQuery({
    queryKey: quizBattleKeys.leaderboard(period, page),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/quiz-battle/leaderboard', {
          params: { query: { period, page, pageSize: LEADERBOARD_PAGE_SIZE } },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

function useBattleChanged() {
  const queryClient = useQueryClient()
  return () => void queryClient.invalidateQueries({ queryKey: quizBattleKeys.all })
}

/** Tạo phòng riêng (`subjectKey: null` ⇒ trộn mọi môn). Lỗi hiển thị tại sảnh. */
export function useCreateMatch() {
  const changed = useBattleChanged()
  return useMutation({
    mutationFn: async (subjectKey: string | null) =>
      (await api.POST('/api/quiz-battle/matches', { body: { subjectKey } })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useJoinMatch() {
  const changed = useBattleChanged()
  return useMutation({
    mutationFn: async (code: string) =>
      (await api.POST('/api/quiz-battle/matches/join', { body: { code } })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useQuickMatch() {
  const changed = useBattleChanged()
  return useMutation({
    mutationFn: async (subjectKey: string | null) =>
      (await api.POST('/api/quiz-battle/matches/quick', { body: { subjectKey } })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

// ---------- Quản trị ----------

export function useAdminQuestions(params: QuestionListParams) {
  const { subjectKey, isActive, page } = params
  return useQuery({
    queryKey: quizBattleKeys.adminList(params),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/admin/quiz-battle/questions', {
          params: {
            query: {
              page,
              pageSize: QUESTION_PAGE_SIZE,
              ...(subjectKey ? { subjectKey } : {}),
              ...(isActive === undefined ? {} : { isActive }),
            },
          },
          signal,
        })
      ).data!,
    placeholderData: keepPreviousData,
  })
}

function useQuestionsChanged() {
  const queryClient = useQueryClient()
  return () => void queryClient.invalidateQueries({ queryKey: quizBattleKeys.adminAll })
}

export function useCreateQuestion() {
  const changed = useQuestionsChanged()
  return useMutation({
    mutationFn: async (body: QuestionRequest) =>
      (await api.POST('/api/admin/quiz-battle/questions', { body })).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useUpdateQuestion() {
  const changed = useQuestionsChanged()
  return useMutation({
    mutationFn: async ({ id, body }: { id: string; body: QuestionRequest }) =>
      (
        await api.PUT('/api/admin/quiz-battle/questions/{id}', {
          params: { path: { id } },
          body,
        })
      ).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}

export function useDeactivateQuestion() {
  const changed = useQuestionsChanged()
  return useMutation({
    mutationFn: async (id: string) =>
      (
        await api.POST('/api/admin/quiz-battle/questions/{id}/deactivate', {
          params: { path: { id } },
        })
      ).data!,
    meta: { silent: true },
    onSuccess: () => changed(),
  })
}
