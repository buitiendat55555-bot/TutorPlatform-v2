/**
 * Chế độ refresh token qua cookie HttpOnly (ADR 0017, phần B) — **opt-in** bằng biến build
 * `VITE_REFRESH_COOKIE=true`; mặc định tắt ⇒ refresh token trong body + `localStorage['tp.rt']`.
 *
 * Khi bật, mọi request `/api/auth/*` gửi `X-Client: web` (server mới dùng cookie, và header tuỳ
 * chỉnh buộc preflight CORS) và `credentials: 'include'` (trình duyệt gửi/nhận cookie `tp_rt`).
 * Server cũng phải bật `Auth:RefreshCookie:Enabled`, nếu không đăng nhập vẫn chạy nhưng mỗi lần tải
 * trang là mất phiên (body `refreshToken` có thật nhưng web không lưu).
 *
 * Đọc lúc gọi (không chụp lúc nạp module) để test bật/tắt được bằng `vi.stubEnv`.
 */
export function isRefreshCookieMode(): boolean {
  return import.meta.env.VITE_REFRESH_COOKIE === 'true'
}

export const CLIENT_HEADER = 'X-Client'
export const WEB_CLIENT = 'web'
export const AUTH_PATH_PREFIX = '/api/auth/'
