import { useLocation } from 'react-router'

import type { Role } from '@/app/navigation'

/** Danh sách bài tập của học viên. */
export const STUDENT_ASSIGNMENTS_PATH = '/bai-tap'
/** Danh sách bài đã giao của gia sư. */
export const TUTOR_ASSIGNMENTS_PATH = '/gia-su-cua-toi/bai-tap'

export function assignmentsPath(role: Role | null | undefined): string {
  return role === 'Tutor' ? TUTOR_ASSIGNMENTS_PATH : STUDENT_ASSIGNMENTS_PATH
}

export function assignmentPath(id: string, role: Role | null | undefined): string {
  return `${assignmentsPath(role)}/${id}`
}

/** Vai trò theo khu vực route đang mở (route đã chặn vai trò bằng `RequireAuth`). */
export function useRouteRole(): 'Student' | 'Tutor' {
  const { pathname } = useLocation()
  return pathname.startsWith(TUTOR_ASSIGNMENTS_PATH) ? 'Tutor' : 'Student'
}
