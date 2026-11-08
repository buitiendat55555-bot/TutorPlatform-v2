import { CheckIcon, WarningCircleIcon } from '@phosphor-icons/react'

import { formatTime } from '@/lib/format'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { linkify } from '../linkify'
import type { ChatAttachment } from '../queries'

import { AttachmentPreview } from './AttachmentPreview'

const t = strings.chat

export interface BubbleMessage {
  key: string
  mine: boolean
  content: string | null
  attachment: ChatAttachment | null
  /** Tệp đang tải lên (tin chờ gửi chưa có đính kèm của server). */
  pendingFileName?: string
  sentAt: string
  status: 'sent' | 'sending' | 'uploading' | 'failed'
  error?: string
}

/** Văn bản thuần + link http(s) (W13): không bao giờ chèn HTML. */
function MessageText({ text }: { text: string }) {
  return (
    <p className="text-[15px] leading-relaxed break-words whitespace-pre-wrap">
      {linkify(text).map((seg, i) =>
        seg.type === 'link' ? (
          <a
            key={i}
            href={seg.href}
            target="_blank"
            rel="noopener noreferrer nofollow"
            className="font-medium break-all text-primary underline underline-offset-2"
          >
            {seg.text}
          </a>
        ) : (
          <span key={i}>{seg.text}</span>
        ),
      )}
    </p>
  )
}

interface MessageBubbleProps {
  message: BubbleMessage
  conversationId: string
  /** Tin cuối của một nhóm liên tiếp (cùng người, trong 5 phút) ⇒ hiện giờ. */
  showTime: boolean
  seen?: boolean
  onRetry?: () => void
}

/**
 * Bong bóng tin (thiết kế §4.14): của mình nền `primary-soft` căn phải, đối phương nền `surface`
 * viền `border` căn trái; góc phía người gửi 4px; rộng tối đa 68%. Đang gửi mờ 60%; lỗi chữ `danger`.
 */
export function MessageBubble({
  message: m,
  conversationId,
  showTime,
  seen,
  onRetry,
}: MessageBubbleProps) {
  const pending = m.status === 'sending' || m.status === 'uploading'
  return (
    <div className={cn('flex flex-col gap-1', m.mine ? 'items-end' : 'items-start')}>
      <div
        className={cn(
          'flex max-w-[85%] flex-col gap-2 rounded-card px-3.5 py-2.5 text-foreground sm:max-w-[68%]',
          m.mine
            ? 'rounded-br-[4px] bg-primary-soft'
            : 'rounded-bl-[4px] border border-border bg-surface',
          pending && 'opacity-60',
        )}
      >
        {m.attachment && (
          <AttachmentPreview conversationId={conversationId} attachment={m.attachment} />
        )}
        {!m.attachment && m.pendingFileName && (
          <p className="text-sm text-muted-foreground">
            {format(t.previewFile, { name: m.pendingFileName })}
          </p>
        )}
        {m.content && <MessageText text={m.content} />}
      </div>
      {m.status === 'failed' ? (
        <p role="alert" className="flex items-center gap-1.5 text-xs text-danger">
          <WarningCircleIcon size={14} aria-hidden="true" />
          {m.error ?? t.failed}
          {onRetry && (
            <>
              <span aria-hidden="true">·</span>
              <button
                type="button"
                onClick={onRetry}
                className="font-semibold underline underline-offset-2 focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
              >
                {t.retry}
              </button>
            </>
          )}
        </p>
      ) : pending ? (
        <p className="text-xs text-muted-foreground">
          {m.status === 'uploading' ? t.uploading : t.sending}
        </p>
      ) : (
        (showTime || seen) && (
          <p className="flex items-center gap-1.5 text-xs text-muted-foreground tabular-nums">
            {showTime && (
              <time
                dateTime={m.sentAt}
                aria-label={format(t.sentAt, { time: formatTime(m.sentAt) })}
              >
                {formatTime(m.sentAt)}
              </time>
            )}
            {seen && (
              <span className="flex items-center gap-0.5 text-primary">
                <CheckIcon size={12} weight="bold" aria-hidden="true" />
                {t.seen}
              </span>
            )}
          </p>
        )
      )}
    </div>
  )
}
