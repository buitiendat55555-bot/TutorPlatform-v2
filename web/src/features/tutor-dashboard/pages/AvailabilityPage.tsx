import { ArrowCounterClockwiseIcon, PlusIcon, XIcon } from '@phosphor-icons/react'
import { useEffect, useId, useMemo, useRef, useState, type KeyboardEvent } from 'react'
import { Link, useBlocker } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { InlineAlert } from '@/components/InlineAlert'
import { PageHeader } from '@/components/PageHeader'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { NativeSelect } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { formatMinutes } from '@/features/tutors/time'
import { cn } from '@/lib/cn'
import { formatDecimal, longWeekday, shortWeekday } from '@/lib/format'
import { useMediaQuery } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import {
  applyRect,
  cellKey,
  cellsToRanges,
  cellsToSlots,
  gridRows,
  LAST_CELL,
  LAST_END,
  MAX_SLOTS,
  rangeLabel,
  normalizeSlots,
  sameCells,
  STEP,
  WEEK_ORDER,
  type Range,
} from '../availability'
import { useMyAvailability, useMyTutorProfile, useReplaceAvailability } from '../queries'

const t = strings.tutor.availability

interface Pos {
  day: number
  minute: number
}

interface Drag {
  anchor: Pos
  current: Pos
  on: boolean
}

