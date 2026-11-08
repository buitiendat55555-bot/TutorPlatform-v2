import { MapPinIcon } from '@phosphor-icons/react'
import { useId } from 'react'
import { Link } from 'react-router'

import { Avatar } from '@/components/Avatar'
import { Money } from '@/components/Money'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import type { TutorSummary } from '../queries'
import { groupSubjects } from '../subjects'
import { RatingValue } from './Rating'

const t = strings.public.card
const modes = strings.public.modes

function Meta({ tutor }: { tutor: TutorSummary }) {
  const reviews = Number(tutor.reviewCount)
  const years = Number(tutor.yearsOfExperience)
  return (
    <p className="flex flex-wrap items-center gap-x-2 gap-y-1 text-sm text-muted-foreground">
      {reviews > 0 ? (
        <>
          <RatingValue rating={tutor.ratingAverage} />
          <span aria-hidden="true">·</span>
          <span>{format(t.reviews, { count: reviews })}</span>
        </>
      ) : (
        <span>{t.noReviews}</span>
      )}
      <span aria-hidden="true">·</span>
      <span>{years > 0 ? format(t.experience, { years }) : t.newTutor}</span>
    </p>
  )
}

function SubjectChips({ tutor, max = 3 }: { tutor: TutorSummary; max?: number }) {
  const groups = groupSubjects(tutor.subjects)
  const shown = groups.slice(0, max)
  return (
    <ul className="flex flex-wrap gap-1.5">
      {shown.map((g) => (
        <li
          key={g.subjectId}
          className="rounded-control border border-border px-2 py-0.5 text-xs text-foreground"
        >
          <span className="font-medium">{g.subjectName}</span>
          <span className="text-muted-foreground"> · {g.grades.join(', ')}</span>
        </li>
      ))}
      {groups.length > max && (
        <li className="px-1 py-0.5 text-xs text-muted-foreground">+{groups.length - max}</li>
      )}
    </ul>
  )
}

function ModeArea({ tutor }: { tutor: TutorSummary }) {
  return (
    <p className="flex items-center gap-1.5 text-sm text-muted-foreground">
      <MapPinIcon size={16} aria-hidden="true" className="shrink-0" />
      <span>
        {modes[tutor.teachingMode]}
        {tutor.area && tutor.teachingMode !== 'Online' ? ` · ${tutor.area}` : ''}
      </span>
    </p>
  )
}

/**
 * Thẻ gia sư — component chữ ký (thiết kế §4.2). Dạng `row` (danh sách tìm kiếm): ảnh trái, giá căn
 * phải `tabular-nums`. Dạng `tile` (trang chủ): xếp dọc. Cả thẻ bấm được nhờ link kéo giãn trên
 * tên gia sư (tên là nhãn truy cập của link, không đọc lại toàn bộ thẻ).
 */
export function TutorCard({
  tutor,
  variant = 'row',
  className,
}: {
  tutor: TutorSummary
  variant?: 'row' | 'tile'
  className?: string
}) {
  const nameId = useId()
  const link = (
    <Link
      to={`/gia-su/${tutor.id}`}
      id={nameId}
      className="rounded-control after:absolute after:inset-0 after:rounded-card after:content-[''] focus-visible:outline-none focus-visible:after:ring-2 focus-visible:after:ring-primary/40"
    >
      {tutor.fullName}
    </Link>
  )
  const price = (
    <p className="text-right whitespace-nowrap">
      <Money value={tutor.hourlyRate} className="font-sans text-lg font-semibold sm:text-xl" />
      <span className="ml-1 text-sm text-muted-foreground">{t.perHour}</span>
    </p>
  )

  if (variant === 'tile') {
    return (
      <article
        aria-labelledby={nameId}
        className={cn(
          'relative flex h-full flex-col gap-3 rounded-card border border-border bg-surface p-5 transition-colors duration-200 ease-standard hover:border-primary',
          className,
        )}
      >
        <Avatar id={tutor.id} size="md" />
        <h3 className="text-lg font-semibold text-foreground">{link}</h3>
        <Meta tutor={tutor} />
        <SubjectChips tutor={tutor} max={2} />
        <div className="mt-auto flex flex-col gap-2 border-t border-border pt-3">
          <ModeArea tutor={tutor} />
          <div className="[&>p]:text-left">{price}</div>
        </div>
      </article>
    )
  }

  return (
    <article
      aria-labelledby={nameId}
      className={cn(
        'relative grid grid-cols-[72px_minmax(0,1fr)] gap-x-4 gap-y-3 rounded-card border border-border bg-surface p-4 transition-colors duration-200 ease-standard hover:border-primary sm:grid-cols-[96px_minmax(0,1fr)_auto] sm:gap-x-5 sm:p-5',
        className,
      )}
    >
      <Avatar id={tutor.id} className="size-[72px] sm:row-span-2 sm:size-24" />
      <div className="flex min-w-0 flex-col gap-1.5">
        <h3 className="text-lg font-semibold text-foreground sm:text-xl">{link}</h3>
        <Meta tutor={tutor} />
        <div className="sm:hidden">{price}</div>
      </div>
      <div className="hidden flex-col items-end justify-between gap-3 sm:row-span-2 sm:flex">
        {price}
        <span
          aria-hidden="true"
          className="inline-flex h-10 items-center rounded-control border border-border px-4 text-sm font-semibold text-foreground"
        >
          {t.viewProfile}
        </span>
      </div>
      <div className="col-span-2 flex min-w-0 flex-col gap-2 sm:col-span-1 sm:col-start-2">
        <SubjectChips tutor={tutor} />
        <ModeArea tutor={tutor} />
        {tutor.bio && (
          <p className="line-clamp-2 max-w-[70ch] text-sm whitespace-pre-line text-foreground">
            {tutor.bio}
          </p>
        )}
      </div>
    </article>
  )
}

export function TutorCardSkeleton({ variant = 'row' }: { variant?: 'row' | 'tile' }) {
  if (variant === 'tile') {
    return (
      <div
        aria-hidden="true"
        className="flex flex-col gap-3 rounded-card border border-border bg-surface p-5"
      >
        <Skeleton className="size-[72px] rounded-avatar" />
        <Skeleton className="h-6 w-3/4" />
        <Skeleton className="h-4 w-full" />
        <Skeleton className="h-5 w-2/3" />
        <Skeleton className="mt-4 h-6 w-1/2 self-end" />
      </div>
    )
  }
  return (
    <div
      aria-hidden="true"
      className="grid grid-cols-[72px_minmax(0,1fr)] gap-x-4 gap-y-3 rounded-card border border-border bg-surface p-4 sm:grid-cols-[96px_minmax(0,1fr)_auto] sm:gap-x-5 sm:p-5"
    >
      <Skeleton className="size-[72px] rounded-avatar sm:size-24" />
      <div className="flex flex-col gap-2">
        <Skeleton className="h-6 w-48 max-w-full" />
        <Skeleton className="h-4 w-64 max-w-full" />
        <Skeleton className="h-5 w-40 max-w-full" />
        <Skeleton className="h-4 w-full" />
      </div>
      <Skeleton className="hidden h-7 w-28 sm:block" />
    </div>
  )
}
