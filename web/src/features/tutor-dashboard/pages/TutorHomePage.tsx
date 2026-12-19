import {
  ArrowRightIcon,
  BankIcon,
  CalendarBlankIcon,
  ClockIcon,
  InfoIcon,
  WarningCircleIcon,
} from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { Link } from 'react-router'

import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { StatusBadge, type StatusTone } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuthState } from '@/features/auth'
import { useMyBookings, type BookingSummary } from '@/features/booking/queries'
import { useWallet } from '@/features/wallet/queries'
import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import { useMyTutorProfile, type MyTutorProfile } from '../queries'
import { splitConfirmed } from '../rules'
import { ListSkeleton, TeachingList } from './TutorBookingsPage'

const t = strings.tutor.home
const p = strings.tutor.profile
const sb = strings.student.bookings

const PROFILE_TONE: Record<MyTutorProfile['status'], StatusTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
}

/** Tên gọi trong lời chào: lấy tên (từ cuối) theo cách gọi tiếng Việt. */
function givenName(fullName: string) {
  const parts = fullName.trim().split(/\s+/)
  return parts[parts.length - 1] ?? fullName
}

function Section({
  id,
  title,
  count,
  aside,
  children,
}: {
  id: string
  title: string
  count?: number
  aside?: ReactNode
  children: ReactNode
}) {
  return (
    <section aria-labelledby={id} className="flex flex-col gap-3">
      <div className="flex items-baseline justify-between gap-4">
        <h2 id={id} className="font-sans text-base font-semibold tracking-normal text-foreground">
          {title}
          {count !== undefined && count > 0 && (
            <span className="ml-1.5 text-muted-foreground tabular-nums">({count})</span>
          )}
        </h2>
        {aside}
      </div>
      {children}
    </section>
  )
}

/** Dải trạng thái hồ sơ khi chưa được duyệt (thiết kế §4.10). */
function ProfileBanner({ profile }: { profile: MyTutorProfile | null }) {
  if (profile?.status === 'Approved') return null
  const danger = profile?.status === 'Rejected'
  const banner = profile ? p.banner[profile.status] : p.banner.none
  const Icon = danger ? WarningCircleIcon : InfoIcon
  return (
    <div
      role={danger ? 'alert' : 'status'}
      className={cn(
        'flex flex-col gap-3 rounded-card border bg-surface p-4 sm:flex-row sm:items-start',
        danger ? 'border-danger' : 'border-warning/60',
      )}
    >
      <Icon
        size={20}
        aria-hidden="true"
        className={cn('shrink-0', danger ? 'text-danger' : 'text-warning')}
      />
      <div className="min-w-0 flex-1 text-sm">
        <p className="font-semibold text-foreground">{banner.title}</p>
        {profile?.status === 'Rejected' && profile.rejectionReason && (
          <p className="mt-1 whitespace-pre-wrap text-foreground">
            {p.banner.Rejected.reason}: {profile.rejectionReason}
          </p>
        )}
        <p className="mt-1 text-muted-foreground">{banner.body}</p>
      </div>
      <Button asChild size="sm" variant="secondary" className="self-start">
        <Link to="/gia-su-cua-toi/ho-so">{t.editProfile}</Link>
      </Button>
    </div>
  )
}

function BalancePanel() {
  const wallet = useWallet()
  return (
    <section
      aria-labelledby="balance-title"
      className="overflow-hidden rounded-card border border-border bg-surface"
    >
      <div aria-hidden="true" className="h-1 bg-primary" />
      <div className="flex flex-col gap-4 p-5">
        <h2
          id="balance-title"
          className="font-sans text-xs font-medium tracking-wide text-muted-foreground uppercase"
        >
          {t.balanceTitle}
        </h2>
        {wallet.isPending ? (
          <div role="status" className="flex flex-col gap-3">
            <span className="sr-only">{strings.wallet.balance.loading}</span>
            <Skeleton className="h-9 w-44" />
            <Skeleton className="h-4 w-36" />
          </div>
        ) : wallet.isError ? (
          <ErrorState error={wallet.error} title={t.walletError} onRetry={() => wallet.refetch()} />
        ) : (
          <>
            <p className="font-display text-3xl font-extrabold text-foreground">
              <Money value={wallet.data.available} />
            </p>
            <p className="flex items-baseline justify-between gap-3 text-sm">
              <span className="text-muted-foreground">{t.escrow}</span>
              <Money value={wallet.data.escrow} className="font-semibold text-foreground" />
            </p>
            <Button asChild variant="secondary">
              <Link to="/vi/rut-tien">
                <BankIcon aria-hidden="true" />
                {t.withdraw}
              </Link>
            </Button>
          </>
        )}
      </div>
    </section>
  )
}