/** Lưới tuần ≥ 768px: kéo chọn hình chữ nhật, bàn phím mũi tên + Space (thiết kế §4.11). */
function WeekGrid({
  cells,
  onChange,
}: {
  cells: Set<string>
  onChange: (next: Set<string>) => void
}) {
  const rows = useMemo(() => gridRows(cells), [cells])
  const [drag, setDrag] = useState<Drag | null>(null)
  const [focus, setFocus] = useState<Pos>({ day: WEEK_ORDER[0], minute: rows[0] ?? 0 })
  const gridRef = useRef<HTMLTableElement>(null)

  // Nhả chuột ở bất kỳ đâu ⇒ chốt vùng kéo.
  useEffect(() => {
    if (!drag) return
    const up = () => {
      onChange(applyRect(cells, drag.anchor, drag.current, drag.on))
      setDrag(null)
    }
    // Trình duyệt huỷ con trỏ (cuộn bằng cảm ứng, mất tiêu điểm) ⇒ bỏ vùng kéo, không áp dụng.
    const cancel = () => setDrag(null)
    window.addEventListener('pointerup', up)
    window.addEventListener('pointercancel', cancel)
    return () => {
      window.removeEventListener('pointerup', up)
      window.removeEventListener('pointercancel', cancel)
    }
  }, [drag, cells, onChange])

  const shown = drag ? applyRect(cells, drag.anchor, drag.current, drag.on) : cells
  const startsRange = (day: number, m: number) =>
    shown.has(cellKey(day, m)) && !shown.has(cellKey(day, m - STEP))
  const rangeEnd = (day: number, m: number) => {
    let end = m
    while (shown.has(cellKey(day, end))) end += STEP
    return end
  }

  const move = (e: KeyboardEvent, pos: Pos) => {
    const col = WEEK_ORDER.indexOf(pos.day as (typeof WEEK_ORDER)[number])
    const row = rows.indexOf(pos.minute)
    let next: Pos | null = null
    if (e.key === 'ArrowRight' && col < 6) next = { ...pos, day: WEEK_ORDER[col + 1]! }
    if (e.key === 'ArrowLeft' && col > 0) next = { ...pos, day: WEEK_ORDER[col - 1]! }
    if (e.key === 'ArrowDown' && row < rows.length - 1) next = { ...pos, minute: rows[row + 1]! }
    if (e.key === 'ArrowUp' && row > 0) next = { ...pos, minute: rows[row - 1]! }
    if (next) {
      e.preventDefault()
      setFocus(next)
      gridRef.current
        ?.querySelector<HTMLElement>(`[data-cell="${cellKey(next.day, next.minute)}"]`)
        ?.focus()
    } else if (e.key === ' ' || e.key === 'Enter') {
      e.preventDefault()
      onChange(applyRect(cells, pos, pos, !cells.has(cellKey(pos.day, pos.minute))))
    }
  }

  return (
    <div className="overflow-x-auto rounded-card border border-border bg-surface">
      <table
        ref={gridRef}
        role="grid"
        aria-label={t.gridLabel}
        className="w-full min-w-[640px] table-fixed border-collapse touch-none select-none"
      >
        <thead>
          <tr>
            <th scope="col" className="w-16 border-b border-border" />
            {WEEK_ORDER.map((d) => (
              <th
                key={d}
                scope="col"
                className="border-b border-border py-2 text-xs font-semibold tracking-wide text-muted-foreground uppercase"
              >
                <abbr title={longWeekday(d)} className="no-underline">
                  {shortWeekday(d)}
                </abbr>
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((m) => (
            <tr key={m}>
              <th
                scope="row"
                className="h-7 pr-2 text-right align-top text-xs font-normal text-muted-foreground tabular-nums"
              >
                <span className={m % 60 === 0 ? '' : 'sr-only'}>{formatMinutes(m)}</span>
              </th>
              {WEEK_ORDER.map((d) => {
                const key = cellKey(d, m)
                const on = shown.has(key)
                const first = startsRange(d, m)
                const isFocus = focus.day === d && focus.minute === m
                return (
                  <td
                    key={d}
                    role="gridcell"
                    data-cell={key}
                    tabIndex={isFocus ? 0 : -1}
                    aria-selected={on}
                    aria-label={
                      // Ô đầu khoảng hiện nhãn giờ ⇒ đưa vào tên truy cập (WCAG 2.5.3).
                      format(t.cell, {
                        day: longWeekday(d),
                        time: formatMinutes(m),
                        state: on ? t.cellOn : t.cellOff,
                      }) + (first ? `, ${rangeLabel({ start: m, end: rangeEnd(d, m) })}` : '')
                    }
                    onPointerDown={(e) => {
                      e.preventDefault()
                      setFocus({ day: d, minute: m })
                      const pos = { day: d, minute: m }
                      setDrag({ anchor: pos, current: pos, on: !cells.has(key) })
                    }}
                    onPointerEnter={() =>
                      drag && setDrag({ ...drag, current: { day: d, minute: m } })
                    }
                    onFocus={() => setFocus({ day: d, minute: m })}
                    onKeyDown={(e) => move(e, { day: d, minute: m })}
                    className={cn(
                      'relative h-7 cursor-pointer border-l border-border p-0 outline-none focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-inset',
                      m % 60 === 0 && 'border-t border-t-border',
                      on
                        ? 'bg-primary-soft shadow-[inset_2px_0_0_var(--primary)]'
                        : 'hover:bg-muted',
                    )}
                  >
                    {first && (
                      <span className="pointer-events-none absolute top-0.5 left-2 text-xs leading-tight font-medium text-foreground tabular-nums">
                        {rangeLabel({ start: m, end: rangeEnd(d, m) })}
                      </span>
                    )}
                  </td>
                )
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

const TIME_OPTIONS = Array.from({ length: LAST_END / STEP + 1 }, (_, i) => i * STEP)

/** < 768px: danh sách theo thứ, mỗi khung có 2 ô chọn giờ + nút bỏ. */
function DayList({
  cells,
  onChange,
}: {
  cells: Set<string>
  onChange: (next: Set<string>) => void
}) {
  const id = useId()
  const ranges = cellsToRanges(cells)
  const [adding, setAdding] = useState<{ day: number; start: number; end: number } | null>(null)
  const [error, setError] = useState<string | null>(null)

  const setRange = (r: Range, on: boolean) =>
    applyRect(cells, { day: r.day, minute: r.start }, { day: r.day, minute: r.end - STEP }, on)

  return (
    <ul className="flex flex-col rounded-card border border-border bg-surface">
      {WEEK_ORDER.map((d) => {
        const dayRanges = ranges.filter((r) => r.day === d)
        return (
          <li key={d} className="flex flex-col gap-3 border-b border-border p-4 last:border-b-0">
            <p className="font-semibold text-foreground">{longWeekday(d)}</p>
            {dayRanges.length === 0 && adding?.day !== d && (
              <p className="text-sm text-muted-foreground">{t.noRange}</p>
            )}
            {dayRanges.map((r) => (
              <div
                key={r.start}
                className="flex items-center justify-between rounded-control bg-primary-soft py-1 pr-1 pl-3 shadow-[inset_2px_0_0_var(--primary)]"
              >
                <span className="font-medium text-foreground tabular-nums">{rangeLabel(r)}</span>
                <Button
                  variant="ghost"
                  size="icon-sm"
                  aria-label={format(t.removeRange, { range: rangeLabel(r) })}
                  onClick={() => onChange(setRange(r, false))}
                >
                  <XIcon aria-hidden="true" />
                </Button>
              </div>
            ))}
            {adding?.day === d ? (
              <div className="flex flex-col gap-3">
                <div className="grid grid-cols-2 gap-3">
                  <label className="flex flex-col gap-1 text-sm text-foreground">
                    {t.from}
                    <NativeSelect
                      id={`${id}-${d}-from`}
                      value={adding.start}
                      onChange={(e) => setAdding({ ...adding, start: Number(e.target.value) })}
                    >
                      {TIME_OPTIONS.filter((m) => m <= LAST_CELL).map((m) => (
                        <option key={m} value={m}>
                          {formatMinutes(m)}
                        </option>
                      ))}
                    </NativeSelect>
                  </label>
                  <label className="flex flex-col gap-1 text-sm text-foreground">
                    {t.to}
                    <NativeSelect
                      id={`${id}-${d}-to`}
                      value={adding.end}
                      onChange={(e) => setAdding({ ...adding, end: Number(e.target.value) })}
                    >
                      {TIME_OPTIONS.filter((m) => m >= STEP).map((m) => (
                        <option key={m} value={m}>
                          {formatMinutes(m)}
                        </option>
                      ))}
                    </NativeSelect>
                  </label>
                </div>
                {error && (
                  <p role="alert" className="text-sm text-danger">
                    {error}
                  </p>
                )}
                <div className="flex gap-2">
                  <Button
                    variant="secondary"
                    size="sm"
                    onClick={() => {
                      setAdding(null)
                      setError(null)
                    }}
                  >
                    {strings.common.actions.cancel}
                  </Button>
                  <Button
                    size="sm"
                    onClick={() => {
                      if (adding.end <= adding.start) return setError(t.invalidRange)
                      onChange(setRange(adding, true))
                      setAdding(null)
                      setError(null)
                    }}
                  >
                    {t.addRange}
                  </Button>
                </div>
              </div>
            ) : (
              <Button
                variant="ghost"
                size="sm"
                className="self-start"
                onClick={() => {
                  setError(null)
                  setAdding({ day: d, start: 18 * 60, end: 21 * 60 })
                }}
              >
                <PlusIcon aria-hidden="true" />
                {t.addRange}
              </Button>
            )}
          </li>
        )
      })}
    </ul>
  )
}

function GridSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-6">
      <span className="sr-only">{t.loading}</span>
      <Skeleton className="h-9 w-72" />
      <Skeleton className="h-4 w-96 max-w-full" />
      <Skeleton className="h-[480px] w-full rounded-card" />
    </div>
  )
}

/**
 * Lịch rảnh `/gia-su-cua-toi/lich-ranh`: sửa cục bộ rồi `PUT` thay toàn bộ (khung liền kề được
 * gộp, muộn nhất 23:30). Rời trang khi chưa lưu ⇒ hỏi xác nhận.
 */
export function AvailabilityPage() {
  const profile = useMyTutorProfile()
  const hasProfile = Boolean(profile.data)
  const query = useMyAvailability(hasProfile)
  const save = useReplaceAvailability()
  const desktop = useMediaQuery('(min-width: 768px)')
  const { cells: saved, adjusted } = useMemo(() => normalizeSlots(query.data ?? []), [query.data])
  const [draft, setDraft] = useState<Set<string> | null>(null)
  const cells = draft ?? saved
  const dirty = draft !== null && !sameCells(draft, saved)
  const blocker = useBlocker(
    ({ currentLocation, nextLocation }) =>
      dirty && currentLocation.pathname !== nextLocation.pathname,
  )

  useEffect(() => {
    if (!dirty) return
    const warn = (e: BeforeUnloadEvent) => e.preventDefault()
    window.addEventListener('beforeunload', warn)
    return () => window.removeEventListener('beforeunload', warn)
  }, [dirty])

  if (profile.isPending || (hasProfile && query.isPending)) return <GridSkeleton />
  if (profile.isError || query.isError) {
    const error = profile.error ?? query.error
    return (
      <ErrorState
        error={error}
        title={t.errorTitle}
        onRetry={() => void (profile.isError ? profile.refetch() : query.refetch())}
      />
    )
  }
  if (!hasProfile) {
    return (
      <div className="flex flex-col gap-8">
        <PageHeader title={t.title} />
        <EmptyState
          title={t.noProfile}
          action={
            <Button asChild>
              <Link to="/gia-su-cua-toi/ho-so">{t.goProfile}</Link>
            </Button>
          }
        />
      </div>
    )
  }

  const ranges = cellsToRanges(cells)
  const hours = ranges.reduce((sum, r) => sum + (r.end - r.start), 0) / 60
  const tooMany = ranges.length > MAX_SLOTS

  const submit = () =>
    save.mutate(cellsToSlots(cells), {
      onSuccess: () => {
        setDraft(null)
        toast.success(t.saved)
      },
    })

  return (
    <div className={cn('flex flex-col gap-6', dirty && 'pb-24')}>
      <PageHeader
        title={t.title}
        description={desktop ? t.description : t.descriptionMobile}
        actions={
          <p className="text-sm text-muted-foreground tabular-nums sm:text-right">
            {format(t.summary, { count: ranges.length, hours: formatDecimal(hours) })}
          </p>
        }
      />
      {save.isError && <InlineAlert>{getErrorMessage(save.error)}</InlineAlert>}
      {adjusted.length > 0 && (
        <div
          role="status"
          className="flex flex-col gap-2 rounded-card border border-warning bg-surface p-4 text-sm text-foreground"
        >
          <p className="font-semibold">{t.adjustedTitle}</p>
          <ul className="flex list-disc flex-col gap-1 pl-5">
            {adjusted.map((a) => (
              <li key={`${a.day}-${a.original.start}`} className="tabular-nums">
                {format(a.rounded ? t.adjustedItem : t.adjustedDropped, {
                  day: longWeekday(a.day),
                  from: rangeLabel(a.original),
                  to: a.rounded ? rangeLabel(a.rounded) : '',
                })}
              </li>
            ))}
          </ul>
          <p className="text-muted-foreground">{t.adjustedHint}</p>
        </div>
      )}
      {ranges.length === 0 && (
        <p className="rounded-card border border-warning bg-surface p-4 text-sm text-foreground">
          {t.empty}
        </p>
      )}
      <p className="text-sm text-muted-foreground">
        {desktop ? t.help : null} {t.lastSlot}
      </p>
      {desktop ? (
        <WeekGrid cells={cells} onChange={setDraft} />
      ) : (
        <DayList cells={cells} onChange={setDraft} />
      )}

      {dirty && (
        <div className="fixed inset-x-0 bottom-[calc(4rem+env(safe-area-inset-bottom))] z-30 border-t border-border bg-surface shadow-soft md:bottom-0 md:left-[248px]">
          <div className="mx-auto flex max-w-5xl flex-col gap-3 px-4 py-3 sm:flex-row sm:items-center sm:justify-between sm:px-6 lg:px-8">
            <p role="status" className="text-sm text-foreground">
              {t.unsaved}
            </p>
            <div className="flex gap-2">
              <Button
                variant="secondary"
                onClick={() => setDraft(null)}
                disabled={save.isPending}
                className="flex-1 sm:flex-none"
              >
                <ArrowCounterClockwiseIcon aria-hidden="true" />
                {t.undo}
              </Button>
              <Button
                onClick={submit}
                disabled={save.isPending || tooMany}
                className="flex-1 sm:flex-none"
              >
                {save.isPending ? t.saving : t.save}
              </Button>
            </div>
          </div>
        </div>
      )}

      <AlertDialog open={blocker.state === 'blocked'}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.leaveTitle}</AlertDialogTitle>
            <AlertDialogDescription>{t.leaveBody}</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel onClick={() => blocker.reset?.()}>{t.stay}</AlertDialogCancel>
            <AlertDialogAction variant="danger" onClick={() => blocker.proceed?.()}>
              {t.leave}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
