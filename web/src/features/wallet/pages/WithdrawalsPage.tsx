import { ArrowLeftIcon, BankIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { DateTime } from '@/components/DateTime'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { InlineAlert } from '@/components/InlineAlert'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { StatusBadge } from '@/components/StatusBadge'
import {
  AlertDialog,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatVnd, toMoney } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { BalanceCard, BalanceSkeleton } from '../components/BalanceCard'
import { WithdrawDialog } from '../components/WithdrawDialog'
import { useCancelWithdrawal, useMyWithdrawals, useWallet, type Withdrawal } from '../queries'
import { MIN_WITHDRAWAL } from '../schemas'
import { WITHDRAWAL_TONE } from '../status'

const t = strings.wallet.withdrawals

function ListSkeleton() {
  return (
    <div role="status" aria-live="polite" className="rounded-card border border-border bg-surface">
      <span className="sr-only">{t.loading}</span>
      {[0, 1, 2].map((i) => (
        <div
          key={i}
          className="flex justify-between gap-4 border-b border-border p-4 last:border-0"
        >
          <div className="flex flex-col gap-2">
            <Skeleton className="h-5 w-40" />
            <Skeleton className="h-4 w-64 max-w-full" />
          </div>
          <Skeleton className="h-6 w-24" />
        </div>
      ))}
    </div>
  )
}

function WithdrawalRow({ w, onCancel }: { w: Withdrawal; onCancel: (w: Withdrawal) => void }) {
  return (
    <li className="flex flex-col gap-3 border-b border-border p-4 last:border-b-0 sm:flex-row sm:items-start sm:justify-between sm:px-5">
      <div className="min-w-0">
        <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
          <Money value={w.amount} className="font-serif text-lg font-semibold text-foreground" />
          <StatusBadge tone={WITHDRAWAL_TONE[w.status]}>{t.status[w.status]}</StatusBadge>
        </div>
        <p className="mt-1 text-sm break-words text-muted-foreground">
          {format(t.toAccount, {
            bank: w.bankName,
            account: w.maskedBankAccount,
            holder: w.accountHolder,
          })}
        </p>
        <p className="mt-0.5 text-sm text-muted-foreground tabular-nums">
          {t.createdAt} <DateTime value={w.createdAt} />
          {w.processedAt && (
            <>
              {' · '}
              {t.processedAt} <DateTime value={w.processedAt} />
            </>
          )}
        </p>
        {w.payoutReference && (
          <p className="mt-0.5 text-sm text-muted-foreground">
            {format(t.reference, { ref: w.payoutReference })}
          </p>
        )}
        {w.rejectionReason && (
          <p className="mt-1 text-sm whitespace-pre-wrap text-foreground">
            {format(t.rejectedReason, { reason: w.rejectionReason })}
          </p>
        )}
      </div>
      {w.status === 'Requested' && (
        <Button
          size="sm"
          variant="secondary"
          className="self-start"
          onClick={() => onCancel(w)}
          aria-label={format(t.cancelLabel, { amount: formatVnd(w.amount) })}
        >
          {t.cancel}
        </Button>
      )}
    </li>
  )
}

/**
 * Rút tiền `/vi/rut-tien` (gia sư): thẻ số dư + nút yêu cầu rút, danh sách yêu cầu (số tài khoản
 * đã che), huỷ yêu cầu đang chờ qua AlertDialog. Mỗi người chỉ một yêu cầu chờ cùng lúc.
 */
export function WithdrawalsPage() {
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number.parseInt(params.get('trang') ?? '1', 10) || 1)
  const wallet = useWallet()
  const list = useMyWithdrawals(page)
  const cancel = useCancelWithdrawal()
  const [open, setOpen] = useState(false)
  const [cancelling, setCancelling] = useState<Withdrawal | null>(null)

  const available = wallet.data ? toMoney(wallet.data.available) : 0
  const hasPending = list.data?.items.some((w) => w.status === 'Requested') ?? false
  const tooLow = wallet.isSuccess && available < MIN_WITHDRAWAL
  const canRequest = wallet.isSuccess && list.isSuccess && !hasPending && !tooLow

  const closeCancel = (o: boolean) => {
    if (!o) {
      setCancelling(null)
      cancel.reset()
    }
  }
  const confirmCancel = () => {
    if (!cancelling) return
    cancel.mutate(cancelling.id, {
      onSuccess: () => {
        toast.success(t.cancelled)
        closeCancel(false)
      },
    })
  }

  let history
  if (list.isPending) history = <ListSkeleton />
  else if (list.isError)
    history = <ErrorState error={list.error} title={t.errorTitle} onRetry={() => list.refetch()} />
  else if (list.data.items.length === 0)
    history = <EmptyState title={t.emptyTitle} description={t.emptyBody} />
  else
    history = (
      <div className={cn('flex flex-col gap-4', list.isPlaceholderData && 'opacity-60')}>
        <ul aria-label={t.listLabel} className="rounded-card border border-border bg-surface">
          {list.data.items.map((w) => (
            <WithdrawalRow key={w.id} w={w} onCancel={setCancelling} />
          ))}
        </ul>
        <Pagination
          page={Number(list.data.page)}
          pageSize={Number(list.data.pageSize)}
          totalCount={Number(list.data.totalCount)}
          onPageChange={(p) => setParams(p > 1 ? { trang: String(p) } : {})}
        />
      </div>
    )

  const request = (
    <Button onClick={() => setOpen(true)} disabled={!canRequest}>
      <BankIcon aria-hidden="true" />
      {t.request}
    </Button>
  )

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        eyebrow={
          <Link
            to="/vi"
            className="inline-flex min-h-11 items-center gap-1.5 rounded-control hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-0"
          >
            <ArrowLeftIcon size={16} aria-hidden="true" />
            {t.back}
          </Link>
        }
        title={t.title}
        description={t.description}
      />
      {wallet.isPending ? (
        <BalanceSkeleton />
      ) : wallet.isError ? (
        <ErrorState
          error={wallet.error}
          title={strings.wallet.balance.errorTitle}
          onRetry={() => wallet.refetch()}
        />
      ) : (
        <BalanceCard wallet={wallet.data} action={request} />
      )}
      {hasPending && (
        <p
          role="status"
          className="rounded-card border border-warning/60 bg-surface p-4 text-sm text-foreground"
        >
          {t.pendingNote}
        </p>
      )}
      {!hasPending && tooLow && (
        <p role="status" className="text-sm text-muted-foreground">
          {format(t.nothingToWithdraw, { min: formatVnd(MIN_WITHDRAWAL) })}
        </p>
      )}
      <section aria-labelledby="wd-title" className="flex flex-col gap-4">
        <h2 id="wd-title" className="text-xl font-semibold text-foreground">
          {t.listTitle}
        </h2>
        {history}
      </section>

      <WithdrawDialog available={available} open={open} onOpenChange={setOpen} />

      <AlertDialog open={cancelling !== null} onOpenChange={closeCancel}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.cancelTitle}</AlertDialogTitle>
            <AlertDialogDescription>
              {cancelling && format(t.cancelBody, { amount: formatVnd(cancelling.amount) })}
            </AlertDialogDescription>
          </AlertDialogHeader>
          {cancel.isError && <InlineAlert>{getErrorMessage(cancel.error)}</InlineAlert>}
          <AlertDialogFooter>
            <AlertDialogCancel>{t.keep}</AlertDialogCancel>
            <Button variant="danger" onClick={confirmCancel} disabled={cancel.isPending}>
              {cancel.isPending ? t.cancelling : t.cancel}
            </Button>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
