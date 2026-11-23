import createClient from 'openapi-fetch'

import type { paths } from '@/api/generated/schema'
import { resolveApiBaseUrl } from '@/api/baseUrl'
import { networkError, toApiError } from '@/api/problem'
import {
  AUTH_PATH_PREFIX,
  CLIENT_HEADER,
  isRefreshCookieMode,
  WEB_CLIENT,
} from '@/api/refreshCookieMode'

export const API_BASE_URL: string = resolveApiBaseUrl(import.meta.env)

/**
 * Chỗ cắm xác thực cho wrapper `fetch` (Task 2 lắp `authStore` + refresh vào đây).
 * - `getAccessToken`: token hiện tại (có thể refresh chủ động nếu sắp hết hạn).
 * - `refreshAfterUnauthorized`: gọi khi gặp 401 — trả token mới để gửi lại request, `null` nếu hết phiên.
 */
export interface AuthHooks {
  getAccessToken(): Promise<string | null>
  refreshAfterUnauthorized(failedToken: string | null): Promise<string | null>
}

let authHooks: AuthHooks | null = null

export function configureAuth(hooks: AuthHooks | null) {
  authHooks = hooks
}

/** Các endpoint không gắn access token và không tự refresh khi 401 (tránh vòng lặp). */
const ANONYMOUS_AUTH_PATHS = [
  '/api/auth/login',
  '/api/auth/register',
  '/api/auth/refresh',
  '/api/auth/google',
  '/api/auth/confirm-email',
  '/api/auth/resend-confirmation',
  '/api/auth/forgot-password',
  '/api/auth/reset-password',
]

function isAnonymousAuthRequest(request: Request): boolean {
  const { pathname } = new URL(request.url)
  return ANONYMOUS_AUTH_PATHS.includes(pathname)
}

/**
 * Chế độ cookie (opt-in, `VITE_REFRESH_COOKIE`): mọi `/api/auth/*` gửi `X-Client: web` +
 * `credentials: 'include'` để trình duyệt gửi/nhận cookie HttpOnly `tp_rt`. Request khác không đổi
 * (API thường dùng Bearer, không cần cookie). Tắt ⇒ trả nguyên request.
 */
function withAuthTransport(request: Request): Request {
  if (!isRefreshCookieMode()) return request
  if (!new URL(request.url).pathname.startsWith(AUTH_PATH_PREFIX)) return request
  const prepared = new Request(request, { credentials: 'include' })
  prepared.headers.set(CLIENT_HEADER, WEB_CLIENT)
  return prepared
}

async function send(request: Request, token: string | null): Promise<Response> {
  const req = request.clone()
  if (token) req.headers.set('Authorization', `Bearer ${token}`)
  try {
    return await globalThis.fetch(req)
  } catch (cause) {
    throw networkError(cause)
  }
}

/**
 * Wrapper `fetch` dùng cho openapi-fetch (W2, W7): gắn `Authorization`, gặp 401 thì refresh một
 * lần rồi gửi lại, và ném `ApiError` cho mọi status ≥ 400 để Query/Mutation nhận lỗi thống nhất.
 */
export async function apiFetch(input: Request): Promise<Response> {
  const request = withAuthTransport(input)
  const anonymous = isAnonymousAuthRequest(request)
  const hooks = anonymous ? null : authHooks
  const token = hooks ? await hooks.getAccessToken() : null

  let response = await send(request, token)

  if (response.status === 401 && hooks) {
    const fresh = await hooks.refreshAfterUnauthorized(token)
    if (fresh) response = await send(request, fresh)
  }

  if (!response.ok) throw await toApiError(response)
  return response
}

export const api = createClient<paths>({ baseUrl: API_BASE_URL, fetch: apiFetch })
