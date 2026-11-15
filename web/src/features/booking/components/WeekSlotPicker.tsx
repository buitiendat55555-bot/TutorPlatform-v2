import { CaretLeftIcon, CaretRightIcon } from '@phosphor-icons/react'
import { useQuery } from '@tanstack/react-query'
import { useMemo, useRef, useState, type KeyboardEvent } from 'react'

import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { policyQueryOptions, type Policy } from '@/features/config/policy'
import { formatMinutes } from '@/features/tutors/time'
import { useTutorBusy, type AvailabilitySlot } from '@/features/tutors/queries'
import { cn } from '@/lib/cn'
import { formatDate, formatTime, longWeekday, shortWeekday, toVnDate } from '@/lib/format'
import { useMediaQuery } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import {
  addDays,
  buildWeekGrid,
  firstBookableWeek,
  isInSelection,
  lastBookableWeek,
  vnWeekStart,
  type DayColumn,
  type SlotCell,
} from '../slots'

const t = strings.booking.picker

const dayMonth = (d: Date) => formatDate(d).slice(0, 5)
const dayLabel = (day: DayColumn) => `${longWeekday(day.weekday)} ${dayMonth(day.date)}`

interface WeekSlotPickerProps {
  tutorId: string
  availability: readonly AvailabilitySlot[]
  durationMinutes: number
  value: Date | null
  onChange: (start: Date) => void
  /** Thời điểm "bây giờ" (test truyền cố định). */
  now?: Date
  invalid?: boolean
  describedBy?: string
}

/**
 * Chọn giờ bắt đầu trên lưới tuần (thiết kế §4.4). Lưới dựng theo giờ Việt Nam từ lịch rảnh, trừ
 * khung bận lấy từ API cho đúng tuần đang xem. ≥ 768px: `role="grid"` điều hướng bằng phím mũi
 * tên, Enter/Space để chọn; nhỏ hơn: dải ngày cuộn ngang + danh sách giờ dạng chip.
 */
export function WeekSlotPicker(props: WeekSlotPickerProps) {
  // Mốc đặt trước tối thiểu/tối đa lấy từ `/api/config`; chưa có thì chưa dựng lưới (không đoán số).
  const config = useQuery(policyQueryOptions)
  if (config.isError)
    return (
      <ErrorState
        error={config.error}
        title={t.configErrorTitle}
        onRetry={() => config.refetch()}
      />
    )
  if (!config.data) return <GridSkeleton />
  return <WeekSlotGrid {...props} policy={config.data} />
}

function GridSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-2">
      <span className="sr-only">{t.loading}</span>
      {[0, 1, 2, 3, 4].map((i) => (
        <Skeleton key={i} className="h-10 w-full" />
      ))}
    </div>
  )
}

