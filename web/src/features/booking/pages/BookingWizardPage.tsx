import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeftIcon, WarningCircleIcon } from '@phosphor-icons/react'
import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { Controller, useForm, useWatch } from 'react-hook-form'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router'

import { getErrorMessage, isApiError } from '@/api/problem'
import { NotFoundPage } from '@/app/NotFoundPage'
import { ErrorState } from '@/components/ErrorState'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Checkbox } from '@/components/ui/checkbox'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'
import { Skeleton } from '@/components/ui/skeleton'
import { usePolicy } from '@/features/config/policy'
import { CouponField, isCouponErrorCode, type AppliedCoupon } from '@/features/coupons'
import { useTutor, type TutorProfile } from '@/features/tutors/queries'
import { cn } from '@/lib/cn'
import { formatDecimal, formatLongDate, formatTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { BookingSummary } from '../components/BookingSummary'
import { Stepper } from '../components/Stepper'
import { WeekSlotPicker } from '../components/WeekSlotPicker'
import { bookingTotal, formatSlot } from '../format'
import { useCreateBooking } from '../queries'
import {
  subjectStepSchema,
  timeStepSchema,
  type SubjectStepValues,
  type TimeStepValues,
} from '../schemas'
import { DURATIONS, MAX_WEEKS, sessionStarts } from '../slots'

const t = strings.booking.wizard
type Mode = 'Online' | 'Offline'
type Step = 1 | 2 | 3

/** Trạng thái wizard nằm trên URL (thiết kế §3.2): quay lại/tải lại không mất lựa chọn. */
interface WizardState {
  step: Step
  subjectKey?: string
  mode?: Mode
  duration: number
  weeks: number
  startsAt?: string
}

const P = {
  step: 'buoc',
  subject: 'mon',
  mode: 'hinh-thuc',
  duration: 'thoi-luong',
  weeks: 'so-tuan',
  start: 'bat-dau',
} as const

function readState(params: URLSearchParams): WizardState {
  const step = Number(params.get(P.step))
  const mode = params.get(P.mode)
  const duration = Number(params.get(P.duration))
  const weeks = Number(params.get(P.weeks))
  const start = params.get(P.start)
  return {
    step: step === 2 || step === 3 ? step : 1,
    subjectKey: params.get(P.subject) ?? undefined,
    mode: mode === 'Online' || mode === 'Offline' ? mode : undefined,
    duration: (DURATIONS as readonly number[]).includes(duration) ? duration : 90,
    weeks: Number.isInteger(weeks) && weeks >= 1 && weeks <= MAX_WEEKS ? weeks : 1,
    startsAt: start && !Number.isNaN(Date.parse(start)) ? start : undefined,
  }
}

function writeState(s: WizardState): URLSearchParams {
  const out = new URLSearchParams()
  out.set(P.step, String(s.step))
  if (s.subjectKey) out.set(P.subject, s.subjectKey)
  if (s.mode) out.set(P.mode, s.mode)
  out.set(P.duration, String(s.duration))
  if (s.weeks > 1) out.set(P.weeks, String(s.weeks))
  if (s.startsAt) out.set(P.start, s.startsAt)
  return out
}

function allowedModes(tutor: TutorProfile): Mode[] {
  if (tutor.teachingMode === 'Both') return ['Online', 'Offline']
  return [tutor.teachingMode]
}

function subjectNames(tutor: TutorProfile, key?: string) {
  const [sid, gid] = key?.split(':') ?? []
  const s = tutor.subjects.find((x) => x.subjectId === sid && x.gradeLevelId === gid)
  return s ? { subjectName: s.subjectName, gradeName: s.gradeLevelName } : {}
}

const cardClass =
  'flex cursor-pointer items-start gap-3 rounded-card border border-border bg-surface p-4 transition-colors hover:border-primary has-[[data-state=checked]]:border-2 has-[[data-state=checked]]:border-primary has-[[data-state=checked]]:bg-primary-soft has-[[data-state=checked]]:p-[15px]'

/** Thanh hành động của bước: dính đáy trên mobile (trên thanh điều hướng dưới), tĩnh từ md. */
function StepActions({
  summary,
  onBack,
  primary,
}: {
  summary: ReactNode
  onBack?: () => void
  primary: ReactNode
}) {
  return (
    <div className="sticky bottom-[calc(4rem+env(safe-area-inset-bottom))] z-20 -mx-4 flex items-center gap-3 border-t border-border bg-surface px-4 py-3 sm:-mx-6 sm:px-6 md:static md:mx-0 md:mt-2 md:border-0 md:bg-transparent md:p-0">
      {summary ? <div className="min-w-0 flex-1 text-sm md:hidden">{summary}</div> : null}
      {onBack && (
        <Button type="button" variant="secondary" onClick={onBack} className="max-md:px-3">
          <ArrowLeftIcon aria-hidden="true" className="md:hidden" />
          <span className="max-md:sr-only">{strings.common.actions.back}</span>
        </Button>
      )}
      <div
        className={
          summary
            ? 'md:ml-auto'
            : 'flex-1 md:ml-auto md:flex-none [&>button]:w-full md:[&>button]:w-auto'
        }
      >
        {primary}
      </div>
    </div>
  )
}

function SubjectStep({
  tutor,
  state,
  onNext,
  mobileSummary,
}: {
  tutor: TutorProfile
  state: WizardState
  onNext: (v: SubjectStepValues) => void
  mobileSummary: ReactNode
}) {
  const id = useId()
  const modes = allowedModes(tutor)
  const form = useForm<SubjectStepValues>({
    resolver: zodResolver(subjectStepSchema),
    defaultValues: {
      subjectKey:
        state.subjectKey ??
        (tutor.subjects.length === 1
          ? `${tutor.subjects[0]!.subjectId}:${tutor.subjects[0]!.gradeLevelId}`
          : ''),
      mode: state.mode ?? (modes.length === 1 ? modes[0] : undefined),
    },
  })
  const errors = form.formState.errors

  return (
    <form
      id={`${id}-form`}
      noValidate
      onSubmit={form.handleSubmit(onNext)}
      className="flex flex-col gap-8"
    >
      <fieldset aria-describedby={errors.subjectKey ? `${id}-subject-error` : undefined}>
        <legend className="mb-3 font-display text-xl font-extrabold text-foreground">
          {t.subjectLegend}
        </legend>
        <Controller
          control={form.control}
          name="subjectKey"
          render={({ field }) => (
            <RadioGroup
              value={field.value}
              onValueChange={field.onChange}
              aria-invalid={errors.subjectKey ? true : undefined}
              className="grid gap-3 sm:grid-cols-2"
            >
              {tutor.subjects.map((s) => {
                const key = `${s.subjectId}:${s.gradeLevelId}`
                return (
                  <Label key={key} htmlFor={`${id}-${key}`} className={cardClass}>
                    <RadioGroupItem id={`${id}-${key}`} value={key} className="mt-0.5" />
                    <span className="flex flex-col">
                      <span className="font-semibold text-foreground">{s.subjectName}</span>
                      <span className="text-sm font-normal text-muted-foreground">
                        {s.gradeLevelName}
                      </span>
                    </span>
                  </Label>
                )
              })}
            </RadioGroup>
          )}
        />
        {errors.subjectKey && (
          <p id={`${id}-subject-error`} className="mt-2 text-sm text-danger">
            {errors.subjectKey.message}
          </p>
        )}
      </fieldset>

      <fieldset aria-describedby={errors.mode ? `${id}-mode-error` : undefined}>
        <legend className="mb-3 font-display text-xl font-extrabold text-foreground">
          {t.modeLegend}
        </legend>
        <Controller
          control={form.control}
          name="mode"
          render={({ field }) => (
            <RadioGroup
              value={field.value ?? ''}
              onValueChange={field.onChange}
              className="grid gap-3 sm:grid-cols-2"
            >
              {modes.map((m) => (
                <Label key={m} htmlFor={`${id}-mode-${m}`} className={cardClass}>
                  <RadioGroupItem id={`${id}-mode-${m}`} value={m} className="mt-0.5" />
                  <span className="flex flex-col gap-0.5">
                    <span className="font-semibold text-foreground">{t.modes[m].label}</span>
                    <span className="text-sm font-normal text-muted-foreground">
                      {format(t.modes[m].hint, { area: tutor.area ?? '' })}
                    </span>
                  </span>
                </Label>
              ))}
            </RadioGroup>
          )}
        />
        {errors.mode && (
          <p id={`${id}-mode-error`} className="mt-2 text-sm text-danger">
            {errors.mode.message}
          </p>
        )}
      </fieldset>

      <StepActions
        summary={mobileSummary}
        primary={<Button type="submit">{strings.common.actions.continue}</Button>}
      />
    </form>
  )
}

function TimeStep({
  tutor,
  state,
  onBack,
  onNext,
  onDraft,
  mobileSummary,
}: {
  tutor: TutorProfile
  state: WizardState
  onBack: () => void
  onNext: (v: TimeStepValues) => void
  onDraft: (v: Partial<WizardState>) => void
  mobileSummary: ReactNode
}) {
  const id = useId()
  const form = useForm<TimeStepValues>({
    resolver: zodResolver(timeStepSchema),
    defaultValues: {
      duration: state.duration,
      recurring: state.weeks > 1,
      weeks: state.weeks > 1 ? state.weeks : 4,
      startsAt: state.startsAt ?? '',
    },
  })
  const { setValue } = form
  const values = useWatch({ control: form.control })
  const recurring = values.recurring ?? false
  const duration = values.duration ?? state.duration
  const weeks = values.weeks ?? 4
  const startsAtValue = values.startsAt

  // Tóm tắt bên cạnh cập nhật theo lựa chọn chưa gửi của bước này.
  useEffect(() => {
    onDraft({ duration, weeks: recurring ? weeks : 1, startsAt: startsAtValue || undefined })
  }, [duration, weeks, recurring, startsAtValue, onDraft])

  const errors = form.formState.errors
  return (
    <form
      id={`${id}-form`}
      noValidate
      onSubmit={form.handleSubmit(onNext)}
      className="flex flex-col gap-6"
    >
      <div className="flex flex-col gap-6 lg:flex-row lg:items-end lg:justify-between">
        <fieldset>
          <legend className="mb-2 text-sm font-medium text-foreground">{t.duration}</legend>
          <Controller
            control={form.control}
            name="duration"
            render={({ field }) => (
              <RadioGroup
                value={String(field.value)}
                onValueChange={(v) => {
                  field.onChange(Number(v))
                  // Đổi thời lượng ⇒ khối đã chọn có thể không còn vừa khung rảnh: chọn lại giờ.
                  setValue('startsAt', '')
                }}
                className="inline-grid grid-cols-5 gap-0 overflow-hidden rounded-control border border-border bg-surface"
              >
                {DURATIONS.map((d) => (
                  <Label
                    key={d}
                    htmlFor={`${id}-d-${d}`}
                    className="relative flex h-11 cursor-pointer items-center justify-center border-r border-border px-3 text-sm font-medium whitespace-nowrap tabular-nums last:border-r-0 has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-primary/40 has-[:focus-visible]:ring-inset has-[[data-state=checked]]:bg-primary-soft has-[[data-state=checked]]:text-primary md:h-10"
                  >
                    <RadioGroupItem id={`${id}-d-${d}`} value={String(d)} className="sr-only" />
                    {format(t.durationOption, { hours: formatDecimal(d / 60) })}
                  </Label>
                ))}
              </RadioGroup>
            )}
          />
        </fieldset>

        <div className="flex flex-wrap items-center gap-3">
          <Controller
            control={form.control}
            name="recurring"
            render={({ field }) => (
              <Label
                htmlFor={`${id}-repeat`}
                className="flex min-h-11 cursor-pointer items-center gap-3 font-normal"
              >
                <Checkbox
                  id={`${id}-repeat`}
                  checked={field.value}
                  onCheckedChange={(c) => field.onChange(c === true)}
                />
                {t.repeat}
              </Label>
            )}
          />
          {recurring && (
            <div className="flex items-center gap-2">
              <Label htmlFor={`${id}-weeks`} className="sr-only">
                {t.repeatWeeks}
              </Label>
              <NativeSelect
                id={`${id}-weeks`}
                value={weeks}
                onChange={(e) => setValue('weeks', Number(e.target.value), { shouldDirty: true })}
                className="w-32"
              >
                {Array.from({ length: MAX_WEEKS - 1 }, (_, i) => i + 2).map((w) => (
                  <option key={w} value={w}>
                    {format(t.weeksOption, { weeks: w })}
                  </option>
                ))}
              </NativeSelect>
            </div>
          )}
        </div>
      </div>

      <Controller
        control={form.control}
        name="startsAt"
        render={({ field }) => (
          <WeekSlotPicker
            tutorId={tutor.id}
            availability={tutor.availability}
            durationMinutes={duration}
            value={field.value ? new Date(field.value) : null}
            onChange={(d) => field.onChange(d.toISOString())}
            invalid={Boolean(errors.startsAt)}
            describedBy={errors.startsAt ? `${id}-slot-error` : undefined}
          />
        )}
      />
      {errors.startsAt && (
        <p id={`${id}-slot-error`} role="alert" className="text-sm text-danger">
          {t.slotRequired}
        </p>
      )}

      <StepActions
        summary={mobileSummary}
        onBack={onBack}
        primary={<Button type="submit">{strings.common.actions.continue}</Button>}
      />
    </form>
  )
}

function ReviewStep({
  tutor,
  state,
  onBack,
  onEdit,
  onSubmit,
  pending,
  coupon,
  summary,
  mobileSummary,
}: {
  tutor: TutorProfile
  state: WizardState
  onBack: () => void
  onEdit: (step: Step) => void
  onSubmit: () => void
  pending: boolean
  coupon: ReactNode
  summary: ReactNode
  mobileSummary: ReactNode
}) {
  const policy = usePolicy()
  const starts = sessionStarts(new Date(state.startsAt!), state.weeks)
  const names = subjectNames(tutor, state.subjectKey)
  return (
    <div className="flex flex-col gap-6">
      <div>
        <h2 className="text-xl font-semibold text-foreground">{t.reviewTitle}</h2>
        <p className="mt-2 max-w-[60ch] text-muted-foreground">
          {policy
            ? format(t.reviewNote, { minutes: policy.paymentTimeoutMinutes })
            : t.reviewNoteGeneric}
        </p>
      </div>
      <div className="divide-y divide-border rounded-card border border-border bg-surface">
        <div className="flex items-start justify-between gap-4 p-4">
          <dl className="min-w-0">
            <dt className="text-sm text-muted-foreground">{t.subjectLegend}</dt>
            <dd className="mt-1 font-medium text-foreground">
              {[names.subjectName, names.gradeName, state.mode && strings.public.modes[state.mode]]
                .filter(Boolean)
                .join(' · ')}
            </dd>
          </dl>
          <Button type="button" variant="link" onClick={() => onEdit(1)}>
            {t.edit}
          </Button>
        </div>
        <div className="flex items-start justify-between gap-4 p-4">
          <dl className="min-w-0">
            <dt className="text-sm text-muted-foreground">{t.sessionsTitle}</dt>
            <dd className="mt-1">
              <ol className="flex flex-col gap-1 text-foreground tabular-nums">
                {starts.map((s) => (
                  <li key={s.toISOString()} className="flex flex-wrap gap-x-2">
                    <span className="whitespace-nowrap">{formatLongDate(s)}</span>
                    <span className="whitespace-nowrap text-muted-foreground">
                      {formatTime(s)}–{formatTime(new Date(s.getTime() + state.duration * 60_000))}
                    </span>
                  </li>
                ))}
              </ol>
            </dd>
          </dl>
          <Button type="button" variant="link" onClick={() => onEdit(2)}>
            {t.edit}
          </Button>
        </div>
      </div>
      {coupon}
      <div className="lg:hidden">{summary}</div>
      <StepActions
        summary={mobileSummary}
        onBack={onBack}
        primary={
          <Button type="button" onClick={onSubmit} disabled={pending}>
            {pending ? t.submitting : t.submit}
          </Button>
        }
      />
    </div>
  )
}

/** Đặt lịch 3 bước `/dat-lich/:tutorId` (thiết kế §3.2, §4.4). */
export function BookingWizardPage() {
  const { tutorId = '' } = useParams()
  const [params, setParams] = useSearchParams()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const tutor = useTutor(tutorId)
  const create = useCreateBooking()
  const [error, setError] = useState<string | null>(null)
  const alertRef = useRef<HTMLDivElement>(null)
  // Mã giảm giá chỉ nằm trong bộ nhớ: gắn với đúng lịch đã kiểm (`basis`), lịch đổi ⇒ kết quả cũ bỏ.
  const [couponDraft, setCouponDraft] = useState('')
  const [coupon, setCoupon] = useState<(AppliedCoupon & { basis: string }) | null>(null)
  const [couponError, setCouponError] = useState<string | null>(null)

  const urlState = readState(params)
  const [draft, setDraft] = useState<Partial<WizardState>>({})
  const state: WizardState = { ...urlState, ...(urlState.step === 2 ? draft : {}) }

  // Bước sau thiếu dữ liệu của bước trước (vd. mở link cũ) ⇒ lùi về bước còn thiếu.
  let step = urlState.step
  if (step >= 2 && (!urlState.subjectKey || !urlState.mode)) step = 1
  if (step === 3 && !urlState.startsAt) step = 2

  useEffect(() => {
    if (error) alertRef.current?.focus()
  }, [error])

  if (tutor.isPending) {
    return (
      <div role="status" aria-live="polite" className="flex flex-col gap-6">
        <span className="sr-only">{strings.common.states.loading}</span>
        <Skeleton className="h-9 w-72 max-w-full" />
        <Skeleton className="h-5 w-64" />
        <div className="grid gap-3 sm:grid-cols-2">
          <Skeleton className="h-20 rounded-card" />
          <Skeleton className="h-20 rounded-card" />
        </div>
      </div>
    )
  }
  if (tutor.isError) {
    if (isApiError(tutor.error) && tutor.error.status === 404) return <NotFoundPage />
    return (
      <ErrorState error={tutor.error} title={t.loadErrorTitle} onRetry={() => tutor.refetch()} />
    )
  }

  const profile = tutor.data
  const rate = Number(profile.hourlyRate)
  const names = subjectNames(profile, state.subjectKey)
  const startsAt = state.startsAt ? new Date(state.startsAt) : null
  const gross = bookingTotal(rate, state.duration, state.weeks)
  const basis = [state.startsAt ?? '', state.duration, state.weeks, gross].join('|')
  const applied = coupon && coupon.basis === basis ? coupon : null
  const staleCode = coupon && !applied ? coupon.code : null

  const go = (next: Partial<WizardState>) => {
    setError(null)
    setDraft({})
    setParams(writeState({ ...urlState, ...next }))
  }

  const submit = () => {
    const [subjectId, gradeLevelId] = state.subjectKey!.split(':') as [string, string]
    setError(null)
    create.mutate(
      {
        tutorId: profile.id,
        subjectId,
        gradeLevelId,
        mode: state.mode!,
        startsAt: new Date(state.startsAt!).toISOString(),
        durationMinutes: state.duration,
        weeks: state.weeks > 1 ? state.weeks : null,
        couponCode: applied?.code ?? null,
      },
      {
        onSuccess: (booking) => navigate(`/bookings/${booking.id}/thanh-toan`),
        onError: (err) => {
          // Mã hết lượt/hết hạn giữa lúc kiểm và lúc giữ chỗ: báo ở ô mã, giữ nguyên lựa chọn khác.
          if (isApiError(err) && isCouponErrorCode(err.code)) {
            setCoupon(null)
            setCouponError(getErrorMessage(err))
            return
          }
          const conflict =
            isApiError(err) &&
            (err.code === 'booking.slot_taken' ||
              err.code === 'booking.student_conflict' ||
              err.code === 'booking.outside_availability' ||
              err.code === 'booking.invalid_start')
          setError(
            conflict ? `${getErrorMessage(err)} ${t.slotTakenRefreshed}` : getErrorMessage(err),
          )
          if (conflict) {
            void queryClient.invalidateQueries({ queryKey: ['tutors', 'busy', profile.id] })
            setParams(writeState({ ...urlState, step: 2, startsAt: undefined }))
          }
        },
      },
    )
  }

  const summaryProps = {
    tutorId: profile.id,
    tutorName: profile.fullName,
    tutorAvatarUrl: profile.avatarUrl,
    ...names,
    mode: state.mode,
    startsAt,
    durationMinutes: state.duration,
    weeks: state.weeks,
    hourlyRate: rate,
    discountAmount: applied?.discount,
    couponCode: applied?.code,
  }
  const summary = <BookingSummary {...summaryProps} />
  const mobileSummary = (
    <span className="flex flex-col">
      <span className="truncate text-muted-foreground tabular-nums">
        {startsAt ? formatSlot(startsAt, state.duration) : strings.booking.summary.notChosen}
      </span>
      <Money value={gross - (applied?.discount ?? 0)} className="font-semibold text-foreground" />
    </span>
  )

  const bookable = profile.subjects.length > 0 && profile.availability.length > 0

  return (
    <div className="flex flex-col gap-6">
      <PageHeader title={format(t.title, { name: profile.fullName })} />
      <Stepper step={step} />

      {error && (
        <div
          ref={alertRef}
          tabIndex={-1}
          role="alert"
          className="flex gap-3 rounded-card border border-danger bg-surface p-4 text-sm text-foreground outline-none"
        >
          <WarningCircleIcon size={20} aria-hidden="true" className="shrink-0 text-danger" />
          <p>{error}</p>
        </div>
      )}

      {!bookable ? (
        <div className="flex flex-col items-start gap-4 rounded-card border border-border bg-surface p-6">
          <p className="text-foreground">{t.notBookable}</p>
          <Button asChild variant="secondary">
            <Link to={`/gia-su/${profile.id}`}>{strings.public.profile.back}</Link>
          </Button>
        </div>
      ) : (
        <div className="grid gap-8 lg:grid-cols-12">
          <div className={cn('min-w-0 lg:col-span-8')}>
            {step === 1 && (
              <SubjectStep
                tutor={profile}
                state={state}
                mobileSummary={mobileSummary}
                onNext={(v) => go({ step: 2, subjectKey: v.subjectKey, mode: v.mode })}
              />
            )}
            {step === 2 && (
              <TimeStep
                tutor={profile}
                state={state}
                mobileSummary={mobileSummary}
                onDraft={setDraft}
                onBack={() => go({ step: 1 })}
                onNext={(v) =>
                  go({
                    step: 3,
                    duration: v.duration,
                    weeks: v.recurring ? v.weeks : 1,
                    startsAt: v.startsAt,
                  })
                }
              />
            )}
            {step === 3 && (
              <ReviewStep
                tutor={profile}
                state={state}
                summary={summary}
                mobileSummary={null}
                pending={create.isPending}
                coupon={
                  <CouponField
                    amount={gross}
                    draft={couponDraft}
                    onDraftChange={setCouponDraft}
                    applied={applied}
                    onApplied={(c) => setCoupon({ ...c, basis })}
                    onRemove={() => {
                      setCoupon(null)
                      setCouponError(null)
                    }}
                    error={couponError}
                    onError={setCouponError}
                    staleCode={staleCode}
                  />
                }
                onBack={() => go({ step: 2 })}
                onEdit={(s) => go({ step: s })}
                onSubmit={submit}
              />
            )}
          </div>
          <aside className="hidden lg:col-span-4 lg:block">
            <div className="sticky top-20">{summary}</div>
          </aside>
        </div>
      )}
    </div>
  )
}
