import {
  ArrowSquareOutIcon,
  CheckCircleIcon,
  ClockCountdownIcon,
  WarningCircleIcon,
} from '@phosphor-icons/react'
import type { ReactNode } from 'react'
import { Link, useSearchParams } from 'react-router'

import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { StatusBadge, type StatusTone } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { Tabs, TabsContent, TabsList, TabsTrigger } from '@/components/ui/tabs'
import { AvatarEditor } from '@/features/account'
import { useMe } from '@/features/auth'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { useMyTutorProfile, type MyTutorProfile } from '../queries'
import { CertificatesPage } from './CertificatesPage'
import { ProfileForm } from './ProfileForm'
import { SubjectsEditor } from './SubjectsEditor'

const t = strings.tutor.profile

const SECTIONS = { info: 'thong-tin', subjects: 'mon-day', certificates: 'bang-cap' } as const
type Section = keyof typeof SECTIONS

const TONE: Record<MyTutorProfile['status'], StatusTone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
}

function Banner({
  tone,
  icon,
  title,
  children,
}: {
  tone: 'warning' | 'danger' | 'success' | 'primary'
  icon: ReactNode
  title: string
  children: ReactNode
}) {
  return (
    <div
      role={tone === 'danger' ? 'alert' : 'status'}
      className={cn(
        'flex gap-3 rounded-card border bg-surface p-4 sm:p-5',
        tone === 'danger' && 'border-danger',
        tone === 'warning' && 'border-warning',
        tone === 'success' && 'border-border',
        tone === 'primary' && 'border-primary',
      )}
    >
      <span aria-hidden="true" className="shrink-0">
        {icon}
      </span>
      <div className="min-w-0">
        <p className="font-semibold text-foreground">{title}</p>
        <div className="mt-1 text-sm text-foreground">{children}</div>
      </div>
    </div>
  )
}

/** Dải trạng thái duyệt; hồ sơ bị từ chối hiện lý do nổi bật (thiết kế §4.10). */
function StatusBanner({ profile }: { profile: MyTutorProfile | null }) {
  const b = t.banner
  if (!profile)
    return (
      <Banner
        tone="primary"
        icon={<ClockCountdownIcon size={22} className="text-primary" />}
        title={b.none.title}
      >
        <p className="text-muted-foreground">{b.none.body}</p>
      </Banner>
    )
  switch (profile.status) {
    case 'Pending':
      return (
        <Banner
          tone="warning"
          icon={<ClockCountdownIcon size={22} className="text-warning" />}
          title={b.Pending.title}
        >
          <p className="text-muted-foreground">{b.Pending.body}</p>
        </Banner>
      )
    case 'Rejected':
      return (
        <Banner
          tone="danger"
          icon={<WarningCircleIcon size={22} className="text-danger" />}
          title={b.Rejected.title}
        >
          {profile.rejectionReason && (
            <figure className="my-2 border-l-2 border-danger pl-3">
              <figcaption className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                {b.Rejected.reason}
              </figcaption>
              <blockquote className="mt-1 whitespace-pre-wrap text-foreground">
                {profile.rejectionReason}
              </blockquote>
            </figure>
          )}
          <p className="text-muted-foreground">{b.Rejected.body}</p>
        </Banner>
      )
    case 'Approved':
      return (
        <Banner
          tone="success"
          icon={<CheckCircleIcon size={22} className="text-success" />}
          title={b.Approved.title}
        >
          <p className="text-muted-foreground">{b.Approved.body}</p>
        </Banner>
      )
  }
}

function ProfileSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-8">
      <span className="sr-only">{t.loading}</span>
      <Skeleton className="h-9 w-64" />
      <Skeleton className="h-20 w-full rounded-card" />
      <div className="flex gap-6">
        <Skeleton className="h-6 w-20" />
        <Skeleton className="h-6 w-20" />
        <Skeleton className="h-6 w-20" />
      </div>
      <div className="grid max-w-2xl gap-6 sm:grid-cols-2">
        <Skeleton className="h-16" />
        <Skeleton className="h-16" />
      </div>
      <Skeleton className="h-32 max-w-2xl" />
    </div>
  )
}

/** Hồ sơ gia sư `/gia-su-cua-toi/ho-so`: thông tin, môn dạy, bằng cấp (tab ghi vào `?muc=`). */
export function TutorProfileEditPage() {
  const query = useMyTutorProfile()
  const me = useMe()
  const [params, setParams] = useSearchParams()
  const slug = params.get('muc')
  const requested = (Object.keys(SECTIONS) as Section[]).find((k) => SECTIONS[k] === slug) ?? 'info'

  if (query.isPending) return <ProfileSkeleton />
  if (query.isError)
    return <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />

  const profile = query.data
  // Chưa có hồ sơ thì chỉ mở được phần Thông tin.
  const section: Section = profile ? requested : 'info'

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        title={t.title}
        description={
          <span className="flex flex-wrap items-center gap-x-3 gap-y-2">
            <span>{t.description}</span>
            {profile && (
              <StatusBadge tone={TONE[profile.status]}>{t.status[profile.status]}</StatusBadge>
            )}
          </span>
        }
        actions={
          profile?.status === 'Approved' ? (
            <Button asChild variant="secondary">
              <Link to={`/gia-su/${profile.id}`}>
                <ArrowSquareOutIcon aria-hidden="true" />
                {t.viewPublic}
              </Link>
            </Button>
          ) : undefined
        }
      />
      <StatusBanner profile={profile} />
      <Tabs
        value={section}
        onValueChange={(v) => setParams(v === 'info' ? {} : { muc: SECTIONS[v as Section] })}
      >
        <TabsList aria-label={t.sectionsLabel}>
          <TabsTrigger value="info">{t.sections.info}</TabsTrigger>
          <TabsTrigger value="subjects" disabled={!profile}>
            {t.sections.subjects}
          </TabsTrigger>
          <TabsTrigger value="certificates" disabled={!profile}>
            {t.sections.certificates}
          </TabsTrigger>
        </TabsList>
        {!profile && <p className="text-sm text-muted-foreground">{t.needProfileFirst}</p>}
        <TabsContent value="info" className="flex flex-col gap-6">
          {me.data && (
            <AvatarEditor
              userId={me.data.id}
              avatarUrl={me.data.avatarUrl}
              name={me.data.fullName}
              hint={strings.auth.avatar.tutorHint}
            />
          )}
          <ProfileForm key={profile?.updatedAt ?? 'new'} profile={profile} />
        </TabsContent>
        {profile && (
          <>
            <TabsContent value="subjects">
              <SubjectsEditor
                key={profile.subjects.map((s) => s.subjectId + s.gradeLevelId).join()}
                profile={profile}
              />
            </TabsContent>
            <TabsContent value="certificates">
              <CertificatesPage profile={profile} />
            </TabsContent>
          </>
        )}
      </Tabs>
    </div>
  )
}
