import { ArrowLeftIcon, ShieldCheckIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useParams } from 'react-router'

import { isApiError } from '@/api/problem'
import { NotFoundPage } from '@/app/NotFoundPage'
import { Avatar } from '@/components/Avatar'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuthState } from '@/features/auth'
import { StartChatButton } from '@/features/chat'
import { usePolicy } from '@/features/config/policy'
import { format, strings } from '@/lib/i18n/vi'

import { AvailabilityWeek } from '../components/AvailabilityWeek'
import { IntroVideo } from '../components/IntroVideo'
import { RatingValue } from '../components/Rating'
import { ReviewList } from '../components/ReviewList'
import { NextFree } from '../components/TutorCard'
import { firstFreeSlot, NEXT_FREE_DAYS } from '../nextAvailable'
import { useTutor, useTutorBusy, type TutorProfile } from '../queries'
import { groupSubjects } from '../subjects'

const t = strings.public.profile
const c = strings.public.card
const modes = strings.public.modes

function ProfileSkeleton() {
  return (
    <div
      role="status"
      aria-live="polite"
      className="mx-auto grid max-w-6xl gap-10 px-4 py-8 sm:px-6 md:py-12 lg:grid-cols-12 lg:px-8"
    >
      <span className="sr-only">{strings.common.states.loading}</span>
      <div className="flex flex-col gap-8 lg:col-span-8">
        <div className="flex gap-6">
          <Skeleton className="size-24 rounded-avatar sm:size-40" />
          <div className="flex flex-1 flex-col gap-3 pt-2">
            <Skeleton className="h-9 w-64 max-w-full" />
            <Skeleton className="h-4 w-48" />
            <Skeleton className="h-4 w-56" />
          </div>
        </div>
        <Skeleton className="h-32 w-full" />
        <Skeleton className="h-40 w-full rounded-card" />
      </div>
      <Skeleton className="hidden h-64 rounded-card lg:col-span-4 lg:block" />
    </div>
  )
}

function BookActions({ tutor }: { tutor: TutorProfile }) {
  const { status, user } = useAuthState()
  // Chỉ học viên (hoặc khách — sẽ được mời đăng nhập) mở hội thoại với gia sư.
  const canMessage = status !== 'authenticated' || (user?.roles ?? []).includes('Student')
  return (
    <>
      <Button asChild size="lg" className="w-full">
        <Link to={`/dat-lich/${tutor.id}`}>{t.book}</Link>
      </Button>
      {canMessage && <StartChatButton tutorId={tutor.id} label={t.message} className="w-full" />}
    </>
  )
}

/**
 * Khung trống gần nhất trên hồ sơ: hồ sơ công khai chưa có `nextAvailableAt`, nên tính bằng lưới
 * đặt lịch từ lịch rảnh + khung bận thật (14 ngày). Đang tải/lỗi/không có ⇒ không hiện.
 */
function useNextFree(tutor: TutorProfile | undefined): string | null {
  const [range] = useState(() => {
    const now = new Date(Math.floor(Date.now() / 60_000) * 60_000)
    return { now, to: new Date(now.getTime() + NEXT_FREE_DAYS * 24 * 60 * 60_000) }
  })
  const enabled = !!tutor && tutor.availability.length > 0
  const busy = useTutorBusy(
    tutor?.id ?? '',
    range.now.toISOString(),
    range.to.toISOString(),
    enabled,
  )
  if (!tutor || !busy.data) return null
  return firstFreeSlot(tutor.availability, busy.data, range.now)?.toISOString() ?? null
}

