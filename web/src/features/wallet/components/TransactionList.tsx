import { Link } from 'react-router'

import { DateTime } from '@/components/DateTime'
import { Money } from '@/components/Money'
import { StatusBadge, type StatusTone } from '@/components/StatusBadge'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { toMoney } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import type { JournalType, WalletTransaction } from '../queries'

const t = strings.wallet

const JOURNAL_TONE: Record<JournalType, StatusTone> = {
  Deposit: 'warning',
  WalletPayment: 'warning',
  DepositToWallet: 'primary',
  Release: 'success',
  Refund: 'primary',
  WithdrawalRequest: 'warning',
  WithdrawalPaid: 'success',
  WithdrawalReturned: 'muted',
}

/** Nhãn trạng thái "Đang giữ / Đã giải ngân / Hoàn tiền…" theo `journalType`. */
function journalLabel(type: JournalType): string {
  return t.journal[type]
}

export function TransactionSkeleton() {
  return (
    <div role="status" aria-live="polite" className="rounded-card border border-border bg-surface">
      <span className="sr-only">{t.transactions.loading}</span>
      {[0, 1, 2, 3, 4].map((i) => (
        <div
          key={i}
          className="flex items-center gap-4 border-b border-border px-5 py-4 last:border-b-0"
        >
          <Skeleton className="h-4 w-12" />
          <Skeleton className="h-4 flex-1" />
          <Skeleton className="h-6 w-24" />
          <Skeleton className="h-4 w-24" />
        </div>
      ))}
    </div>
  )
}

const grid = 'md:grid md:grid-cols-[88px_minmax(0,1fr)_140px_136px_136px] md:items-center md:gap-4'

/**
 * Lịch sử giao dịch (thiết kế §4.8): ≥ 768px dạng bảng 5 cột (tiền căn phải `tabular-nums`),
 * < 768px mỗi dòng là thẻ 2–3 dòng. Số dương màu `success`, số âm màu chữ thường.
 */
export function TransactionList({ items }: { items: WalletTransaction[] }) {
  const c = t.transactions.columns
  return (
    <div className="rounded-card border border-border bg-surface">
      <div
        aria-hidden="true"
        className={cn(
          grid,
          'hidden border-b border-border px-5 py-3 text-xs font-medium tracking-wide text-muted-foreground uppercase',
        )}
      >
        <span>{c.date}</span>
        <span>{c.description}</span>
        <span>{c.status}</span>
        <span className="text-right">{c.amount}</span>
        <span className="text-right">{c.balance}</span>
      </div>
      <ul>
        {items.map((tx) => {
          const amount = toMoney(tx.amount)
          return (
            <li
              key={tx.id}
              className={cn(
                grid,
                'flex flex-col gap-2 border-b border-border px-4 py-4 transition-colors duration-150 ease-standard last:border-b-0 hover:bg-background/60 sm:px-5 md:hover:bg-muted/40',
              )}
            >
              {/* < 768px: dòng 1 ngày + trạng thái; dòng 2 nội dung + số tiền; dòng 3 số dư sau */}
              <div className="flex items-center justify-between gap-3 md:contents">
                <DateTime
                  value={tx.createdAt}
                  format="date"
                  className="text-sm text-muted-foreground tabular-nums md:col-start-1"
                />
                <StatusBadge tone={JOURNAL_TONE[tx.journalType]} className="md:col-start-3">
                  {journalLabel(tx.journalType)}
                </StatusBadge>
              </div>
              <div className="flex items-start justify-between gap-3 md:contents">
                <div className="min-w-0 md:col-start-2">
                  <p className="text-foreground">{tx.description}</p>
                  <p className="mt-0.5 text-xs text-muted-foreground">
                    {t.accounts[tx.account]}
                    {tx.bookingId && (
                      <>
                        {' · '}
                        <Link
                          to={`/bookings/${tx.bookingId}`}
                          className="text-primary underline-offset-4 hover:underline focus-visible:rounded-control focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
                        >
                          {t.transactions.viewBooking}
                        </Link>
                      </>
                    )}
                  </p>
                </div>
                <Money
                  value={amount}
                  signed
                  className={cn(
                    'shrink-0 font-semibold md:col-start-4 md:text-right',
                    amount > 0 ? 'text-success' : 'text-foreground',
                  )}
                />
              </div>
              <span className="text-xs text-muted-foreground tabular-nums md:col-start-5 md:text-right md:text-sm">
                <span className="md:hidden">{t.transactions.balanceAfter} </span>
                <Money value={tx.balanceAfter} />
              </span>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
