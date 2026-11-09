import type { StatusTone } from '@/components/StatusBadge'
import { strings } from '@/lib/i18n/vi'

import type { AiStatus, LearningDocument } from './api'

/** Hạn mức chat hôm nay (hết lượt hoặc hết token đầu ra ⇒ khoá ô nhập). */
export function quotaState(status: AiStatus | undefined) {
  if (!status) return { exhausted: false, low: false, remaining: 0, limit: 0, resetsAt: '' }
  const remaining = Number(status.quota.chatRemaining)
  const limit = Number(status.quota.chatLimit)
  const tokens = Number(status.quota.outputTokensRemaining)
  return {
    remaining,
    limit,
    exhausted: remaining <= 0 || tokens <= 0,
    low: limit > 0 && remaining <= limit * 0.1,
    resetsAt: status.quota.resetsAt,
  }
}

export const DOCUMENT_TONE: Record<LearningDocument['status'], StatusTone> = {
  Pending: 'warning',
  Processing: 'warning',
  Ready: 'success',
  Failed: 'danger',
}

/** Câu dễ hiểu cho tài liệu lỗi theo `errorCode` (hợp đồng §6). */
export function failedReason(doc: LearningDocument): string {
  const t = strings.ai.documents
  return (doc.errorCode && t.failedReasons[doc.errorCode]) || t.failedFallback
}
