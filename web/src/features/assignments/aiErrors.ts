import { getErrorMessage, isApiError } from '@/api/problem'
import { strings } from '@/lib/i18n/vi'

const t = strings.assignments.ai

export type AiFailure = { kind: 'offline' | 'quota' | 'error'; message: string }

/** Lỗi AI ⇒ câu thân thiện. AI ngoại tuyến/hết lượt không phải "lỗi hỏng": hiện dải cảnh báo nhẹ. */
export function aiFailure(error: unknown): AiFailure {
  if (isApiError(error)) {
    if (error.code === 'ai.disabled') return { kind: 'offline', message: t.disabledBody }
    if (error.code === 'ai.unavailable' || (error.status === 503 && !error.code))
      return { kind: 'offline', message: t.offlineBody }
    if (error.code === 'ai.quota_exceeded') return { kind: 'quota', message: t.quotaBody }
    if (error.code === 'ai.invalid_output') return { kind: 'error', message: t.invalidOutput }
  }
  return { kind: 'error', message: getErrorMessage(error) }
}
