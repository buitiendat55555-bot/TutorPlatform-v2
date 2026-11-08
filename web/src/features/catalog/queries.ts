import { useQuery } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type Subject = components['schemas']['SubjectDto']
export type GradeLevel = components['schemas']['GradeLevelDto']

/** Danh mục môn/cấp học ít thay đổi ⇒ giữ 1 giờ (W4). */
const CATALOG_STALE = 60 * 60_000

export const catalogKeys = {
  subjects: ['catalog', 'subjects'] as const,
  grades: ['catalog', 'grade-levels'] as const,
}

export function useSubjects() {
  return useQuery({
    queryKey: catalogKeys.subjects,
    queryFn: async () => (await api.GET('/api/catalog/subjects')).data!,
    staleTime: CATALOG_STALE,
  })
}

export function useGradeLevels() {
  return useQuery({
    queryKey: catalogKeys.grades,
    queryFn: async () => {
      const data = (await api.GET('/api/catalog/grade-levels')).data!
      return [...data].sort((a, b) => Number(a.sortOrder) - Number(b.sortOrder))
    },
    staleTime: CATALOG_STALE,
  })
}