function WeekSlotGrid({
  tutorId,
  availability,
  durationMinutes,
  value,
  onChange,
  now: nowProp,
  invalid,
  describedBy,
  policy,
}: WeekSlotPickerProps & { policy: Policy }) {
  const [now] = useState(() => nowProp ?? new Date())
  const minWeek = firstBookableWeek(now, policy)
  const maxWeek = lastBookableWeek(now, policy)
  const [weekStart, setWeekStart] = useState(() =>
    value && value.getTime() > minWeek.getTime() ? vnWeekStart(value) : minWeek,
  )
  const weekEnd = addDays(weekStart, 7)
  const busy = useTutorBusy(tutorId, weekStart.toISOString(), weekEnd.toISOString())
  const isDesktop = useMediaQuery('(min-width: 768px)')

  const grid = useMemo(
    () =>
      busy.data
        ? buildWeekGrid({
            weekStart,
            window: policy,
            availability,
            busy: busy.data,
            durationMinutes,
            now,
          })
        : null,
    [busy.data, weekStart, policy, availability, durationMinutes, now],
  )

  const canPrev = weekStart.getTime() > minWeek.getTime()
  const canNext = weekStart.getTime() < maxWeek.getTime()

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex items-center gap-1">
          <Button
            type="button"
            variant="ghost"
            size="icon"
            aria-label={t.prevWeek}
            disabled={!canPrev}
            onClick={() => setWeekStart((w) => addDays(w, -7))}
          >
            <CaretLeftIcon aria-hidden="true" />
          </Button>
          <p
            aria-live="polite"
            className="min-w-40 text-center font-medium text-foreground tabular-nums"
          >
            {format(t.week, { from: dayMonth(weekStart), to: dayMonth(addDays(weekStart, 6)) })}
          </p>
          <Button
            type="button"
            variant="ghost"
            size="icon"
            aria-label={t.nextWeek}
            disabled={!canNext}
            onClick={() => setWeekStart((w) => addDays(w, 7))}
          >
            <CaretRightIcon aria-hidden="true" />
          </Button>
        </div>
        <p className="text-sm text-muted-foreground">{t.timezone}</p>
      </div>

      {busy.isError ? (
        <ErrorState error={busy.error} title={t.errorTitle} onRetry={() => busy.refetch()} />
      ) : !grid ? (
        <GridSkeleton />
      ) : !grid.days.some((d) => d.hasFree) ? (
        <div className="flex flex-col items-start gap-3 rounded-card border border-border bg-surface p-5 sm:flex-row sm:items-center sm:justify-between">
          <p className="text-muted-foreground">{t.noSlotsWeek}</p>
          {canNext && (
            <Button
              type="button"
              variant="secondary"
              onClick={() => setWeekStart((w) => addDays(w, 7))}
            >
              {t.nextWeek}
              <CaretRightIcon aria-hidden="true" />
            </Button>
          )}
        </div>
      ) : isDesktop ? (
        <DesktopGrid
          grid={grid}
          durationMinutes={durationMinutes}
          value={value}
          onChange={onChange}
          invalid={invalid}
          describedBy={describedBy}
        />
      ) : (
        <MobileList
          key={weekStart.toISOString()}
          days={grid.days}
          value={value}
          onChange={onChange}
          describedBy={describedBy}
        />
      )}

      <div className="flex flex-wrap items-center gap-x-5 gap-y-2 text-xs text-muted-foreground">
        <span className="inline-flex items-center gap-2">
          <span
            aria-hidden="true"
            className="size-3.5 rounded-sm border border-dashed border-muted-foreground"
          />
          {t.legendFree}
        </span>
        <span className="inline-flex items-center gap-2">
          <span aria-hidden="true" className="size-3.5 rounded-sm bg-primary" />
          {t.legendSelected}
        </span>
        <span className="inline-flex items-center gap-2">
          <span aria-hidden="true" className="size-3.5 rounded-sm bg-muted" />
          {t.legendBusy}
        </span>
        <span>
          {format(t.rules, { hours: policy.minLeadTimeHours, days: policy.maxAdvanceDays })}
        </span>
      </div>
    </div>
  )
}

interface GridProps {
  grid: ReturnType<typeof buildWeekGrid>
  durationMinutes: number
  value: Date | null
  onChange: (start: Date) => void
  invalid?: boolean
  describedBy?: string
}

function cellLabel(day: DayColumn, cell: SlotCell, selected: boolean) {
  const vars = { day: dayLabel(day), time: formatMinutes(cell.minute) }
  if (selected) return format(t.cellSelected, vars)
  if (cell.state === 'free') return format(t.cellFree, vars)
  if (cell.state === 'busy') return format(t.cellBusy, vars)
  return format(t.cellLocked, vars)
}

