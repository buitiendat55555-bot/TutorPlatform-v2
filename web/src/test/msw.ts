import { http, HttpResponse } from 'msw'
import { setupServer } from 'msw/node'

import { API_BASE_URL } from '@/api/client'

/** Đường dẫn tuyệt đối tới API, vd. `apiUrl('/api/auth/login')`. */
export function apiUrl(path: string): string {
  return `${API_BASE_URL}${path}`
}

export function publicConfig(overrides: Record<string, number | string> = {}) {
  return {
    paymentTimeoutMinutes: 15,
    freeCancellationHours: 24,
    disputeWindowHours: 24,
    classroomJoinBeforeMinutes: 15,
    classroomJoinAfterMinutes: 30,
    timeZone: 'Asia/Ho_Chi_Minh',
    minLeadTimeHours: 2,
    maxAdvanceDays: 60,
    ...overrides,
  }
}

/** Tóm tắt thành tích của người dùng mới (cấp 1, 0 XP, chưa có huy hiệu nào), ghi đè từng phần. */
export function gamificationSummary(overrides: Record<string, unknown> = {}) {
  return {
    totalXp: 0,
    level: 1,
    xpIntoLevel: 0,
    xpForNextLevel: 100,
    badges: [],
    recent: [],
    ...overrides,
  }
}

/**
 * Handler mặc định (giữ qua `resetHandlers`): chuông thông báo có trên mọi trang sau đăng nhập,
 * nên mặc định trả "không có thông báo". Test thông báo tự ghi đè bằng `server.use(...)`.
 */
const defaultHandlers = [
  // Hằng chính sách công khai (giống mặc định backend); test riêng ghi đè để kiểm số khác.
  http.get(apiUrl('/api/config'), () => HttpResponse.json(publicConfig())),
  // Chip cấp độ ở chân sidebar (học viên/gia sư) có trên mọi trang sau đăng nhập: mặc định người mới.
  http.get(apiUrl('/api/gamification/me'), () => HttpResponse.json(gamificationSummary())),
  http.get(apiUrl('/api/notifications/unread-count'), () => HttpResponse.json({ count: 0 })),
  http.get(apiUrl('/api/notifications'), () =>
    HttpResponse.json({ items: [], page: 1, pageSize: 20, totalCount: 0, totalPages: 0 }),
  ),
]

/**
 * Máy chủ MSW dùng chung cho mọi test (khởi động trong `setup.ts`). Ngoài handler mặc định ở trên,
 * test tự khai báo bằng `server.use(...)`; request không có handler ⇒ lỗi (`onUnhandledFrame: 'error'`).
 */
export const server = setupServer(...defaultHandlers)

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
