import { BankIcon } from '@phosphor-icons/react'
import { Link, useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { Button } from '@/components/ui/button'
import { useAuthState } from '@/features/auth'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { BalanceCard, BalanceSkeleton } from '../components/BalanceCard'
import { TransactionList, TransactionSkeleton } from '../components/TransactionList'
import { useWallet, useWalletTransactions } from '../queries'

const t = strings.wallet

/** Ví `/vi` (thiết kế §4.8): thẻ số dư + lịch sử giao dịch phân trang (`?trang=`). */
export function WalletPage() {
  const { activeRole } = useAuthState()
  const [params, setParams] = useSearchParams()
  const page = Math.max(1, Number.parseInt(params.get('trang') ?? '1', 10) || 1)
  const wallet = useWallet()
  const txs = useWalletTransactions(page)
  const isTutor = activeRole === 'Tutor'

  const withdraw = isTutor ? (
    <Button asChild>
      <Link to="/vi/rut-tien">
        <BankIcon aria-hidden="true" />
        {t.balance.withdraw}
      </Link>
    </Button>
  ) : undefined

  let history
  if (txs.isPending) history = <TransactionSkeleton />
  else if (txs.isError)
    history = (
      <ErrorState
        error={txs.error}
        title={t.transactions.errorTitle}
        onRetry={() => txs.refetch()}
      />
    )
  else if (txs.data.items.length === 0)
    history = (
      <EmptyState
        title={t.transactions.emptyTitle}
        description={t.transactions.emptyBody}
        action={
          isTutor ? undefined : (
            <Button asChild variant="secondary">
              <Link to="/tim-gia-su">{t.transactions.emptyAction}</Link>
            </Button>
          )
        }
      />
    )
  else
    history = (
      <div className={cn('flex flex-col gap-4', txs.isPlaceholderData && 'opacity-60')}>
        <TransactionList items={txs.data.items} />
        <Pagination
          page={Number(txs.data.page)}
          pageSize={Number(txs.data.pageSize)}
          totalCount={Number(txs.data.totalCount)}
          onPageChange={(p) => setParams(p > 1 ? { trang: String(p) } : {})}
        />
      </div>
    )

  return (
    <div className="flex flex-col gap-8">
      <PageHeader title={t.title} description={t.description} />
      {wallet.isPending ? (
        <BalanceSkeleton />
      ) : wallet.isError ? (
        <ErrorState
          error={wallet.error}
          title={t.balance.errorTitle}
          onRetry={() => wallet.refetch()}
        />
      ) : (
        <BalanceCard wallet={wallet.data} action={withdraw} />
      )}
      <section aria-labelledby="tx-title" className="flex flex-col gap-4">
        <h2 id="tx-title" className="text-xl font-semibold text-foreground">
          {t.transactions.title}
        </h2>
        {history}
      </section>
    </div>
  )
}