/** Hồ sơ gia sư công khai (thiết kế §4.3). */
export function TutorProfilePage() {
  const { id = '' } = useParams()
  const query = useTutor(id)
  const nextFree = useNextFree(query.data)
  const policy = usePolicy()

  if (query.isPending) return <ProfileSkeleton />
  if (query.isError) {
    if (isApiError(query.error) && query.error.status === 404) return <NotFoundPage />
    return (
      <div className="mx-auto max-w-6xl px-4 py-12 sm:px-6 lg:px-8">
        <ErrorState error={query.error} title={t.errorTitle} onRetry={() => query.refetch()} />
      </div>
    )
  }

  const tutor = query.data
  const groups = groupSubjects(tutor.subjects)
  const reviewCount = Number(tutor.reviewCount)
  const years = Number(tutor.yearsOfExperience)
  const headline = format(t.tutorOf, { subjects: groups.map((g) => g.subjectName).join(', ') })
  const place = tutor.area && tutor.teachingMode !== 'Online' ? tutor.area : null

  return (
    <div className="mx-auto max-w-6xl px-4 pt-6 sm:px-6 md:pt-10 lg:px-8 lg:pb-16">
      <Link
        to="/tim-gia-su"
        className="inline-flex min-h-11 items-center gap-2 rounded-control text-sm text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
      >
        <ArrowLeftIcon size={16} aria-hidden="true" />
        {t.back}
      </Link>

      <div className="mt-4 grid gap-12 lg:grid-cols-12 lg:gap-12">
        <div className="flex min-w-0 flex-col gap-12 lg:col-span-8">
          <header className="flex flex-col gap-6">
            <div className="flex flex-col gap-5 sm:flex-row sm:items-start sm:gap-8">
              <Avatar id={tutor.id} src={tutor.avatarUrl} className="size-28 sm:size-40" />
              <div className="flex min-w-0 flex-col gap-3 sm:pt-2">
                <p className="inline-flex w-fit items-center gap-1.5 rounded-control bg-primary-soft px-2.5 py-1 text-xs font-medium text-primary">
                  <ShieldCheckIcon size={16} weight="fill" aria-hidden="true" />
                  {t.verified}
                </p>
                <h1 className="text-3xl font-semibold text-foreground sm:text-4xl">
                  {tutor.fullName}
                </h1>
                <p className="text-lg text-muted-foreground">
                  {headline}
                  {place ? ` · ${place}` : ''}
                </p>
                <NextFree value={nextFree} className="text-base" />
                <p className="flex items-baseline gap-1 lg:hidden">
                  <Money
                    value={tutor.hourlyRate}
                    className="font-serif text-2xl font-semibold text-foreground"
                  />
                  <span className="text-sm text-muted-foreground">{c.perHour}</span>
                </p>
              </div>
            </div>
            <dl className="grid grid-cols-3 divide-x divide-border rounded-card border border-border bg-surface">
              <div className="flex flex-col gap-1 px-4 py-3 sm:px-5">
                <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                  {t.stats.rating}
                </dt>
                <dd className="text-base font-semibold text-foreground">
                  {reviewCount > 0 ? (
                    <span className="flex flex-wrap items-baseline gap-x-2">
                      <RatingValue rating={tutor.ratingAverage} className="text-lg" />
                      <span className="text-sm font-normal text-muted-foreground">
                        {format(t.reviewsCount, { count: reviewCount })}
                      </span>
                    </span>
                  ) : (
                    <span className="text-sm font-normal text-muted-foreground">{c.noReviews}</span>
                  )}
                </dd>
              </div>
              <div className="flex flex-col gap-1 px-4 py-3 sm:px-5">
                <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                  {t.stats.experience}
                </dt>
                <dd className="text-lg font-semibold text-foreground tabular-nums">
                  {years > 0 ? format(t.stats.years, { years }) : c.newTutor}
                </dd>
              </div>
              <div className="flex flex-col gap-1 px-4 py-3 sm:px-5">
                <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                  {t.stats.mode}
                </dt>
                <dd className="text-lg font-semibold text-foreground">
                  {modes[tutor.teachingMode]}
                </dd>
              </div>
            </dl>
          </header>

          <section aria-labelledby="about-title" className="flex flex-col gap-4">
            <h2 id="about-title" className="text-xl font-semibold text-foreground">
              {t.about}
            </h2>
            <p className="max-w-[70ch] whitespace-pre-wrap text-foreground">
              {tutor.bio?.trim() || t.noBio}
            </p>
          </section>

          <section aria-labelledby="subjects-title" className="flex flex-col gap-4">
            <h2 id="subjects-title" className="text-xl font-semibold text-foreground">
              {t.subjects}
            </h2>
            <ul className="flex flex-wrap gap-2">
              {groups.map((g) => (
                <li
                  key={g.subjectId}
                  className="rounded-control border border-border bg-surface px-3 py-1.5 text-sm"
                >
                  <span className="font-medium text-foreground">{g.subjectName}</span>
                  <span className="text-muted-foreground"> · {g.grades.join(', ')}</span>
                </li>
              ))}
            </ul>
          </section>

          <IntroVideo url={tutor.introVideoUrl} tutorName={tutor.fullName} />

          <section aria-labelledby="availability-title" className="flex flex-col gap-4">
            <h2 id="availability-title" className="text-xl font-semibold text-foreground">
              {t.availability}
            </h2>
            <AvailabilityWeek slots={tutor.availability} />
          </section>

          <section aria-labelledby="reviews-title" className="flex flex-col gap-4">
            <div className="flex flex-wrap items-baseline justify-between gap-3">
              <h2 id="reviews-title" className="text-xl font-semibold text-foreground">
                {t.reviews} ({reviewCount})
              </h2>
              {reviewCount > 0 && <RatingValue rating={tutor.ratingAverage} className="text-lg" />}
            </div>
            <ReviewList tutorId={tutor.id} />
          </section>
        </div>

        <aside aria-label={t.book} className="hidden lg:col-span-4 lg:block">
          <div className="sticky top-6 flex flex-col gap-4 overflow-hidden rounded-card border border-border bg-surface">
            <div aria-hidden="true" className="h-1 bg-primary" />
            <div className="flex flex-col gap-4 px-6 pb-6">
              <div>
                <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                  {t.price}
                </p>
                <p className="mt-1 flex items-baseline gap-1.5">
                  <Money
                    value={tutor.hourlyRate}
                    className="font-serif text-3xl font-semibold text-foreground"
                  />
                  <span className="text-sm text-muted-foreground">{c.perHour}</span>
                </p>
              </div>
              <BookActions tutor={tutor} />
              <div className="flex gap-3 border-t border-dashed border-border pt-4 text-sm text-muted-foreground">
                <ShieldCheckIcon size={20} aria-hidden="true" className="shrink-0 text-primary" />
                <p>
                  {policy
                    ? format(t.escrowNote, { hours: policy.freeCancellationHours })
                    : t.escrowNoteGeneric}
                </p>
              </div>
            </div>
          </div>
        </aside>
      </div>

      {/* < 1024px: thanh đặt lịch dính đáy (sticky trong vùng trang nên không che footer) */}
      <div className="sticky bottom-0 z-30 -mx-4 mt-12 border-t border-border bg-surface px-4 pt-3 pb-[max(0.75rem,env(safe-area-inset-bottom))] sm:-mx-6 sm:px-6 lg:hidden">
        <div className="mx-auto flex max-w-6xl items-center justify-between gap-4">
          <p className="flex min-w-0 items-baseline gap-1">
            <Money
              value={tutor.hourlyRate}
              className="font-serif text-xl font-semibold text-foreground"
            />
            <span className="text-sm text-muted-foreground">{c.perHour}</span>
          </p>
          <Button asChild>
            <Link to={`/dat-lich/${tutor.id}`}>{t.bookShort}</Link>
          </Button>
        </div>
      </div>
    </div>
  )
}
