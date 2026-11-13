import { ArrowRightIcon, CheckIcon, CpuIcon, MagnifyingGlassIcon } from '@phosphor-icons/react'
import { useId, useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'

import { Avatar } from '@/components/Avatar'
import { NotebookIllustration, StudyCornerIllustration } from '@/components/Illustrations'
import { Money } from '@/components/Money'
import { Button } from '@/components/ui/button'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { useGradeLevels, useSubjects } from '@/features/catalog/queries'
import { RatingValue } from '@/features/tutors/components/Rating'
import { TutorCard, TutorCardSkeleton } from '@/features/tutors/components/TutorCard'
import { useTutorSearch, type TutorSummary } from '@/features/tutors/queries'
import { writeFilters } from '@/features/tutors/searchParams'
import { groupSubjects } from '@/features/tutors/subjects'
import { strings } from '@/lib/i18n/vi'

const t = strings.public.home
const FEATURED_QUERY = { sort: 'rating', page: 1, pageSize: 4 } as const
const POPULAR_SLUGS = ['toan', 'ielts', 'vat-ly'] as const

function searchHref(subject?: string, grade?: string) {
  const qs = writeFilters({ subject, grade, sort: 'rating', page: 1 }).toString()
  return qs ? `/tim-gia-su?${qs}` : '/tim-gia-su'
}

function QuickSearch() {
  const id = useId()
  const navigate = useNavigate()
  const subjects = useSubjects()
  const grades = useGradeLevels()
  const [subject, setSubject] = useState('')
  const [grade, setGrade] = useState('')

  const submit = (e: FormEvent) => {
    e.preventDefault()
    navigate(searchHref(subject || undefined, grade || undefined))
  }
  const popular = POPULAR_SLUGS.map((slug) => subjects.data?.find((s) => s.slug === slug)).filter(
    (s) => s !== undefined,
  )

  return (
    <div className="flex flex-col gap-4">
      <form
        role="search"
        aria-label={t.searchLabel}
        onSubmit={submit}
        className="grid gap-3 rounded-card border border-border bg-surface p-4 sm:grid-cols-[1fr_1fr_auto] sm:items-end"
      >
        <div className="flex flex-col gap-1.5">
          <Label htmlFor={`${id}-subject`} className="text-sm">
            {t.subject}
          </Label>
          <NativeSelect
            id={`${id}-subject`}
            value={subject}
            onChange={(e) => setSubject(e.target.value)}
          >
            <option value="">{t.anySubject}</option>
            {subjects.data?.map((s) => (
              <option key={s.id} value={s.slug}>
                {s.name}
              </option>
            ))}
          </NativeSelect>
        </div>
        <div className="flex flex-col gap-1.5">
          <Label htmlFor={`${id}-grade`} className="text-sm">
            {t.grade}
          </Label>
          <NativeSelect id={`${id}-grade`} value={grade} onChange={(e) => setGrade(e.target.value)}>
            <option value="">{t.anyGrade}</option>
            {grades.data?.map((g) => (
              <option key={g.id} value={g.slug}>
                {g.name}
              </option>
            ))}
          </NativeSelect>
        </div>
        <Button type="submit" data-testid="primary-cta">
          <MagnifyingGlassIcon aria-hidden="true" />
          {t.submit}
        </Button>
      </form>
      {popular.length > 0 && (
        <p className="flex flex-wrap items-center gap-x-1 gap-y-1 text-sm text-muted-foreground">
          <span className="mr-1">{t.popular}</span>
          {popular.map((s, i) => (
            <span key={s.id} className="inline-flex items-center">
              {i > 0 && <span aria-hidden="true">·</span>}
              <Link
                to={searchHref(s.slug)}
                className="inline-flex min-h-11 items-center rounded-control px-2 font-medium text-primary underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:min-h-8"
              >
                {s.name}
              </Link>
            </span>
          ))}
        </p>
      )}
    </div>
  )
}

/** Thẻ gia sư nhỏ chồng lên minh hoạ hero (lệch nhịp) — dữ liệu thật từ API. */
function HeroTutor({ tutor }: { tutor: TutorSummary }) {
  const subject = groupSubjects(tutor.subjects)[0]
  return (
    <Link
      to={`/gia-su/${tutor.id}`}
      className="relative -mt-12 ml-6 flex w-[min(19rem,88%)] items-center gap-4 rounded-card border border-border bg-surface p-4 shadow-soft transition-colors hover:border-primary focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none sm:-mt-14 lg:-ml-8"
    >
      <Avatar id={tutor.id} size="sm" className="size-14" />
      <span className="flex min-w-0 flex-col gap-0.5">
        <span className="truncate font-serif text-base font-semibold text-foreground">
          {tutor.fullName}
        </span>
        {subject && (
          <span className="truncate text-sm text-muted-foreground">
            {subject.subjectName} · {subject.grades[0]}
          </span>
        )}
        <span className="flex items-center gap-2 text-sm">
          {Number(tutor.reviewCount) > 0 && <RatingValue rating={tutor.ratingAverage} />}
          <Money value={tutor.hourlyRate} className="text-foreground" />
          <span className="text-muted-foreground">{strings.public.card.perHour}</span>
        </span>
      </span>
    </Link>
  )
}

/** Trang chủ (thiết kế §4.1): hero 7/5 lệch nhịp, gia sư nổi bật, cách giữ tiền, trợ giảng AI. */
export function HomePage() {
  const featured = useTutorSearch(FEATURED_QUERY)
  const tutors = featured.data?.items ?? []

  return (
    <>
      <section
        aria-labelledby="home-title"
        className="mx-auto grid max-w-6xl gap-10 px-4 pt-10 pb-16 sm:px-6 md:pt-16 lg:grid-cols-12 lg:gap-16 lg:px-8 lg:pt-20 lg:pb-24"
      >
        <div className="flex flex-col gap-8 lg:col-span-7">
          <div>
            <p className="flex items-center gap-3 text-sm font-medium text-muted-foreground">
              <span aria-hidden="true" className="h-px w-8 bg-highlight" />
              {t.eyebrow}
            </p>
            <h1
              id="home-title"
              className="mt-5 max-w-[20ch] text-3xl font-semibold text-foreground sm:text-4xl lg:text-[3.5rem]"
            >
              {t.titleParts.lead}
              <em className="font-normal text-primary">{t.titleParts.accent}</em>
              {t.titleParts.rest}
            </h1>
            <p className="mt-6 max-w-[58ch] text-lg text-muted-foreground">{t.description}</p>
          </div>
          <QuickSearch />
          <ul className="flex flex-col gap-2 text-sm text-muted-foreground sm:flex-row sm:flex-wrap sm:gap-x-6">
            {t.facts.map((fact) => (
              <li key={fact} className="flex items-start gap-2">
                <CheckIcon
                  size={16}
                  weight="bold"
                  aria-hidden="true"
                  className="mt-1 shrink-0 text-primary"
                />
                <span>{fact}</span>
              </li>
            ))}
          </ul>
        </div>

        <div className="flex flex-col lg:col-span-5 lg:pt-4">
          {/* "Tờ giấy" kẻ dòng, lệch nhẹ so với cột chữ: minh hoạ góc học tập nét đơn sắc */}
          <div className="relative ml-auto w-full max-w-[34rem] overflow-hidden rounded-card border border-border bg-surface bg-ruled px-5 pt-8 pb-2 sm:px-8 sm:pt-10 lg:-mr-4">
            <span
              aria-hidden="true"
              className="absolute inset-y-0 left-10 w-px bg-highlight/50 sm:left-14"
            />
            <StudyCornerIllustration className="mx-auto max-w-[30rem]" />
          </div>
          {tutors[0] ? (
            <HeroTutor tutor={tutors[0]} />
          ) : featured.isPending ? (
            <Skeleton className="relative -mt-12 ml-6 h-24 w-[min(19rem,88%)] rounded-card sm:-mt-14 lg:-ml-8" />
          ) : null}
        </div>
      </section>

      <section aria-labelledby="featured-title" className="border-t border-border">
        <div className="mx-auto flex max-w-6xl flex-col gap-8 px-4 py-16 sm:px-6 lg:px-8 lg:py-24">
          <div className="flex items-baseline justify-between gap-4">
            <h2 id="featured-title" className="text-2xl font-semibold text-foreground">
              {t.featuredTitle}
            </h2>
            <Link
              to="/tim-gia-su"
              className="inline-flex min-h-11 shrink-0 items-center gap-1 rounded-control text-sm font-medium text-primary hover:underline focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
            >
              {t.featuredAll}
              <ArrowRightIcon size={16} aria-hidden="true" />
            </Link>
          </div>
          {featured.isError ? null : featured.isPending ? (
            <div className="-mx-4 flex snap-x gap-4 overflow-x-auto px-4 pb-2 lg:mx-0 lg:grid lg:grid-cols-4 lg:overflow-visible lg:px-0">
              {[0, 1, 2, 3].map((i) => (
                <div key={i} className="w-72 shrink-0 lg:w-auto">
                  <TutorCardSkeleton variant="tile" />
                </div>
              ))}
            </div>
          ) : tutors.length === 0 ? (
            <p className="text-muted-foreground">{t.featuredEmpty}</p>
          ) : (
            <ul className="-mx-4 flex snap-x snap-mandatory gap-4 overflow-x-auto px-4 pb-2 lg:mx-0 lg:grid lg:grid-cols-4 lg:overflow-visible lg:px-0">
              {tutors.map((tutor) => (
                <li key={tutor.id} className="w-72 shrink-0 snap-start lg:w-auto">
                  <TutorCard tutor={tutor} variant="tile" />
                </li>
              ))}
            </ul>
          )}
          {featured.isError && <p className="text-muted-foreground">{strings.errors.network}</p>}
        </div>
      </section>

      <section aria-labelledby="escrow-title" className="border-t border-border">
        <div className="mx-auto grid max-w-6xl gap-10 px-4 py-16 sm:px-6 lg:grid-cols-12 lg:gap-16 lg:px-8 lg:py-24">
          <div className="lg:col-span-5">
            <h2 id="escrow-title" className="text-2xl font-semibold text-foreground sm:text-3xl">
              {t.escrowTitle}
            </h2>
            <p className="mt-4 max-w-[52ch] text-muted-foreground">{t.escrowBody}</p>
          </div>
          <ol className="flex flex-col divide-y divide-border border-y border-border lg:col-span-7">
            {t.escrowSteps.map((step, index) => (
              <li key={step.title} className="grid grid-cols-[3rem_1fr] gap-x-3 py-6">
                <span
                  aria-hidden="true"
                  className="font-serif text-3xl leading-none text-primary tabular-nums"
                >
                  {index + 1}
                </span>
                <div>
                  <h3 className="font-sans text-lg font-semibold tracking-normal text-foreground">
                    {step.title}
                  </h3>
                  <p className="mt-1 max-w-[60ch] text-muted-foreground">{step.body}</p>
                </div>
              </li>
            ))}
          </ol>
        </div>
      </section>

      <section
        aria-labelledby="ai-title"
        className="mx-auto max-w-6xl px-4 pb-16 sm:px-6 lg:px-8 lg:pb-24"
      >
        <div className="grid items-center gap-8 rounded-card border border-border bg-primary-soft p-6 sm:p-10 md:grid-cols-12 lg:gap-12">
          <div className="md:col-span-7">
            <p className="inline-flex items-center gap-2 rounded-control border border-primary/30 bg-surface px-3 py-1.5 text-xs font-medium text-foreground">
              <CpuIcon size={16} aria-hidden="true" className="text-primary" />
              {t.aiNote}
            </p>
            <h2 id="ai-title" className="mt-5 text-2xl font-semibold text-foreground sm:text-3xl">
              {t.aiTitle}
            </h2>
            <p className="mt-4 max-w-[56ch] text-foreground">{t.aiBody}</p>
            <ol className="mt-6 flex flex-col gap-3 border-t border-primary/20 pt-5">
              {t.aiPoints.map((point, index) => (
                <li key={point} className="grid grid-cols-[2rem_1fr] items-baseline gap-x-2">
                  <span
                    aria-hidden="true"
                    className="font-serif text-xl leading-none text-primary tabular-nums"
                  >
                    {index + 1}
                  </span>
                  <span className="text-foreground">{point}</span>
                </li>
              ))}
            </ol>
            <div className="mt-6 flex flex-col gap-2 sm:flex-row sm:items-center sm:gap-4">
              <Button asChild variant="secondary" className="w-fit">
                <Link to="/tro-giang">
                  {t.aiCta}
                  <ArrowRightIcon aria-hidden="true" />
                </Link>
              </Button>
              <p className="text-sm text-muted-foreground">{t.aiCtaNote}</p>
            </div>
          </div>
          <div className="flex justify-center md:col-span-5">
            <div className="w-full max-w-sm rounded-card border border-border bg-surface bg-ruled p-6">
              <NotebookIllustration />
            </div>
          </div>
        </div>
      </section>
    </>
  )
}
