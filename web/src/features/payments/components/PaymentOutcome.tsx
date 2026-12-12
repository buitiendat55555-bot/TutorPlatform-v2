import { CheckCircleIcon, CopyIcon, XCircleIcon, ClockCountdownIcon } from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { toast } from 'sonner'

import { copyText } from '@/lib/browser'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

const t = strings.booking.result

const icons = {
  success: (
    <CheckCircleIcon size={40} weight="regular" aria-hidden="true" className="text-success" />
  ),
  failed: <XCircleIcon size={40} aria-hidden="true" className="text-danger" />,
  waiting: <ClockCountdownIcon size={40} aria-hidden="true" className="text-warning" />,
} as const

const bars = { success: 'bg-success', failed: 'bg-danger', waiting: 'bg-warning' } as const

/**
 * Khối kết quả (thiết kế §4.6): căn trái, cột hẹp, không confetti. Biểu tượng + tiêu đề đậm `font-display` +
 * mô tả + mã giao dịch (có nút sao chép) + hành động.
 */
export function PaymentOutcome({
  tone,
  title,
  body,
  txnRef,
  actions,
  className,
}: {
  tone: keyof typeof icons
  title: string
  body: ReactNode
  txnRef?: string
  actions: ReactNode
  className?: string
}) {
  return (
    <section
      aria-labelledby="outcome-title"
      className={cn(
        'flex max-w-xl flex-col gap-5 overflow-hidden rounded-card border border-border bg-surface p-5 pt-0 sm:p-8 sm:pt-0',
        className,
      )}
    >
      {/* Biên lai: vạch màu theo kết quả, cùng họ với thẻ số dư ví và tóm tắt đặt lịch */}
      <div aria-hidden="true" className={cn('-mx-5 mb-2 h-1 sm:-mx-8 sm:mb-3', bars[tone])} />
      {icons[tone]}
      <div>
        <h1 id="outcome-title" className="text-2xl font-extrabold text-foreground md:text-3xl">
          {title}
        </h1>
        <p className="mt-3 text-foreground">{body}</p>
      </div>
      {txnRef && (
        <div className="flex flex-wrap items-center gap-3 border-t border-dashed border-border pt-4 text-sm">
          <span className="text-muted-foreground">{t.txnRef}</span>
          {/* Mã + nút chép đi cùng một dòng: ở 390px nút không bị rơi xuống dòng riêng. */}
          <span className="flex min-w-0 items-center gap-1">
            <code className="min-w-0 rounded-control bg-muted px-2 py-1 font-mono break-all text-foreground">
              {txnRef}
            </code>
            <button
              type="button"
              aria-label={t.copy}
              title={t.copy}
              onClick={async () => {
                if (await copyText(txnRef)) toast.success(t.copied)
              }}
              className="inline-flex size-11 shrink-0 items-center justify-center rounded-control text-muted-foreground transition-colors hover:bg-accent hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:size-9"
            >
              <CopyIcon size={18} aria-hidden="true" />
            </button>
          </span>
        </div>
      )}
      <div className="flex flex-col gap-3 sm:flex-row">{actions}</div>
    </section>
  )
}
