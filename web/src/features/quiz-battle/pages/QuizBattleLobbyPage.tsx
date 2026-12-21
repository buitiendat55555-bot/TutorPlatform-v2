import { zodResolver } from '@hookform/resolvers/zod'
import { LightningIcon, PlusIcon, SignInIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { Leaderboard } from '../components/Leaderboard'
import { MatchHistory } from '../components/MatchHistory'
import { matchPath } from '../paths'
import { useBattleSubjects, useCreateMatch, useJoinMatch, useQuickMatch } from '../queries'
import { joinCodeSchema, type JoinCodeInput } from '../schemas'
import type { MatchTicket } from '../types'

const t = strings.quizBattle
const l = t.lobby
/** Giá trị radio cho "Trộn mọi môn" (`subjectKey: null`). */
const MIXED = ''
/** Mặc định của backend (`QuizBattle:QuestionCount`, `QuestionSeconds`). */
const QUESTIONS = 5
const SECONDS = 20

/** Mã lỗi khi vào bằng mã ⇒ hiện ngay dưới ô mã. */
const CODE_ERRORS = new Set([
  'quiz_battle.match_not_found',
  'quiz_battle.match_unavailable',
  'quiz_battle.match_full',
  'quiz_battle.cannot_join_own',
  'validation_failed',
])

function SubjectPicker({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const subjects = useBattleSubjects()
  const options = [
    { key: MIXED, name: l.mixed, count: null as number | null },
    ...(subjects.data ?? []).map((s) => ({
      key: s.key,
      name: s.name,
      count: Number(s.questionCount),
    })),
  ]
  return (
    <fieldset className="flex flex-col gap-3">
      <legend className="mb-3 text-sm font-medium text-foreground">{l.subjectLegend}</legend>
      <div className="flex flex-wrap gap-2">
        {options.map((o) => {
          const checked = value === o.key
          return (
            <label
              key={o.key || 'mixed'}
              className={cn(
                'inline-flex min-h-11 cursor-pointer items-center gap-2 rounded-control border px-3 text-sm transition-colors duration-150 ease-standard md:min-h-9',
                'has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-primary/40',
                checked
                  ? 'border-primary bg-primary text-primary-foreground'
                  : 'border-border bg-surface text-foreground hover:border-primary',
              )}
            >
              <input
                type="radio"
                name="qb-subject"
                value={o.key}
                checked={checked}
                onChange={() => onChange(o.key)}
                className="sr-only"
              />
              {o.name}
              {o.count !== null && (
                <span
                  className={cn(
                    'text-xs tabular-nums',
                    checked ? 'text-primary-foreground/80' : 'text-muted-foreground',
                  )}
                >
                  {format(l.questionCount, { count: o.count })}
                </span>
              )}
            </label>
          )
        })}
        {subjects.isPending && (
          <span role="status" className="inline-flex items-center">
            <span className="sr-only">{l.subjectsLoading}</span>
            <Skeleton className="h-9 w-24 rounded-control" />
          </span>
        )}
      </div>
      {subjects.isError && (
        <p className="text-sm text-danger">
          {l.subjectsError}.{' '}
          <button
            type="button"
            onClick={() => void subjects.refetch()}
            className="font-medium text-primary underline-offset-4 hover:underline"
          >
            {strings.common.actions.retry}
          </button>
        </p>
      )}
      {subjects.isSuccess && subjects.data.length === 0 && (
        <p className="text-sm text-muted-foreground">{l.noSubjects}</p>
      )}
    </fieldset>
  )
}

function JoinByCode({ onJoined }: { onJoined: (ticket: MatchTicket) => void }) {
  const join = useJoinMatch()
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<JoinCodeInput, unknown, { code: string }>({
    resolver: zodResolver(joinCodeSchema),
    defaultValues: { code: '' },
  })
  const submit = handleSubmit(({ code }) =>
    join.mutate(code, {
      onSuccess: onJoined,
      onError: (error) => {
        const code = isApiError(error) ? error.code : undefined
        if (code && CODE_ERRORS.has(code))
          setError(
            'code',
            { type: 'server', message: getErrorMessage(error) },
            { shouldFocus: true },
          )
      },
    }),
  )
  const generic =
    join.isError && !(isApiError(join.error) && join.error.code && CODE_ERRORS.has(join.error.code))
  return (
    <form noValidate onSubmit={submit} className="flex flex-col gap-3" aria-labelledby="qb-join">
      <h2 id="qb-join" className="font-display text-xl font-extrabold text-foreground">
        {l.joinTitle}
      </h2>
      {generic && <InlineAlert>{getErrorMessage(join.error)}</InlineAlert>}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-start">
        <FormField
          label={l.codeLabel}
          error={errors.code?.message}
          hint={l.codeHint}
          className="flex-1"
        >
          <Input
            autoComplete="off"
            autoCapitalize="characters"
            spellCheck={false}
            maxLength={8}
            placeholder={l.codePlaceholder}
            className="text-lg tracking-[0.2em] uppercase tabular-nums placeholder:tracking-normal placeholder:normal-case"
            {...register('code')}
          />
        </FormField>
        <Button type="submit" variant="secondary" disabled={join.isPending} className="sm:mt-7">
          <SignInIcon aria-hidden="true" />
          {join.isPending ? l.joining : l.join}
        </Button>
      </div>
    </form>
  )
}

/**
 * Sảnh Đấu trí `/dau-tri` (học viên): chọn môn → tạo phòng riêng (nhận mã) hoặc ghép nhanh; vào
 * bằng mã; lịch sử trận; bảng xếp hạng tuần/tất cả. Mọi lối vào đều chuyển sang màn trận.
 */
export function QuizBattleLobbyPage() {
  const navigate = useNavigate()
  const subjects = useBattleSubjects()
  const [subject, setSubject] = useState<string>(MIXED)
  const create = useCreateMatch()
  const quick = useQuickMatch()
  const pending = create.isPending || quick.isPending
  const startError = create.error ?? quick.error

  const go = (ticket: MatchTicket, isQuick = false) =>
    navigate(matchPath(ticket.matchId), { state: isQuick ? { quick: true } : null })
  const key = subject === MIXED ? null : subject

  const onCreate = () => {
    quick.reset()
    create.mutate(key, { onSuccess: (ticket) => go(ticket) })
  }
  const onQuick = () => {
    create.reset()
    quick.mutate(key, { onSuccess: (ticket) => go(ticket, true) })
  }

  const subjectName = (k: string | null) =>
    k === null ? l.mixed : (subjects.data?.find((s) => s.key === k)?.name ?? k)

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        title={t.title}
        description={format(t.description, { count: QUESTIONS, seconds: SECONDS })}
      />

      <div className="grid gap-8 lg:grid-cols-[minmax(0,7fr)_minmax(0,5fr)] lg:items-start">
        <div className="flex flex-col gap-8">
          <section
            aria-label={l.create}
            className="flex flex-col gap-6 rounded-card border border-border bg-surface p-5 md:p-6"
          >
            <SubjectPicker value={subject} onChange={setSubject} />
            {startError && <InlineAlert>{getErrorMessage(startError)}</InlineAlert>}
            <div className="grid gap-4 sm:grid-cols-2">
              <div className="flex flex-col gap-2">
                <Button size="lg" onClick={onCreate} disabled={pending}>
                  <PlusIcon aria-hidden="true" />
                  {create.isPending ? l.creating : l.create}
                </Button>
                <p className="text-sm text-muted-foreground">{l.createHint}</p>
              </div>
              <div className="flex flex-col gap-2">
                <Button size="lg" variant="secondary" onClick={onQuick} disabled={pending}>
                  <LightningIcon aria-hidden="true" />
                  {quick.isPending ? l.quicking : l.quick}
                </Button>
                <p className="text-sm text-muted-foreground">{l.quickHint}</p>
              </div>
            </div>
            <div className="border-t border-border pt-6">
              <JoinByCode onJoined={(ticket) => go(ticket)} />
            </div>
          </section>
          <MatchHistory subjectName={subjectName} />
        </div>

        <div className="flex flex-col gap-6">
          <Leaderboard />
          <section
            aria-labelledby="qb-rules"
            className="rounded-card border border-border bg-background p-5"
          >
            <h2 id="qb-rules" className="font-sans text-base font-semibold text-foreground">
              {t.rules.title}
            </h2>
            <ul className="mt-2 flex list-disc flex-col gap-1 pl-5 text-sm text-muted-foreground">
              <li>{t.rules.correct}</li>
              <li>{t.rules.wrong}</li>
              <li>{t.rules.xp}</li>
            </ul>
          </section>
        </div>
      </div>
    </div>
  )
}
