import { FadersHorizontalIcon, MagnifyingGlassIcon, XIcon } from '@phosphor-icons/react'
import { useMemo, useRef, useState, type FormEvent } from 'react'
import { Link, useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Pagination } from '@/components/Pagination'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetTitle,
} from '@/components/ui/sheet'
import { useGradeLevels, useSubjects } from '@/features/catalog/queries'
import { formatDecimal, formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { FilterPanel } from '../components/FilterPanel'
import { SortSelect } from '../components/SortSelect'
import { TutorCard, TutorCardSkeleton } from '../components/TutorCard'
import { useTutorSearch } from '../queries'
import {
  clearFilters,
  countActiveFilters,
  PAGE_SIZE,
  parseFilters,
  toApiQuery,
  updateFilters,
  writeFilters,
  type TutorFilters,
} from '../searchParams'

const t = strings.public.search

function KeywordForm({ value, onSubmit }: { value?: string; onSubmit: (q?: string) => void }) {
  const [draft, setDraft] = useState(value ?? '')
  const [prev, setPrev] = useState(value)
  if (prev !== value) {
    setPrev(value)
    setDraft(value ?? '')
  }
  const submit = (e: FormEvent) => {
    e.preventDefault()
    onSubmit(draft.trim() || undefined)
  }
  return (
    <form
      role="search"
      onSubmit={submit}
      className="flex min-w-0 flex-1 gap-2 sm:w-80 sm:flex-none"
    >
      <label htmlFor="tutor-keyword" className="sr-only">
        {t.keyword}
      </label>
      <div className="relative min-w-0 flex-1">
        <MagnifyingGlassIcon
          size={20}
          aria-hidden="true"
          className="pointer-events-none absolute top-1/2 left-3 -translate-y-1/2 text-muted-foreground"
        />
        <Input
          id="tutor-keyword"
          type="search"
          value={draft}
          maxLength={100}
          placeholder={t.keyword}
          onChange={(e) => setDraft(e.target.value)}
          className="pl-10"
        />
      </div>
      <Button type="submit" variant="secondary">
        {t.keywordSubmit}
      </Button>
    </form>
  )
}

interface Chip {
  key: string
  label: string
  patch: Partial<TutorFilters>
}

/** Trang tìm gia sư (thiết kế §4.2): bộ lọc đồng bộ URL, danh sách 1 cột, phân trang. */
export function SearchPage() {
  const [params, setParams] = useSearchParams()
  const filters = useMemo(() => parseFilters(params), [params])
  const subjects = useSubjects()
  const grades = useGradeLevels()
  const resultsRef = useRef<HTMLDivElement>(null)

  const needsCatalog = Boolean(filters.subject || filters.grade)
  const catalogReady = !needsCatalog || (subjects.isSuccess && grades.isSuccess)
  const catalog = { subjects: subjects.data, grades: grades.data }
  const search = useTutorSearch(toApiQuery(filters, catalog), catalogReady)

  const [sheetOpen, setSheetOpen] = useState(false)
  const [draft, setDraft] = useState<TutorFilters>(filters)
  const draftSearch = useTutorSearch(toApiQuery(draft, catalog), sheetOpen && catalogReady)

  const apply = (next: TutorFilters) => setParams(writeFilters(next))
  const change = (patch: Partial<TutorFilters>) => apply(updateFilters(filters, patch))
  const activeCount = countActiveFilters(filters)

  const chips: Chip[] = []
  const subjectName = subjects.data?.find((s) => s.slug === filters.subject)?.name
  const gradeName = grades.data?.find((g) => g.slug === filters.grade)?.name
  if (subjectName) chips.push({ key: 'subject', label: subjectName, patch: { subject: undefined } })
  if (gradeName) chips.push({ key: 'grade', label: gradeName, patch: { grade: undefined } })
  if (filters.minRate !== undefined || filters.maxRate !== undefined) {
    chips.push({
      key: 'price',
      label: `${filters.minRate !== undefined ? formatVnd(filters.minRate) : '0'} – ${
        filters.maxRate !== undefined ? formatVnd(filters.maxRate) : '∞'
      }`,
      patch: { minRate: undefined, maxRate: undefined },
    })
  }
  if (filters.minRating !== undefined) {
    chips.push({
      key: 'rating',
      label: format(t.ratingAtLeast, { stars: formatDecimal(filters.minRating) }),
      patch: { minRating: undefined },
    })
  }
  if (filters.mode) {
    chips.push({
      key: 'mode',
      label: strings.public.modes[filters.mode],
      patch: { mode: undefined },
    })
  }
  if (filters.area) chips.push({ key: 'area', label: filters.area, patch: { area: undefined } })

  const catalogError = needsCatalog ? (subjects.error ?? grades.error) : null
  const error = search.error ?? catalogError
  const data = search.data
  const showSkeleton = !error && (!catalogReady || search.isPending)

  let results
  if (error) {
    results = (
      <ErrorState
        error={error}
        title={t.errorTitle}
        onRetry={() => {
          if (catalogError) {
            void subjects.refetch()
            void grades.refetch()
          }
          void search.refetch()
        }}
      />
    )
  } else if (showSkeleton || !data) {
    results = (
      <div role="status" aria-live="polite" className="flex flex-col gap-4">
        <span className="sr-only">{t.loading}</span>
        {[0, 1, 2, 3].map((i) => (
          <TutorCardSkeleton key={i} />
        ))}
      </div>
    )
  } else if (data.items.length === 0) {
    results = (
      <EmptyState
        title={t.emptyTitle}
        description={t.emptyBody}
        action={
          activeCount > 0 || filters.q ? (
            <Button
              variant="secondary"
              onClick={() => apply(clearFilters({ ...filters, q: undefined }))}
            >
              {t.clear}
            </Button>
          ) : undefined
        }
      />
    )
  } else {
    results = (
      <div className="flex flex-col gap-6">
        <ul
          aria-label={t.results}
          aria-busy={search.isFetching || undefined}
          className="flex flex-col gap-4 transition-opacity duration-200 ease-standard data-[stale=true]:opacity-60"
          data-stale={search.isPlaceholderData || undefined}
        >
          {data.items.map((tutor) => (
            <li key={tutor.id}>
              <TutorCard tutor={tutor} />
            </li>
          ))}
        </ul>
        <Pagination
          page={Number(data.page)}
          pageSize={Number(data.pageSize) || PAGE_SIZE}
          totalCount={Number(data.totalCount)}
          onPageChange={(page) => {
            apply(updateFilters(filters, { page }))
            resultsRef.current?.scrollIntoView({ block: 'start' })
          }}
        />
      </div>
    )
  }

  const total = data ? Number(data.totalCount) : undefined

  return (
    <div className="mx-auto flex max-w-6xl flex-col gap-8 px-4 py-8 sm:px-6 md:py-12 lg:px-8">
      <PageHeader
        title={t.title}
        description={
          <>
            {t.description}{' '}
            <Link
              to="/tim-gia-su/goi-y"
              className="font-medium text-primary underline-offset-4 hover:underline"
            >
              {strings.ai.match.entry}
            </Link>
          </>
        }
        actions={
          <div className="hidden items-center gap-3 lg:flex">
            <KeywordForm value={filters.q} onSubmit={(q) => change({ q })} />
            <SortSelect value={filters.sort} onChange={(sort) => change({ sort })} />
          </div>
        }
      />

      {/* < 1024px: ô tìm + nút Bộ lọc (Sheet dưới) + sắp xếp */}
      <div className="flex flex-col gap-3 lg:hidden">
        <KeywordForm value={filters.q} onSubmit={(q) => change({ q })} />
        <div className="flex gap-2">
          <Button
            variant="secondary"
            className="shrink-0"
            onClick={() => {
              setDraft(filters)
              setSheetOpen(true)
            }}
          >
            <FadersHorizontalIcon aria-hidden="true" />
            {activeCount > 0 ? format(t.filtersCount, { count: activeCount }) : t.filters}
          </Button>
          <SortSelect
            value={filters.sort}
            onChange={(sort) => change({ sort })}
            className="min-w-0 flex-1"
          />
        </div>
      </div>

      <div className="grid gap-8 lg:grid-cols-12">
        <aside aria-labelledby="filters-title" className="hidden lg:col-span-3 lg:block">
          <div className="sticky top-6 flex flex-col gap-5">
            <h2
              id="filters-title"
              className="font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase"
            >
              {t.filters}
            </h2>
            <FilterPanel
              value={filters}
              onChange={change}
              subjects={subjects.data ?? []}
              grades={grades.data ?? []}
            />
          </div>
        </aside>

        <section
          ref={resultsRef}
          aria-labelledby="results-title"
          className="flex scroll-mt-6 flex-col gap-4 lg:col-span-9"
        >
          <div className="flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-center sm:justify-between">
            <h2
              id="results-title"
              aria-live="polite"
              // Không dùng tabular-nums: tính năng tnum của Lora đổi cả khoảng trắng sang bề rộng chữ số
              // nên chữ trong tiêu đề bị giãn ("12  gia  sư").
              className="text-xl font-semibold text-foreground"
            >
              {total !== undefined && !error ? format(t.resultCount, { count: total }) : t.results}
            </h2>
            {chips.length > 0 && (
              <ul className="flex flex-wrap items-center gap-2">
                {chips.map((c) => (
                  <li key={c.key}>
                    <button
                      type="button"
                      onClick={() => change(c.patch)}
                      aria-label={format(t.removeChip, { label: c.label })}
                      className="inline-flex min-h-9 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-sm text-foreground transition-colors hover:border-primary focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none max-md:min-h-11"
                    >
                      {c.label}
                      <XIcon size={14} aria-hidden="true" />
                    </button>
                  </li>
                ))}
                <li>
                  <Button variant="link" size="sm" onClick={() => apply(clearFilters(filters))}>
                    {t.clear}
                  </Button>
                </li>
              </ul>
            )}
          </div>
          {results}
        </section>
      </div>

      <Sheet open={sheetOpen} onOpenChange={setSheetOpen}>
        <SheetContent side="bottom" className="max-h-[90dvh] gap-0 rounded-t-card p-0">
          <div className="flex h-14 shrink-0 items-center border-b border-border px-4">
            <SheetTitle className="text-lg">{t.filters}</SheetTitle>
            <SheetDescription className="sr-only">{t.description}</SheetDescription>
          </div>
          <div className="overflow-y-auto px-4 py-5">
            <FilterPanel
              value={draft}
              onChange={(patch) => setDraft((d) => updateFilters(d, patch))}
              subjects={subjects.data ?? []}
              grades={grades.data ?? []}
            />
          </div>
          <SheetFooter className="flex-row border-t border-border pb-[max(1rem,env(safe-area-inset-bottom))]">
            <Button
              variant="secondary"
              onClick={() => setDraft((d) => clearFilters(d))}
              className="flex-1"
            >
              {t.clear}
            </Button>
            <Button
              className="flex-[2]"
              onClick={() => {
                apply(draft)
                setSheetOpen(false)
              }}
            >
              {draftSearch.data
                ? format(t.showResults, { count: Number(draftSearch.data.totalCount) })
                : t.showResultsUnknown}
            </Button>
          </SheetFooter>
        </SheetContent>
      </Sheet>
    </div>
  )
}
