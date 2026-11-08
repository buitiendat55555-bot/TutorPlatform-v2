import { useEffect, useState } from 'react'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { strings } from '@/lib/i18n/vi'

import { fetchAttachmentBlob, type ChatAttachment } from './queries'

const t = strings.chat

/** Giới hạn của backend (`POST /api/conversations/{id}/attachments`); server vẫn là nguồn sự thật. */
export const MAX_ATTACHMENT_BYTES = 10 * 1024 * 1024
export const MAX_MESSAGE_LENGTH = 4000
export const ATTACHMENT_ACCEPT = '.jpg,.jpeg,.png,.webp,.gif,.pdf,.docx,.xlsx,.pptx,.txt'
const ALLOWED_EXT = new Set(ATTACHMENT_ACCEPT.split(',').map((e) => e.slice(1)))

export function validateAttachment(file: File): string | null {
  const ext = file.name.split('.').pop()?.toLowerCase() ?? ''
  if (!ALLOWED_EXT.has(ext)) return t.fileType
  if (file.size > MAX_ATTACHMENT_BYTES) return t.fileTooLarge
  return null
}

type BlobUrlState = { url: string } | { error: unknown } | null

/**
 * Tải đính kèm qua API có token thành blob rồi tạo object URL (W13); thu hồi khi gỡ/đổi tệp.
 * Không đặt token lên URL.
 */
export function useAttachmentUrl(conversationId: string, attachmentId: string): BlobUrlState {
  const [state, setState] = useState<BlobUrlState>(null)
  useEffect(() => {
    let url: string | null = null
    let alive = true
    fetchAttachmentBlob(conversationId, attachmentId).then(
      (blob) => {
        if (!alive) return
        url = URL.createObjectURL(blob)
        setState({ url })
      },
      (error: unknown) => alive && setState({ error }),
    )
    return () => {
      alive = false
      if (url) URL.revokeObjectURL(url)
      setState(null)
    }
  }, [conversationId, attachmentId])
  return state
}

/** Tải tệp bằng blob có token rồi bấm link `download` tạm. */
export async function downloadAttachment(conversationId: string, attachment: ChatAttachment) {
  try {
    const blob = await fetchAttachmentBlob(conversationId, attachment.id)
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = attachment.fileName
    a.rel = 'noopener'
    document.body.append(a)
    a.click()
    a.remove()
    setTimeout(() => URL.revokeObjectURL(url), 1000)
  } catch (error) {
    toast.error(getErrorMessage(error))
  }
}
