import { DownloadSimpleIcon, FileTextIcon, ImageBrokenIcon } from '@phosphor-icons/react'
import { useState } from 'react'

import { Button } from '@/components/ui/button'
import { Dialog, DialogContent, DialogDescription, DialogTitle } from '@/components/ui/dialog'
import { Skeleton } from '@/components/ui/skeleton'
import { formatBytes, truncateMiddle } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { downloadAttachment as download, useAttachmentUrl } from '../attachments'
import type { ChatAttachment } from '../queries'

const t = strings.chat

function ImageAttachment({
  conversationId,
  attachment,
}: {
  conversationId: string
  attachment: ChatAttachment
}) {
  const state = useAttachmentUrl(conversationId, attachment.id)
  const url = state && 'url' in state ? state.url : null
  const [open, setOpen] = useState(false)

  if (state && 'error' in state)
    return (
      <span className="flex items-center gap-2 text-sm text-muted-foreground">
        <ImageBrokenIcon size={20} aria-hidden="true" />
        {t.imageError}
      </span>
    )
  if (!url)
    return (
      <Skeleton className="h-40 w-60 max-w-full rounded-control">
        <span className="sr-only">{t.imageLoading}</span>
      </Skeleton>
    )
  return (
    <>
      <button
        type="button"
        onClick={() => setOpen(true)}
        aria-label={format(t.openImage, { name: attachment.fileName })}
        className="block overflow-hidden rounded-control focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
      >
        <img
          src={url}
          alt=""
          className="max-h-60 min-h-16 w-auto max-w-[240px] min-w-16 bg-muted object-cover"
        />
      </button>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="max-w-[min(960px,calc(100vw-2rem))] gap-3">
          <DialogTitle className="truncate pr-8 font-sans text-base font-semibold tracking-normal">
            {attachment.fileName}
          </DialogTitle>
          <DialogDescription className="sr-only">{t.attachmentLabel}</DialogDescription>
          <img
            src={url}
            alt={attachment.fileName}
            className="max-h-[75dvh] w-full rounded-control object-contain"
          />
          <Button
            variant="secondary"
            className="self-end"
            onClick={() => download(conversationId, attachment)}
          >
            <DownloadSimpleIcon aria-hidden="true" />
            {t.download}
          </Button>
        </DialogContent>
      </Dialog>
    </>
  )
}

/**
 * Đính kèm trong bong bóng (thiết kế §4.14): ảnh ⇒ thumbnail ≤ 240px bấm mở Dialog; tệp ⇒ icon +
 * tên (cắt giữa) + dung lượng + (Tải về). Tên tệp là dữ liệu người dùng, render dạng chữ.
 */
export function AttachmentPreview({
  conversationId,
  attachment,
}: {
  conversationId: string
  attachment: ChatAttachment
}) {
  if (attachment.isImage)
    return <ImageAttachment conversationId={conversationId} attachment={attachment} />
  return (
    <div className="flex items-center gap-3 rounded-control border border-border bg-background/60 py-2 pr-1 pl-3">
      <FileTextIcon size={24} aria-hidden="true" className="shrink-0 text-primary" />
      <div className="min-w-0 flex-1">
        <p className="text-sm font-medium break-all text-foreground" title={attachment.fileName}>
          {truncateMiddle(attachment.fileName)}
        </p>
        <p className="text-xs text-muted-foreground tabular-nums">
          {formatBytes(Number(attachment.sizeBytes))}
        </p>
      </div>
      <Button
        variant="ghost"
        size="icon"
        aria-label={format(t.downloadFile, { name: attachment.fileName })}
        onClick={() => download(conversationId, attachment)}
      >
        <DownloadSimpleIcon aria-hidden="true" />
      </Button>
    </div>
  )
}
