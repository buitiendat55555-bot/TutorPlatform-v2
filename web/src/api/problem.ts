import { strings } from '@/lib/i18n/vi'

/**
 * Lỗi thống nhất cho mọi lời gọi API (W7). Dựng từ ProblemDetails (RFC 9457) của backend:
 * `code` là extension mã lỗi nghiệp vụ (vd. `booking.slot_taken`), `errors` là lỗi theo trường
 * của ValidationProblemDetails. `status = 0` nghĩa là lỗi mạng (không tới được máy chủ).
 */
export class ApiError extends Error {
  readonly status: number
  readonly code: string | undefined
  readonly title: string | undefined
  readonly detail: string | undefined
  readonly errors: Record<string, string[]> | undefined
  readonly traceId: string | undefined
  /** Thời gian chờ server yêu cầu (header `Retry-After`, 429/503/408), mili-giây. */
  readonly retryAfterMs: number | undefined

  constructor(init: {
    status: number
    code?: string
    title?: string
    detail?: string
    errors?: Record<string, string[]>
    traceId?: string
    retryAfterMs?: number
    cause?: unknown
  }) {
    super(init.code ?? init.title ?? `HTTP ${init.status}`, { cause: init.cause })
    this.name = 'ApiError'
    this.status = init.status
    this.code = init.code
    this.title = init.title
    this.detail = init.detail
    this.errors = init.errors
    this.traceId = init.traceId
    this.retryAfterMs = init.retryAfterMs
  }

  get isNetworkError(): boolean {
    return this.status === 0
  }
}

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError
}

const asString = (v: unknown) => (typeof v === 'string' && v.length > 0 ? v : undefined)

function asErrors(v: unknown): Record<string, string[]> | undefined {
  if (!v || typeof v !== 'object' || Array.isArray(v)) return undefined
  const out: Record<string, string[]> = {}
  for (const [key, value] of Object.entries(v)) {
    if (Array.isArray(value)) out[key] = value.filter((x): x is string => typeof x === 'string')
  }
  return Object.keys(out).length > 0 ? out : undefined
}

/** `Retry-After`: số giây hoặc ngày HTTP (RFC 9110 §10.2.3); không hợp lệ ⇒ `undefined`. */
export function parseRetryAfter(value: string | null, now = Date.now()): number | undefined {
  if (!value) return undefined
  const trimmed = value.trim()
  if (/^\d+$/.test(trimmed)) return Number(trimmed) * 1000
  const at = Date.parse(trimmed)
  return Number.isNaN(at) ? undefined : Math.max(0, at - now)
}

/** Đọc body lỗi (ProblemDetails, JSON khác hoặc không phải JSON) thành `ApiError`. */
export async function toApiError(response: Response): Promise<ApiError> {
  let body: unknown
  try {
    const text = await response.text()
    body = text ? JSON.parse(text) : undefined
  } catch {
    body = undefined
  }
  const problem = body && typeof body === 'object' ? (body as Record<string, unknown>) : {}
  return new ApiError({
    status: response.status,
    code: asString(problem.code),
    title: asString(problem.title),
    detail: asString(problem.detail),
    errors: asErrors(problem.errors),
    traceId: asString(problem.traceId),
    retryAfterMs: parseRetryAfter(response.headers.get('Retry-After')),
  })
}

export function networkError(cause: unknown): ApiError {
  return new ApiError({ status: 0, cause })
}

/**
 * Câu tiếng Việt cho người dùng. Ưu tiên bảng mã lỗi; với 4xx chưa có trong bảng dùng `detail`
 * của server (đã là tiếng Việt, không chứa stack); 5xx luôn dùng câu chung.
 */
export function getErrorMessage(error: unknown): string {
  const e = strings.errors
  if (!isApiError(error)) return e.generic
  if (error.isNetworkError) return e.network
  if (error.code && e.codes[error.code]) return e.codes[error.code] as string
  if (error.status >= 500) return e.server
  if (error.status === 429) return e.tooManyRequests
  if (error.detail) return error.detail
  switch (error.status) {
    case 400:
      return e.validation
    case 401:
      return e.unauthorized
    case 403:
      return e.forbidden
    case 404:
      return e.notFound
    default:
      return e.generic
  }
}

/** Đổi khoá lỗi trường của ASP.NET (`Email`, `Slots[0].StartTime`) sang camelCase của form. */
export function toFieldName(key: string): string {
  return key
    .split('.')
    .map((part) => (part ? part.charAt(0).toLowerCase() + part.slice(1) : part))
    .join('.')
}
