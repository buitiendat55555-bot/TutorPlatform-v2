import { useId, useState, type KeyboardEvent } from 'react'

import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { NativeSelect } from '@/components/ui/native-select'
import { RadioGroup, RadioGroupItem } from '@/components/ui/radio-group'
import type { GradeLevel, Subject } from '@/features/catalog/queries'
import { cn } from '@/lib/cn'
import { formatDecimal } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { RATING_OPTIONS, type ModeFilter, type TutorFilters } from '../searchParams'

const t = strings.public.search

interface FilterPanelProps {
  value: TutorFilters
  onChange: (patch: Partial<TutorFilters>) => void
  subjects: readonly Subject[]
  grades: readonly GradeLevel[]
  className?: string
}

function parseAmount(raw: string): number | undefined {
  const digits = raw.replace(/\D/g, '')
  return digits ? Math.min(Number(digits), 100_000_000) : undefined
}

/** Ô nhập số tiền: chỉ áp dụng khi rời ô hoặc bấm Enter (không gọi API theo từng phím). */
function AmountInput({
  id,
  value,
  onCommit,
  label,
  invalid,
  describedBy,
}: {
  id: string
  value: number | undefined
  onCommit: (v: number | undefined) => void
  label: string
  invalid?: boolean
  describedBy?: string
}) {
  const [draft, setDraft] = useState(value === undefined ? '' : String(value))
  // Đồng bộ lại khi URL đổi từ nơi khác (xoá lọc, bỏ chip) — mẫu 'giá trị trước' của React.
  const [prev, setPrev] = useState(value)
  if (prev !== value) {
    setPrev(value)
    setDraft(value === undefined ? '' : String(value))
  }
  const commit = () => {
    const next = parseAmount(draft)
    if (next !== value) onCommit(next)
  }
  return (
    <div className="flex min-w-0 flex-1 flex-col gap-1">
      <Label htmlFor={id} className="text-xs font-normal text-muted-foreground">
        {label}
      </Label>
      <Input
        id={id}
        inputMode="numeric"
        autoComplete="off"
        value={draft}
        aria-invalid={invalid || undefined}
        aria-describedby={describedBy}
        onChange={(e) => setDraft(e.target.value.replace(/[^\d]/g, ''))}
        onBlur={commit}
        onKeyDown={(e: KeyboardEvent<HTMLInputElement>) => {
          if (e.key === 'Enter') {
            e.preventDefault()
            commit()
          }
        }}
        className="tabular-nums"
      />
    </div>
  )
}

function AreaInput({
  id,
  value,
  onCommit,
}: {
  id: string
  value?: string
  onCommit: (v?: string) => void
}) {
  const [draft, setDraft] = useState(value ?? '')
  const [prev, setPrev] = useState(value)
  if (prev !== value) {
    setPrev(value)
    setDraft(value ?? '')
  }
  const commit = () => {
    const next = draft.trim() || undefined
    if (next !== value) onCommit(next)
  }
  return (
    <Input
      id={id}
      value={draft}
      maxLength={100}
      placeholder={t.areaPlaceholder}
      onChange={(e) => setDraft(e.target.value)}
      onBlur={commit}
      onKeyDown={(e) => {
        if (e.key === 'Enter') {
          e.preventDefault()
          commit()
        }
      }}
    />
  )
}

/** Bộ lọc tìm gia sư (thiết kế §4.2): môn, cấp, học phí, đánh giá, hình thức, khu vực. */
export function FilterPanel({ value, onChange, subjects, grades, className }: FilterPanelProps) {
  const id = useId()
  const priceInvalid =
    value.minRate !== undefined && value.maxRate !== undefined && value.minRate > value.maxRate
  const modeValue = value.mode ?? 'all'

  return (
    <div className={cn('flex flex-col gap-6', className)}>
      <div className="flex flex-col gap-2">
        <Label htmlFor={`${id}-subject`}>{t.subject}</Label>
        <NativeSelect
          id={`${id}-subject`}
          value={value.subject ?? ''}
          onChange={(e) => onChange({ subject: e.target.value || undefined })}
        >
          <option value="">{t.any}</option>
          {subjects.map((s) => (
            <option key={s.id} value={s.slug}>
              {s.name}
            </option>
          ))}
        </NativeSelect>
      </div>

      <div className="flex flex-col gap-2">
        <Label htmlFor={`${id}-grade`}>{t.grade}</Label>
        <NativeSelect
          id={`${id}-grade`}
          value={value.grade ?? ''}
          onChange={(e) => onChange({ grade: e.target.value || undefined })}
        >
          <option value="">{t.any}</option>
          {grades.map((g) => (
            <option key={g.id} value={g.slug}>
              {g.name}
            </option>
          ))}
        </NativeSelect>
      </div>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 text-sm font-medium text-foreground">{t.price}</legend>
        <div className="flex items-end gap-2">
          <AmountInput
            id={`${id}-min`}
            label={t.minRate}
            value={value.minRate}
            invalid={priceInvalid}
            describedBy={priceInvalid ? `${id}-price-error` : undefined}
            onCommit={(minRate) => onChange({ minRate })}
          />
          <span aria-hidden="true" className="pb-2.5 text-muted-foreground">
            –
          </span>
          <AmountInput
            id={`${id}-max`}
            label={t.maxRate}
            value={value.maxRate}
            invalid={priceInvalid}
            describedBy={priceInvalid ? `${id}-price-error` : undefined}
            onCommit={(maxRate) => onChange({ maxRate })}
          />
        </div>
        {priceInvalid && (
          <p id={`${id}-price-error`} className="text-sm text-danger">
            {t.priceInvalid}
          </p>
        )}
      </fieldset>

      <div className="flex flex-col gap-2">
        <Label htmlFor={`${id}-rating`}>{t.rating}</Label>
        <NativeSelect
          id={`${id}-rating`}
          value={value.minRating ?? ''}
          onChange={(e) =>
            onChange({ minRating: e.target.value ? Number(e.target.value) : undefined })
          }
        >
          <option value="">{t.ratingAny}</option>
          {RATING_OPTIONS.map((r) => (
            <option key={r} value={r}>
              {format(t.ratingAtLeast, { stars: formatDecimal(r) })}
            </option>
          ))}
        </NativeSelect>
      </div>

      <fieldset>
        <legend className="mb-3 text-sm font-medium text-foreground">{t.mode}</legend>
        <RadioGroup
          value={modeValue}
          onValueChange={(v) => onChange({ mode: v === 'all' ? undefined : (v as ModeFilter) })}
          className="gap-1"
        >
          {(
            [
              ['all', t.modeAll],
              ['Online', strings.public.modes.Online],
              ['Offline', strings.public.modes.Offline],
            ] as const
          ).map(([v, label]) => (
            <Label
              key={v}
              htmlFor={`${id}-mode-${v}`}
              className="flex min-h-11 cursor-pointer items-center gap-3 font-normal md:min-h-9"
            >
              <RadioGroupItem id={`${id}-mode-${v}`} value={v} />
              {label}
            </Label>
          ))}
        </RadioGroup>
      </fieldset>

      <div className="flex flex-col gap-2">
        <Label htmlFor={`${id}-area`}>{t.area}</Label>
        <AreaInput id={`${id}-area`} value={value.area} onCommit={(area) => onChange({ area })} />
      </div>
    </div>
  )
}
