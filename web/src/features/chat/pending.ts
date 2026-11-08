import type { Message } from './queries'

/** Tin đang chờ gửi trong một hội thoại (chưa có bản server). */
export interface Pending {
  clientMessageId: string
  type: 'Text' | 'Image' | 'File'
  content: string | null
  file: File | null
  attachmentId: string | null
  sentAt: string
  status: 'sending' | 'uploading' | 'failed'
  error?: string
}

/** Cửa sổ ghép tin "Chưa gửi được" với bản server cùng nội dung (xem `visiblePendingOf`). */
export const ORPHAN_MATCH_WINDOW_MS = 60_000

/**
 * Tin chờ còn hiển thị. Bỏ tin đã có bản server theo `clientMessageId`; ngoài ra tin văn bản
 * "Chưa gửi được" mà lịch sử đã có tin **của mình**, cùng nội dung, gửi trong ±60 s (và chưa ghép
 * với tin chờ khác) cũng bị ẩn: lời gọi hub có thể lỗi (rớt kết nối) sau khi server đã lưu, còn
 * lịch sử tải lại qua REST không mang `clientMessageId` ⇒ tránh hiện trùng và bấm "Thử lại" gửi đôi.
 */
export function visiblePendingOf<
  P extends Pick<Pending, 'clientMessageId' | 'status' | 'type' | 'content' | 'sentAt'>,
>(
  pending: P[],
  confirmed: Message[],
  confirmedClientIds: ReadonlySet<string | null | undefined>,
  myId: string,
): P[] {
  const claimed = new Set<string>()
  return pending.filter((p) => {
    if (confirmedClientIds.has(p.clientMessageId)) return false
    if (p.status !== 'failed' || p.type !== 'Text' || !p.content) return true
    const at = Date.parse(p.sentAt)
    const match = confirmed.find(
      (m) =>
        !claimed.has(m.id) &&
        !m.clientMessageId &&
        m.senderId === myId &&
        m.type === 'Text' &&
        m.content === p.content &&
        Math.abs(Date.parse(m.sentAt) - at) <= ORPHAN_MATCH_WINDOW_MS,
    )
    if (!match) return true
    claimed.add(match.id)
    return false
  })
}
