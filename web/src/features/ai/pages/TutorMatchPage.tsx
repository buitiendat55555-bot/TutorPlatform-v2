import { zodResolver } from '@hookform/resolvers/zod'
import { CheckIcon } from '@phosphor-icons/react'
import { useForm, useWatch } from 'react-hook-form'
import { Link } from 'react-router'

import { getErrorMessage } from '@/api/problem'
import { EmptyState } from '@/components/EmptyState'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Textarea } from '@/components/ui/textarea'
import { useGradeLevels, useSubjects } from '@/features/catalog/queries'
import { TutorCard, TutorCardSkeleton } from '@/features/tutors/components/TutorCard'
import { writeFilters, type TutorFilters } from '@/features/tutors/searchParams'
import { formatVnd } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { TutorNeedFilters } from '../api'
import { AiUnavailableBanner, LocalBadge } from '../components/AiStatusParts'
import { useAiStatus, useRecommendTutors } from '../queries'
import { matchSchema, type MatchValues } from '../schemas'

const t = strings.ai.match

function FilterChips({ filters }: { filters: TutorNeedFilters }) {
  const chips = [
    filters.subject,
    filters.gradeLevel,
    filters.mode ? t.filterModes[filters.mode] : null,
    filters.maxHourlyRate ? format(t.maxRate, { rate: formatVnd(filters.maxHourlyRate) }) : null,
    filters.area,
  ].filter((c): c is string => !!c)
  if (chips.length === 0) return null
  return (
    <div className="flex flex-wrap items-center gap-2">
      <span className="text-sm text-muted-foreground">{t.understood}</span>
      <ul className="flex flex-wrap gap-2">
        {chips.map((c) => (
          <li
            key={c}
            className="rounded-control border border-border bg-surface px-2.5 py-1 text-sm text-foreground tabular-nums"
          >
            {c}
          </li>
        ))}
      </ul>
    </div>
  )
}

/** Bộ lọc đã áp dụng ⇒ link `/tim-gia-su?…` để người dùng chỉnh tiếp bằng bộ lọc thường. */
function useDetailedSearchHref(filters: TutorNeedFilters | undefined): string {
  const subjects = useSubjects()
  const grades = useGradeLevels()
  if (!filters) return '/tim-gia-su'
  const f: TutorFilters = {
    sort: 'rating',
    page: 1,
    subject: subjects.data?.find((s) => s.id === filters.subjectId)?.slug,
    grade: grades.data?.find((g) => g.id === filters.gradeLevelId)?.slug,
    maxRate: filters.maxHourlyRate ? Number(filters.maxHourlyRate) : undefined,
    mode: filters.mode === 'Online' || filters.mode === 'Offline' ? filters.mode : undefined,
    area: filters.area ?? undefined,
  }
  const qs = writeFilters(f).toString()
  return qs ? `/tim-gia-su?${qs}` : '/tim-gia-su'
}

/**
 * Gợi ý gia sư `/tim-gia-su/goi-y` (thiết kế §2.8): mô tả nhu cầu ⇒ bộ lọc trích được (chip) +
 * tối đa 5 thẻ gia sư kèm "Phù hợp vì…" dựng từ dữ liệu. AI tắt ⇒ banner + nút bộ lọc thường.
 */
export function TutorMatchPage() {
  const status = useAiStatus()
  const recommend = useRecommendTutors()
  const form = useForm<MatchValues>({
    resolver: zodResolver(matchSchema),
    defaultValues: { need: '' },
  })
  const need = useWatch({ control: form.control, name: 'need' })
  const result = recommend.data
  const detailedHref = useDetailedSearchHref(result?.filters)
  const locked = !!status.data && !status.data.available

  return (
    <div className="flex flex-col gap-6">
      <PageHeader title={t.title} description={t.description} actions={<LocalBadge />} />
      <AiUnavailableBanner
        status={status.data}
        onRecheck={() => void status.refetch()}
        extra={
          <Button asChild variant="secondary" size="sm">
            <Link to="/tim-gia-su">{strings.ai.unavailable.matchFallback}</Link>
          </Button>
        }
      />

      <form
        noValidate
        className="flex max-w-3xl flex-col gap-3 rounded-card border border-border bg-surface p-4 md:p-5"
        onSubmit={form.handleSubmit((v) => recommend.mutate(v.need))}
      >
        <FormField
          label={t.label}
          error={form.formState.errors.need?.message}
          labelAside={
            <span className="text-xs text-muted-foreground tabular-nums">
              {format(t.counter, { count: need.length })}
            </span>
          }
        >
          <Textarea
            rows={3}
            maxLength={500}
            placeholder={t.placeholder}
            {...form.register('need')}
          />
        </FormField>
        <Button type="submit" className="self-end" disabled={locked || recommend.isPending}>
          {recommend.isPending ? t.working : t.submit}
        </Button>
      </form>

      {recommend.isError && (
        <InlineAlert className="max-w-3xl">{getErrorMessage(recommend.error)}</InlineAlert>
      )}

      {recommend.isPending && (
        <div role="status" className="grid gap-4">
          <span className="sr-only">{t.working}</span>
          <TutorCardSkeleton />
          <TutorCardSkeleton />
        </div>
      )}

      {result && !recommend.isPending && (
        <section aria-label={t.results} className="flex flex-col gap-4">
          <FilterChips filters={result.filters} />
          {result.items.length === 0 ? (
            <EmptyState
              title={t.noResultTitle}
              description={t.noResultBody}
              action={
                <Button asChild variant="secondary">
                  <Link to={detailedHref}>{t.detailed}</Link>
                </Button>
              }
            />
          ) : (
            <ul className="grid gap-4">
              {result.items.map((r) => (
                <li key={r.tutor.id} className="flex flex-col gap-2">
                  <TutorCard tutor={r.tutor} />
                  {r.matchReasons.length > 0 && (
                    <p className="flex flex-wrap items-start gap-x-2 gap-y-1 px-1 text-sm text-muted-foreground">
                      <CheckIcon size={16} aria-hidden="true" className="mt-0.5 shrink-0" />
                      <span className="text-foreground">{t.reasons}</span>
                      <span>{r.matchReasons.join(' · ')}</span>
                    </p>
                  )}
                </li>
              ))}
            </ul>
          )}
          {result.items.length > 0 && (
            <p className="text-sm text-muted-foreground">
              {t.notSatisfied}{' '}
              <Link
                to={detailedHref}
                className="font-medium text-primary underline-offset-4 hover:underline"
              >
                {t.detailed}
              </Link>
            </p>
          )}
        </section>
      )}
    </div>
  )
}