function DesktopGrid({ grid, durationMinutes, value, onChange, invalid, describedBy }: GridProps) {
  const { days, rows } = grid
  const initial = (() => {
    if (value) {
      for (let d = 0; d < days.length; d++) {
        const r = rows.findIndex(
          (m) => days[d]!.cells.get(m)?.startsAt.getTime() === value.getTime(),
        )
        if (r >= 0) return { d, r }
      }
    }
    for (let r = 0; r < rows.length; r++) {
      for (let d = 0; d < days.length; d++) {
        if (days[d]!.cells.get(rows[r]!)?.state === 'free') return { d, r }
      }
    }
    return { d: 0, r: 0 }
  })()
  const [focus, setFocus] = useState(initial)
  const gridRef = useRef<HTMLDivElement>(null)

  const moveTo = (d: number, r: number) => {
    const nd = Math.max(0, Math.min(days.length - 1, d))
    const nr = Math.max(0, Math.min(rows.length - 1, r))
    setFocus({ d: nd, r: nr })
    gridRef.current?.querySelector<HTMLElement>(`[data-cell="${nd}-${nr}"]`)?.focus()
  }

  const onKeyDown = (e: KeyboardEvent<HTMLDivElement>) => {
    const { d, r } = focus
    const keys: Record<string, () => void> = {
      ArrowRight: () => moveTo(d + 1, r),
      ArrowLeft: () => moveTo(d - 1, r),
      ArrowDown: () => moveTo(d, r + 1),
      ArrowUp: () => moveTo(d, r - 1),
      Home: () => moveTo(0, r),
      End: () => moveTo(days.length - 1, r),
      PageUp: () => moveTo(d, 0),
      PageDown: () => moveTo(d, rows.length - 1),
    }
    const action = keys[e.key]
    if (action) {
      e.preventDefault()
      action()
      return
    }
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault()
      const cell = days[d]?.cells.get(rows[r]!)
      if (cell?.state === 'free') onChange(cell.startsAt)
    }
  }

  const selectedEnd = value ? new Date(value.getTime() + durationMinutes * 60_000) : null

  return (
    <div
      ref={gridRef}
      role="grid"
      aria-label={t.gridLabel}
      aria-invalid={invalid || undefined}
      aria-describedby={describedBy}
      onKeyDown={onKeyDown}
      className="overflow-hidden rounded-card border border-border bg-surface"
    >
      <div
        role="row"
        className="grid grid-cols-[4rem_repeat(7,minmax(0,1fr))] border-b border-border"
      >
        <span role="columnheader">
          <span className="sr-only">{t.timezone}</span>
        </span>
        {days.map((day) => (
          <span
            key={day.date.toISOString()}
            role="columnheader"
            aria-label={dayLabel(day)}
            className={cn(
              'flex flex-col items-center py-2 text-xs',
              day.hasFree ? 'text-foreground' : 'text-muted-foreground',
            )}
          >
            <span className="font-semibold">{shortWeekday(day.weekday)}</span>
            <span className="tabular-nums">{dayMonth(day.date)}</span>
          </span>
        ))}
      </div>
      <div className="flex flex-col gap-1 p-1">
        {rows.map((minute, r) => (
          <div
            key={minute}
            role="row"
            className="grid grid-cols-[4rem_repeat(7,minmax(0,1fr))] gap-1"
          >
            <span
              role="rowheader"
              className="flex items-start justify-end pt-1 pr-2 text-xs text-muted-foreground tabular-nums"
            >
              {formatMinutes(minute)}
            </span>
            {days.map((day, d) => {
              const cell = day.cells.get(minute)
              const focusable = focus.d === d && focus.r === r
              if (!cell) {
                return (
                  <div
                    key={d}
                    role="gridcell"
                    data-cell={`${d}-${r}`}
                    tabIndex={focusable ? 0 : -1}
                    aria-disabled="true"
                    aria-label={`${dayLabel(day)}, ${formatMinutes(minute)}`}
                    onFocus={() => setFocus({ d, r })}
                    className="h-9 rounded-control outline-none focus-visible:ring-2 focus-visible:ring-primary/40"
                  />
                )
              }
              const selected = isInSelection(cell, value, durationMinutes)
              const isStart = selected && value?.getTime() === cell.startsAt.getTime()
              return (
                <div
                  key={d}
                  role="gridcell"
                  data-cell={`${d}-${r}`}
                  tabIndex={focusable ? 0 : -1}
                  aria-selected={selected}
                  aria-disabled={cell.state !== 'free' || undefined}
                  aria-label={
                    isStart && selectedEnd
                      ? format(t.cellSelectedStart, {
                          range: `${formatTime(cell.startsAt)}–${formatTime(selectedEnd)}`,
                          day: dayLabel(day),
                        })
                      : cellLabel(day, cell, selected)
                  }
                  onFocus={() => setFocus({ d, r })}
                  onClick={() => cell.state === 'free' && onChange(cell.startsAt)}
                  className={cn(
                    'flex h-9 items-center justify-center rounded-control text-xs outline-none select-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-1 focus-visible:ring-offset-surface',
                    selected
                      ? 'bg-primary font-semibold text-primary-foreground'
                      : cell.state === 'free'
                        ? 'cursor-pointer border border-dashed border-muted-foreground text-transparent transition-colors hover:border-primary hover:bg-accent hover:text-primary'
                        : cell.state === 'busy'
                          ? 'bg-muted text-muted-foreground'
                          : 'text-transparent',
                  )}
                >
                  {isStart && selectedEnd ? (
                    // Hai dòng (giờ bắt đầu / –giờ kết thúc): ô 7 cột ở 1440px chỉ rộng ~75px nên
                    // "08:00–09:30" một dòng bị cắt.
                    <span className="flex flex-col items-center gap-0.5 text-xs leading-none whitespace-nowrap tabular-nums">
                      <span>{formatTime(cell.startsAt)}</span>
                      <span className="font-normal">–{formatTime(selectedEnd)}</span>
                    </span>
                  ) : cell.state === 'busy' && !selected ? (
                    <span aria-hidden="true">{t.busy}</span>
                  ) : cell.state === 'free' && !selected ? (
                    <span aria-hidden="true">{formatMinutes(cell.minute)}</span>
                  ) : null}
                </div>
              )
            })}
          </div>
        ))}
      </div>
    </div>
  )
}

