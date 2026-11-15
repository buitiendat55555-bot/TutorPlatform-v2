import { isRole } from '@/app/navigation'
import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Skeleton } from '@/components/ui/skeleton'
import { useMe } from '@/features/auth'
import { strings } from '@/lib/i18n/vi'

import { AvatarEditor } from './AvatarEditor'

const t = strings.auth.accountPage
const roleLabels = strings.shell.app.roles

/** Tài khoản của tôi `/tai-khoan` (mọi vai trò): ảnh đại diện + thông tin đăng nhập. */
export function AccountPage() {
  const me = useMe()

  let body
  if (me.isPending) {
    body = (
      <div role="status" aria-live="polite" className="grid gap-6 lg:grid-cols-12">
        <span className="sr-only">{strings.common.states.loading}</span>
        <Skeleton className="h-48 rounded-card lg:col-span-7" />
        <Skeleton className="h-48 rounded-card lg:col-span-5" />
      </div>
    )
  } else if (me.isError) {
    body = <ErrorState error={me.error} title={t.errorTitle} onRetry={() => me.refetch()} />
  } else {
    const u = me.data
    const roles = u.roles.filter(isRole).map((r) => roleLabels[r])
    body = (
      <div className="grid items-start gap-6 lg:grid-cols-12">
        <AvatarEditor
          userId={u.id}
          avatarUrl={u.avatarUrl}
          name={u.fullName}
          hint={u.roles.includes('Tutor') ? strings.auth.avatar.tutorHint : undefined}
          className="lg:col-span-7"
        />
        <section
          aria-labelledby="account-info"
          className="flex flex-col gap-4 rounded-card border border-border bg-surface p-5 lg:col-span-5"
        >
          <h2 id="account-info" className="text-lg font-semibold text-foreground">
            {t.infoTitle}
          </h2>
          <dl className="grid gap-3 text-sm">
            <div className="flex flex-col gap-0.5">
              <dt className="text-muted-foreground">{t.fullName}</dt>
              <dd className="font-medium text-foreground">{u.fullName}</dd>
            </div>
            <div className="flex flex-col gap-0.5">
              <dt className="text-muted-foreground">{t.email}</dt>
              <dd className="font-medium break-all text-foreground">{u.email}</dd>
            </div>
            <div className="flex flex-col gap-0.5">
              <dt className="text-muted-foreground">{t.roles}</dt>
              <dd className="font-medium text-foreground">{roles.join(', ')}</dd>
            </div>
            <div className="flex flex-col gap-0.5">
              <dt className="text-muted-foreground">{t.joined}</dt>
              <dd className="font-medium text-foreground tabular-nums">
                <DateTime value={u.createdAt} format="date" />
              </dd>
            </div>
          </dl>
        </section>
      </div>
    )
  }

  return (
    <div className="flex flex-col gap-8">
      <PageHeader title={t.title} description={t.description} />
      {body}
    </div>
  )
}
