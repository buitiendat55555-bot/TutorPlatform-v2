import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'

import { getErrorMessage } from '@/api/problem'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { NativeSelect } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { useSubjects } from '@/features/catalog/queries'
import { format, strings } from '@/lib/i18n/vi'

import { AiUnavailableBanner } from '../components/AiStatusParts'
import { StudyPlanView } from '../components/StudyViews'
import { useAiStatus, useCreateStudyPlan, useStudyItem, useStudyItems } from '../queries'
import { planSchema, type PlanValues } from '../schemas'

const t = strings.ai.plan

function LatestPlan({ id }: { id: string }) {
  const item = useStudyItem(id)
  if (item.isPending) return <Skeleton className="h-64 w-full max-w-3xl rounded-card" />
  if (item.isError) return <ErrorState error={item.error} onRetry={() => item.refetch()} />
  if (!item.data.studyPlan) return null
  return (
    <section className="flex max-w-3xl flex-col gap-3">
      <h2 className="text-xl font-semibold text-foreground">{item.data.title}</h2>
      <StudyPlanView id={item.data.id} plan={item.data.studyPlan} createdAt={item.data.createdAt} />
    </section>
  )
}

/** Kế hoạch học tập `/tro-giang/ke-hoach` (thiết kế §2.7): form mục tiêu + kế hoạch mới nhất. */
export function StudyPlanPage() {
  const status = useAiStatus()
  const subjects = useSubjects()
  const plans = useStudyItems({ kind: 'StudyPlan' })
  const create = useCreateStudyPlan()
  // Huỷ = ngắt kết nối (server dừng sinh). Giữ trong state, chỉ đọc trong trình xử lý sự kiện.
  const [controller, setController] = useState<AbortController | null>(null)
  const form = useForm<PlanValues>({
    resolver: zodResolver(planSchema),
    defaultValues: { goal: '', subjectId: '', weeks: 4, hoursPerWeek: 6 },
  })
  const locked = !!status.data && !status.data.available
  const latest = create.data?.id ?? plans.data?.items[0]?.id

  const submit = form.handleSubmit((values) => {
    const next = new AbortController()
    setController(next)
    create.mutate({
      input: {
        goal: values.goal,
        weeks: values.weeks,
        hoursPerWeek: values.hoursPerWeek,
        subjectId: values.subjectId || undefined,
      },
      signal: next.signal,
    })
  })

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        eyebrow={
          <Link to="/tro-giang" className="hover:text-foreground">
            ← {strings.ai.assistant.title}
          </Link>
        }
        title={t.title}
        description={t.description}
      />
      <AiUnavailableBanner status={status.data} onRecheck={() => void status.refetch()} />

      <form
        noValidate
        className="grid gap-4 rounded-card border border-border bg-surface p-5 md:grid-cols-[minmax(0,2fr)_repeat(3,minmax(0,1fr))_auto] md:items-end"
        onSubmit={submit}
      >
        <FormField label={t.goal} error={form.formState.errors.goal?.message}>
          <Input maxLength={500} placeholder={t.goalPlaceholder} {...form.register('goal')} />
        </FormField>
        <FormField label={t.subject}>
          <NativeSelect {...form.register('subjectId')}>
            <option value="">{t.anySubject}</option>
            {subjects.data?.map((s) => (
              <option key={s.id} value={s.id}>
                {s.name}
              </option>
            ))}
          </NativeSelect>
        </FormField>
        <FormField label={t.weeks}>
          <NativeSelect {...form.register('weeks', { valueAsNumber: true })}>
            {[1, 2, 3, 4, 6, 8, 12].map((w) => (
              <option key={w} value={w}>
                {format(t.weeksOption, { count: w })}
              </option>
            ))}
          </NativeSelect>
        </FormField>
        <FormField label={t.hours}>
          <NativeSelect {...form.register('hoursPerWeek', { valueAsNumber: true })}>
            {[2, 4, 6, 8, 10, 15, 20].map((h) => (
              <option key={h} value={h}>
                {format(t.hoursOption, { count: h })}
              </option>
            ))}
          </NativeSelect>
        </FormField>
        {create.isPending ? (
          <Button type="button" variant="secondary" onClick={() => controller?.abort()}>
            {strings.ai.study.generate.cancel}
          </Button>
        ) : (
          <Button type="submit" disabled={locked}>
            {latest ? t.regenerate : t.submit}
          </Button>
        )}
      </form>

      {create.isError && <InlineAlert>{getErrorMessage(create.error)}</InlineAlert>}

      {create.isPending ? (
        <div role="status" className="flex max-w-3xl flex-col gap-4">
          <p className="text-sm text-muted-foreground">{t.working}</p>
          {[0, 1, 2].map((i) => (
            <div key={i} className="flex flex-col gap-2 border-l-2 border-border pl-4">
              <Skeleton className="h-4 w-1/2" />
              <Skeleton className="h-4 w-4/5" />
              <Skeleton className="h-4 w-3/5" />
            </div>
          ))}
        </div>
      ) : plans.isPending && !create.data ? (
        <Skeleton className="h-64 w-full max-w-3xl rounded-card" />
      ) : plans.isError && !create.data ? (
        <ErrorState error={plans.error} onRetry={() => plans.refetch()} />
      ) : latest ? (
        <LatestPlan key={latest} id={latest} />
      ) : (
        <EmptyState title={t.emptyTitle} description={t.emptyBody} />
      )}
    </div>
  )
}