function MobileList({
  days,
  value,
  onChange,
  describedBy,
}: {
  days: DayColumn[]
  value: Date | null
  onChange: (start: Date) => void
  describedBy?: string
}) {
  const initial = Math.max(
    0,
    value
      ? days.findIndex((d) => d.date <= value && value < addDays(d.date, 1))
      : days.findIndex((d) => d.hasFree),
  )
  const [dayIndex, setDayIndex] = useState(initial)
  const day = days[dayIndex]!
  const starts = [...day.cells.values()].filter((c) => c.state === 'free')

  return (
    <div className="flex flex-col gap-4">
      <div
        role="group"
        aria-label={t.daysLabel}
        className="-mx-4 flex snap-x scroll-px-4 gap-2 overflow-x-auto px-4 pb-1"
      >
        {days.map((d, i) => (
          <button
            key={d.date.toISOString()}
            type="button"
            aria-pressed={i === dayIndex}
            onClick={() => setDayIndex(i)}
            className={cn(
              'relative flex min-h-14 w-14 shrink-0 snap-start flex-col items-center justify-center rounded-control border text-sm transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
              i === dayIndex
                ? 'border-primary bg-primary-soft font-semibold text-primary'
                : 'border-border bg-surface text-foreground',
              !d.hasFree && i !== dayIndex && 'text-muted-foreground',
            )}
          >
            {/* Tên đọc lên = chữ đầy đủ (sr-only); chữ viết tắt chỉ để nhìn (tránh lệch nhãn/nội dung). */}
            <span className="sr-only">{dayLabel(d)}</span>
            <span aria-hidden="true" className="text-xs">
              {shortWeekday(d.weekday)}
            </span>
            <span aria-hidden="true" className="tabular-nums">
              {toVnDate(d.date).day}
            </span>
            {d.hasFree && (
              <span
                aria-hidden="true"
                className="absolute bottom-1.5 size-1 rounded-full bg-primary"
              />
            )}
          </button>
        ))}
      </div>

      <div
        role="group"
        aria-label={format(t.timesLabel, { day: dayLabel(day) })}
        aria-describedby={describedBy}
      >
        {starts.length === 0 ? (
          <p className="text-sm text-muted-foreground">{t.noSlotsDay}</p>
        ) : (
          <ul className="grid grid-cols-3 gap-2 min-[400px]:grid-cols-4">
            {starts.map((c) => {
              const selected = value?.getTime() === c.startsAt.getTime()
              return (
                <li key={c.minute}>
                  <button
                    type="button"
                    aria-pressed={selected}
                    aria-label={cellLabel(day, c, selected)}
                    onClick={() => onChange(c.startsAt)}
                    className={cn(
                      'h-11 w-full rounded-control border text-sm tabular-nums transition-colors focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
                      selected
                        ? 'border-primary bg-primary font-semibold text-primary-foreground'
                        : 'border-dashed border-muted-foreground bg-surface text-foreground',
                    )}
                  >
                    {formatMinutes(c.minute)}
                  </button>
                </li>
              )
            })}
          </ul>
        )}
      </div>
    </div>
  )
}
