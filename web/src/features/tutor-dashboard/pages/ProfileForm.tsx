import { zodResolver } from '@hookform/resolvers/zod'
import type { FocusEvent } from 'react'
import { Controller, useForm, useWatch, type Path } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'
import { Textarea } from '@/components/ui/textarea'
import { applyServerErrors } from '@/lib/forms'
import { formatNumber, toMoney } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { useUpsertProfile, type MyTutorProfile } from '../queries'
import { profileSchema, type ProfileInput, type ProfileValues } from '../schemas'

const t = strings.tutor.profile.form

const FIELDS: readonly Path<ProfileInput>[] = [
  'hourlyRate',
  'teachingMode',
  'yearsOfExperience',
  'area',
  'bio',
  'introVideoUrl',
]

/** Mã lỗi nghiệp vụ (DomainException) ⇒ trường để hiện lỗi ngay dưới ô nhập. */
const CODE_FIELD: Record<string, Path<ProfileInput>> = {
  'tutor.invalid_hourly_rate': 'hourlyRate',
  'tutor.invalid_teaching_mode': 'teachingMode',
  'tutor.invalid_experience': 'yearsOfExperience',
  'tutor.area_required': 'area',
  'tutor.invalid_area': 'area',
  'tutor.invalid_bio': 'bio',
  'tutor.invalid_intro_video': 'introVideoUrl',
}

const MODES = ['Online', 'Offline', 'Both'] as const

function defaults(p: MyTutorProfile | null): ProfileInput {
  return {
    hourlyRate: p ? formatNumber(toMoney(p.hourlyRate)) : '',
    teachingMode: p?.teachingMode ?? 'Online',
    yearsOfExperience: p ? String(p.yearsOfExperience) : '0',
    area: p?.area ?? '',
    bio: p?.bio ?? '',
    introVideoUrl: p?.introVideoUrl ?? '',
  }
}

/** Form thông tin hồ sơ (W5): zod phía client + lỗi server đổ vào đúng trường. */
export function ProfileForm({ profile }: { profile: MyTutorProfile | null }) {
  const upsert = useUpsertProfile()
  const {
    register,
    control,
    handleSubmit,
    setError,
    setValue,
    reset,
    formState: { errors, isDirty },
  } = useForm<ProfileInput, unknown, ProfileValues>({
    resolver: zodResolver(profileSchema),
    defaultValues: defaults(profile),
  })
  const mode = useWatch({ control, name: 'teachingMode' })
  const bio = useWatch({ control, name: 'bio' }) as string

  const submit = handleSubmit((v) =>
    upsert.mutate(
      {
        hourlyRate: v.hourlyRate,
        teachingMode: v.teachingMode,
        yearsOfExperience: v.yearsOfExperience,
        area: v.area || null,
        bio: v.bio || null,
        introVideoUrl: v.introVideoUrl || null,
      },
      {
        onSuccess: (saved) => {
          reset(defaults(saved))
          toast.success(profile ? t.saved : t.created)
        },
        onError: (error) => {
          if (applyServerErrors(error, setError, FIELDS)) return
          const field = isApiError(error) && error.code ? CODE_FIELD[error.code] : undefined
          if (field) setError(field, { type: 'server', message: getErrorMessage(error) })
        },
      },
    ),
  )

  const fieldError =
    upsert.isError &&
    !(isApiError(upsert.error) && (upsert.error.errors || CODE_FIELD[upsert.error.code ?? '']))

  const label = !profile ? t.create : profile.status === 'Rejected' ? t.resubmit : t.save

  return (
    <form noValidate onSubmit={submit} className="flex max-w-2xl flex-col gap-6">
      {fieldError && <InlineAlert>{getErrorMessage(upsert.error)}</InlineAlert>}
      <div className="grid gap-6 sm:grid-cols-2">
        <FormField label={t.hourlyRate} error={errors.hourlyRate?.message} hint={t.hourlyRateHint}>
          <Input
            inputMode="numeric"
            autoComplete="off"
            className="tabular-nums"
            {...register('hourlyRate', {
              onBlur: (e: FocusEvent<HTMLInputElement>) => {
                const n = Number(e.target.value.replace(/[.\s,]/g, ''))
                if (e.target.value && Number.isInteger(n) && n > 0)
                  setValue('hourlyRate', formatNumber(n))
              },
            })}
          />
        </FormField>
        <FormField label={t.experience} error={errors.yearsOfExperience?.message}>
          <Input
            type="number"
            inputMode="numeric"
            min={0}
            max={80}
            {...register('yearsOfExperience')}
          />
        </FormField>
      </div>

      <fieldset className="flex flex-col gap-3">
        <legend className="mb-2 text-sm font-medium text-foreground">{t.teachingMode}</legend>
        <Controller
          control={control}
          name="teachingMode"
          render={({ field }) => (
            <RadioGroup
              value={field.value}
              onValueChange={field.onChange}
              className="grid gap-3 sm:grid-cols-3"
            >
              {MODES.map((m) => (
                <Label
                  key={m}
                  htmlFor={`mode-${m}`}
                  className="flex cursor-pointer items-start gap-3 rounded-card border border-border bg-surface p-4 has-[[data-state=checked]]:border-primary has-[[data-state=checked]]:bg-primary-soft"
                >
                  <RadioGroupItem id={`mode-${m}`} value={m} className="mt-0.5" />
                  <span className="flex flex-col gap-1">
                    <span className="font-semibold text-foreground">{t.modes[m].label}</span>
                    <span className="text-sm font-normal text-muted-foreground">
                      {t.modes[m].hint}
                    </span>
                  </span>
                </Label>
              ))}
            </RadioGroup>
          )}
        />
      </fieldset>

      <FormField
        label={mode === 'Online' ? `${t.area}` : `${t.area} *`}
        error={errors.area?.message}
      >
        <Input
          placeholder={t.areaPlaceholder}
          autoComplete="address-level2"
          {...register('area')}
        />
      </FormField>

      <FormField
        label={t.bio}
        error={errors.bio?.message}
        hint={<span className="tabular-nums">{format(t.bioCount, { count: bio.length })}</span>}
      >
        <Textarea rows={6} placeholder={t.bioPlaceholder} {...register('bio')} />
      </FormField>

      <FormField label={t.video} error={errors.introVideoUrl?.message} hint={t.videoHint}>
        <Input
          type="url"
          inputMode="url"
          placeholder="https://www.youtube.com/watch?v=…"
          {...register('introVideoUrl')}
        />
      </FormField>

      <div className="flex">
        <Button
          type="submit"
          disabled={
            upsert.isPending || (Boolean(profile) && !isDirty && profile?.status !== 'Rejected')
          }
          className="w-full sm:w-auto"
        >
          {upsert.isPending ? t.saving : label}
        </Button>
      </div>
    </form>
  )
}
