import { WarningIcon } from '@phosphor-icons/react'

import { Button } from '@/components/ui/button'
import { strings } from '@/lib/i18n/vi'
import { hubManager, type HubStatus } from '@/lib/realtime'

/**
 * Dải trạng thái hub chat (thiết kế §4.14): mảnh, `warning`, trên ô nhập. Đang nối lại ⇒ vẫn gửi
 * qua REST được; hết lượt thử hoặc vượt trần kết nối ⇒ nút "Kết nối lại".
 */
export function ConnectionBanner({ status }: { status: HubStatus }) {
  const t = strings.chat
  if (status !== 'reconnecting' && status !== 'disconnected' && status !== 'limited') return null
  const text =
    status === 'reconnecting'
      ? t.reconnecting
      : status === 'limited'
        ? strings.errors.realtime.tooManyConnections
        : t.disconnected
  return (
    <div
      role="status"
      className="flex items-center gap-2 border-t border-warning/40 bg-warning/10 px-4 py-1.5 text-sm text-foreground"
    >
      <WarningIcon size={16} aria-hidden="true" className="shrink-0 text-warning" />
      <span className="flex-1">{text}</span>
      {status !== 'reconnecting' && (
        <Button
          variant="link"
          size="sm"
          className="h-auto"
          onClick={() => hubManager.retry('chat')}
        >
          {t.reconnect}
        </Button>
      )}
    </div>
  )
}
