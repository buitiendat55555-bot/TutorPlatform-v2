import { useQuery } from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type ClassroomSession = components['schemas']['ClassroomSessionDto']

export const classroomKeys = {
  session: (id: string) => ['classroom', id] as const,
}

/** Thông tin vào lớp: môn, giờ, đối phương, iceServers, fallbackMeetingUrl, cửa sổ vào lớp. */
export function useClassroomSession(sessionId: string) {
  return useQuery({
    queryKey: classroomKeys.session(sessionId),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/classroom/sessions/{sessionId}', {
          params: { path: { sessionId } },
          signal,
        })
      ).data!,
    staleTime: 60_000,
  })
}
