import { getErrorMessage, isApiError } from '@/api/problem'
import { strings } from '@/lib/i18n/vi'

import { HubNotConnectedError } from './hubManager'

/**
 * Lỗi phương thức hub: `HubException` mà `message` chỉ chứa mã (`"... HubException: chat.rate_limited"`).
 * Trả mã lỗi (vd. `chat.rate_limited`, `validation_failed`) hoặc `undefined`.
 */
export function hubErrorCode(error: unknown): string | undefined {
  if (!(error instanceof Error)) return undefined
  const match = /HubException:\s*([A-Za-z0-9_.]+)/.exec(error.message)
  return match?.[1]
}

/** Câu tiếng Việt cho lỗi realtime (hub hoặc REST dự phòng). */
export function getRealtimeErrorMessage(error: unknown): string {
  const e = strings.errors
  if (isApiError(error)) return getErrorMessage(error)
  if (error instanceof HubNotConnectedError) return e.realtime.notConnected
  const code = hubErrorCode(error)
  if (code) return e.codes[code] ?? e.realtime.codes[code] ?? e.generic
  // Lời gọi bị huỷ vì kết nối đóng giữa chừng.
  if (
    error instanceof Error &&
    /connection (being )?closed|connection was stopped/i.test(error.message)
  )
    return e.realtime.interrupted
  return e.generic
}