function CompactRow({ booking, action }: { booking: BookingSummary; action?: ReactNode }) {
  return (
    <li className="flex flex-wrap items-center justify-between gap-x-4 gap-y-2 border-b border-border px-4 py-3 last:border-b-0">
      <div className="min-w-0">
        <p className="text-sm font-medium text-foreground tabular-nums">
          {booking.nextSessionStartsAt && <DateTime value={booking.nextSessionStartsAt} />}
        </p>
        <Link
          to={`/bookings/${booking.id}`}
          className="text-sm text-muted-foreground underline-offset-4 hover:text-foreground hover:underline focus-visible:rounded-control focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
        >
          {booking.counterpartName} · {booking.subjectName} · {booking.gradeLevelName}
        </Link>
      </div>
      {action}
    </li>
  )
}

/** Tổng quan gia sư `/gia-su-cua-toi` (thiết kế §4.10): việc cần làm trước, số dư bên phải. */
export function TutorHomePage() {
  const { user } = useAuthState()
  const now = useNow(60_000)
  const profile = useMyTutorProfile()
  const pending = useMyBookings({ as: 'tutor', status: 'Pending', page: 1, pageSize: 5 })
  const confirmed = useMyBookings({ as: 'tutor', status: 'Confirmed', page: 1, pageSize: 100 })
  const split = confirmed.data ? splitConfirmed(confirmed.data.items, now) : null
  const pendingTotal = pending.data ? Number(pending.data.totalCount) : 0

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        title={format(t.greeting, { name: givenName(user?.fullName ?? '') })}
        description={t.description}
        actions={
          profile.data ? (
            <span className="flex items-center gap-2 text-sm text-muted-foreground">
              {t.profileStatus}
              <StatusBadge tone={PROFILE_TONE[profile.data.status]}>
                {p.status[profile.data.status]}
              </StatusBadge>
            </span>
          ) : undefined
        }
      />

      {profile.isSuccess && <ProfileBanner profile={profile.data} />}

      <div className="grid gap-8 lg:grid-cols-12">
        <div className="flex min-w-0 flex-col gap-8 lg:col-span-8">
          <Section
            id="pending-title"
            title={t.pendingTitle}
            count={pendingTotal}
            aside={
              pendingTotal > 5 ? (
                <Link
                  to="/gia-su-cua-toi/lich-day"
                  className="inline-flex min-h-11 items-center text-sm font-medium text-primary underline-offset-4 hover:underline md:min-h-0"
                >
                  {format(t.pendingMore, { count: pendingTotal })}
                </Link>
              ) : undefined
            }
          >
            {pending.isPending ? (
              <ListSkeleton label={t.loading} />
            ) : pending.isError ? (
              <ErrorState
                error={pending.error}
                title={t.errorTitle}
                onRetry={() => pending.refetch()}
              />
            ) : pending.data.items.length === 0 ? (
              <p className="rounded-card border border-dashed border-border px-5 py-6 text-sm text-muted-foreground">
                {t.pendingEmpty}
              </p>
            ) : (
              <TeachingList items={pending.data.items} now={now} />
            )}
          </Section>

          {split && split.toClose.length > 0 && (
            <Section id="close-title" title={t.toCloseTitle} count={split.toClose.length}>
              <p className="-mt-1 text-sm text-muted-foreground">{t.toCloseHint}</p>
              <ul className="rounded-card border border-border bg-surface">
                {split.toClose.map((b) => (
                  <CompactRow
                    key={b.id}
                    booking={b}
                    action={
                      <Button asChild size="sm" variant="secondary">
                        <Link to={`/bookings/${b.id}`}>{t.toCloseAction}</Link>
                      </Button>
                    }
                  />
                ))}
              </ul>
            </Section>
          )}
        </div>

        <aside className="flex flex-col gap-8 lg:col-span-4">
          <BalancePanel />
          <Section
            id="upcoming-title"
            title={t.upcomingTitle}
            aside={
              <Link
                to="/gia-su-cua-toi/lich-day?tab=sap-toi"
                className="inline-flex min-h-11 items-center gap-1 text-sm font-medium text-primary underline-offset-4 hover:underline md:min-h-0"
              >
                {t.allTeaching}
                <ArrowRightIcon size={14} aria-hidden="true" />
              </Link>
            }
          >
            {confirmed.isPending ? (
              <ListSkeleton label={sb.loading} />
            ) : confirmed.isError ? (
              <ErrorState
                error={confirmed.error}
                title={sb.errorTitle}
                onRetry={() => confirmed.refetch()}
              />
            ) : split && split.upcoming.length > 0 ? (
              <ul className="rounded-card border border-border bg-surface">
                {split.upcoming.slice(0, 5).map((b) => (
                  <CompactRow key={b.id} booking={b} />
                ))}
              </ul>
            ) : (
              <div className="flex flex-col items-start gap-3 rounded-card border border-dashed border-border px-5 py-5">
                <p className="flex items-center gap-2 text-sm text-muted-foreground">
                  <CalendarBlankIcon
                    size={20}
                    aria-hidden="true"
                    className="shrink-0 text-primary"
                  />
                  {t.upcomingEmpty}
                </p>
                <Button asChild size="sm" variant="secondary">
                  <Link to="/gia-su-cua-toi/lich-ranh">
                    <ClockIcon aria-hidden="true" />
                    {t.upcomingEmptyAction}
                  </Link>
                </Button>
              </div>
            )}
          </Section>
        </aside>
      </div>
    </div>
  )
}
