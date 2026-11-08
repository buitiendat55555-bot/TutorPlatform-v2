import { keepPreviousData, useInfiniteQuery, useQuery } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

import type { SearchQuery } from './searchParams'

export type TutorSummary = components['schemas']['TutorSummaryDto']
export type TutorProfile = components['schemas']['PublicTutorProfileDto']
export type TutorReview = components['schemas']['TutorReviewDto']
export type AvailabilitySlot = components['schemas']['AvailabilitySlotDto']
export type BusySlot = components['schemas']['BusySlotDto']
export type TeachingMode = components['schemas']['TeachingMode']

export const tutorKeys = {
  all: ['tutors'] as const,
  search: (params: SearchQuery) => ['tutors', 'search', params] as const,
  detail: (id: string) => ['tutors', 'detail', id] as const,
  reviews: (id: string) => ['tutors', 'reviews', id] as const,
  busy: (id: string, from: string, to: string) => ['tutors', 'busy', id, from, to] as const,
}

export function useTutorSearch(params: SearchQuery, enabled = true) {
  return useQuery({
    queryKey: tutorKeys.search(params),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/tutors', { params: { query: params }, signal })).data!,
    placeholderData: keepPreviousData,
    enabled,
  })
}

export function useTutor(id: string) {
  return useQuery({
    queryKey: tutorKeys.detail(id),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/tutors/{id}', { params: { path: { id } }, signal })).data!,
  })
}

const REVIEWS_PAGE_SIZE = 5

export function useTutorReviews(id: string) {
  return useInfiniteQuery({
    queryKey: tutorKeys.reviews(id),
    initialPageParam: 1,
    queryFn: async ({ pageParam, signal }) =>
      (
        await api.GET('/api/tutors/{id}/reviews', {
          params: { path: { id }, query: { page: pageParam, pageSize: REVIEWS_PAGE_SIZE } },
          signal,
        })
      ).data!,
    getNextPageParam: (last) => {
      const page = Number(last.page)
      return page * Number(last.pageSize) < Number(last.totalCount) ? page + 1 : undefined
    },
  })
}

/** Khung bận của gia sư trong [from, to) — ISO UTC, tối đa 31 ngày (giới hạn API). */
export function useTutorBusy(id: string, from: string, to: string, enabled = true) {
  return useQuery({
    queryKey: tutorKeys.busy(id, from, to),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/tutors/{id}/busy', {
          params: { path: { id }, query: { from, to } },
          signal,
        })
      ).data!,
    enabled,
    staleTime: 15_000,
  })
}
