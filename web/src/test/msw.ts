import { HttpResponse } from 'msw'
import { setupServer } from 'msw/node'

import { API_BASE_URL } from '@/api/client'

/**
 * Máy chủ MSW dùng chung cho mọi test (khởi động trong `setup.ts`). Mặc định không có handler:
 * test tự khai báo bằng `server.use(...)`; request không có handler ⇒ lỗi (`onUnhandledFrame: 'error'`).
 */
export const server = setupServer()

/** Đường dẫn tuyệt đối tới API, vd. `apiUrl('/api/auth/login')`. */
export function apiUrl(path: string): string {
  return `${API_BASE_URL}${path}`
}

/** Body ProblemDetails giống backend (`code` là extension mã lỗi). */
export function problem(
  status: number,
  code?: string,
  extra: { detail?: string; errors?: Record<string, string[]>; title?: string } = {},
) {
  return HttpResponse.json(
    { type: 'about:blank', title: extra.title ?? 'Error', status, code, ...extra },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  )
}
