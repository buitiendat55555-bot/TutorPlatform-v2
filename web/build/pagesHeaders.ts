/**
 * Sinh tệp `_headers` của Cloudflare Pages lúc build (GĐ8 Task 6) theo `VITE_API_BASE_URL`, để CSP
 * chỉ cho phép đúng origin API (fetch/SSE) và WebSocket của SignalR (`wss://` cùng host).
 *
 * Giới hạn của Pages: tối đa 100 quy tắc, mỗi dòng ≤ 2.000 ký tự (kiểm trong `buildPagesHeaders`).
 * Tài liệu: https://developers.cloudflare.com/pages/configuration/headers/
 */

/** Cổng thanh toán VNPay sandbox: trang thanh toán là điều hướng, nhưng giữ `form-action` cho chắc. */
export const VNPAY_SANDBOX_ORIGIN = 'https://sandbox.vnpayment.vn'

/** Nhúng video giới thiệu gia sư (xem `src/features/tutors/videoEmbed.ts`). */
export const VIDEO_EMBED_ORIGINS = ['https://www.youtube-nocookie.com', 'https://player.vimeo.com']

/** Google Identity Services (nút "Tiếp tục với Google"); chỉ vào CSP khi bật `googleSignIn`. */
export const GOOGLE_GSI_SCRIPT = 'https://accounts.google.com/gsi/client'
export const GOOGLE_GSI_PATH = 'https://accounts.google.com/gsi/'

export const PAGES_LINE_LIMIT = 2000

export interface PagesHeadersOptions {
  /** Địa chỉ API tuyệt đối, vd. `https://tutorplatform-api.onrender.com`. */
  apiBaseUrl: string
  /** Origin bổ sung cho `form-action` (mặc định VNPay sandbox). */
  formActionOrigins?: string[]
  /** Bật khi có `VITE_GOOGLE_CLIENT_ID`: mở CSP tối thiểu cho Google Identity Services. */
  googleSignIn?: boolean
}

export interface ApiOrigins {
  http: string
  ws: string
  secure: boolean
}

const LOCAL_HOSTS = new Set(['localhost', '127.0.0.1', '[::1]'])

/** Origin HTTP và WebSocket của API. Chỉ cho `http:` khi là máy cục bộ (xem trước/E2E). */
export function apiOrigins(apiBaseUrl: string): ApiOrigins {
  let url: URL
  try {
    url = new URL(apiBaseUrl)
  } catch {
    throw new Error(`VITE_API_BASE_URL must be an absolute URL, got "${apiBaseUrl}".`)
  }
  if (url.protocol !== 'https:' && url.protocol !== 'http:')
    throw new Error(`VITE_API_BASE_URL must use https (got ${url.protocol}).`)
  if (url.protocol === 'http:' && !LOCAL_HOSTS.has(url.hostname))
    throw new Error('VITE_API_BASE_URL must use https outside localhost.')
  const secure = url.protocol === 'https:'
  return {
    http: url.origin,
    ws: `${secure ? 'wss' : 'ws'}://${url.host}`,
    secure,
  }
}

/** Chuỗi Content-Security-Policy cho SPA. */
export function buildCsp(options: PagesHeadersOptions): string {
  const api = apiOrigins(options.apiBaseUrl)
  const formAction = options.formActionOrigins ?? [VNPAY_SANDBOX_ORIGIN]
  const google = options.googleSignIn === true
  const directives: [string, string[]][] = [
    ['default-src', ["'self'"]],
    // theme-init.js là tệp tĩnh (không inline) nên không cần 'unsafe-inline' cho script.
    ['script-src', ["'self'", ...(google ? [GOOGLE_GSI_SCRIPT] : [])]],
    // Radix (react-remove-scroll) và sonner chèn thẻ <style> lúc chạy ⇒ cần 'unsafe-inline' cho style.
    ['style-src', ["'self'", "'unsafe-inline'", ...(google ? [GOOGLE_GSI_PATH + 'style'] : [])]],
    // Ảnh bìa/ảnh trong bài blog do admin nhập: URL https bất kỳ (web chỉ render src https, kèm
    // referrerpolicy=no-referrer). Ảnh không chạy được script; http/khác vẫn bị chặn.
    ['img-src', ["'self'", 'data:', 'blob:', api.http, 'https:']],
    ['font-src', ["'self'", 'data:']],
    // fetch/SSE tới API + WebSocket của SignalR.
    ['connect-src', ["'self'", api.http, api.ws, ...(google ? [GOOGLE_GSI_PATH] : [])]],
    ['media-src', ["'self'", 'blob:']],
    // PDF bằng chứng (blob:) ở trang duyệt gia sư + video giới thiệu.
    [
      'frame-src',
      ["'self'", 'blob:', ...VIDEO_EMBED_ORIGINS, ...(google ? [GOOGLE_GSI_PATH] : [])],
    ],
    ['worker-src', ["'self'", 'blob:']],
    ['manifest-src', ["'self'"]],
    ['object-src', ["'none'"]],
    ['base-uri', ["'self'"]],
    ['form-action', ["'self'", api.http, ...formAction]],
    ['frame-ancestors', ["'none'"]],
  ]
  const parts = directives.map(([name, values]) => `${name} ${[...new Set(values)].join(' ')}`)
  if (api.secure) parts.push('upgrade-insecure-requests')
  return parts.join('; ')
}

/** Nội dung tệp `_headers`. */
export function buildPagesHeaders(options: PagesHeadersOptions): string {
  const api = apiOrigins(options.apiBaseUrl)
  const global: [string, string][] = [
    ['Content-Security-Policy', buildCsp(options)],
    ['X-Content-Type-Options', 'nosniff'],
    ['Referrer-Policy', 'strict-origin-when-cross-origin'],
    // Phòng học cần camera/micro/chia sẻ màn hình của chính trang; còn lại tắt.
    [
      'Permissions-Policy',
      'camera=(self), microphone=(self), display-capture=(self), fullscreen=(self), geolocation=(), payment=(), usb=()',
    ],
    ['X-Frame-Options', 'DENY'],
    // Nút Google mở cửa sổ đăng nhập (popup) nên cần allow-popups; khi tắt Google giữ same-origin.
    [
      'Cross-Origin-Opener-Policy',
      options.googleSignIn ? 'same-origin-allow-popups' : 'same-origin',
    ],
  ]
  if (api.secure) global.push(['Strict-Transport-Security', 'max-age=31536000; includeSubDomains'])

  const lines = [
    '# Sinh tự động lúc build (web/build/pagesHeaders.ts) - không sửa tay.',
    `# API: ${api.http}`,
    '/*',
    ...global.map(([k, v]) => `  ${k}: ${v}`),
    '',
    '# Tệp build có hash trong tên ⇒ cache lâu.',
    '/assets/*',
    '  Cache-Control: public, max-age=31536000, immutable',
    '',
  ]
  const tooLong = lines.find((l) => l.length > PAGES_LINE_LIMIT)
  if (tooLong)
    throw new Error(`_headers line exceeds ${PAGES_LINE_LIMIT} chars: ${tooLong.slice(0, 60)}…`)
  return lines.join('\n')
}

/**
 * `VITE_API_BASE_URL` có `{host}` (stack demo LAN, Đợt 16: API cùng máy với trang đang mở) là bản build chạy bằng
 * nginx trong Docker, không lên Cloudflare Pages ⇒ không sinh `_headers` (Đợt 17: trước đây kiểm tra https làm hỏng
 * build image web của `demo-local.sh`).
 */
export function isLanHostTemplate(apiBaseUrl: string): boolean {
  return apiBaseUrl.includes('{host}')
}
