import { longWeekday, shortWeekday } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import type { AvailabilitySlot } from '../queries'
import { DAY_INDEX, minutesOf, formatMinutes } from '../time'

const t = strings.public.profile

/** Thứ tự hiển thị T2 → CN. */
const WEEK_ORDER = [1, 2, 3, 4, 5, 6, 0] as const

const PERIODS = [
  { key: 'morning', from: 0, to: 12 * 60 },
  { key: 'afternoon', from: 12 * 60, to: 18 * 60 },
  { key: 'evening', from: 18 * 60, to: 24 * 60 },
] as const

interface Range {
  start: number
  end: number
}

function byWeekday(slots: readonly AvailabilitySlot[]): Map<number, Range[]> {
  const map = new Map<number, Range[]>()
  for (const s of slots) {
    const day = DAY_INDEX[s.dayOfWeek]
    const list = map.get(day) ?? []
    list.push({ start: minutesOf(s.startTime), end: minutesOf(s.endTime) })
    map.set(day, list)
  }
  for (const list of map.values()) list.sort((a, b) => a.start - b.start)
  return map
}

const label = (r: Range) => `${formatMinutes(r.start)}–${formatMinutes(r.end)}`

/**
 * Lịch rảnh hằng tuần (thiết kế §4.3), theo giờ Việt Nam như backend lưu. ≥ 640px: bảng buổi ×
 * thứ, ô rảnh nền `primary-soft` kèm giờ; nhỏ hơn: danh sách theo ngày.
 */
export function AvailabilityWeek({ slots }: { slots: readonly AvailabilitySlot[] }) {
  if (slots.length === 0) return <p className="text-muted-foreground">{t.availabilityEmpty}</p>
  const days = byWeekday(slots)

  return (
    <div className="flex flex-col gap-3">
      <table className="hidden w-full table-fixed border-separate border-spacing-1 text-sm sm:table">
        <thead>
          <tr>
            <th scope="col" className="w-16">
              <span className="sr-only">{t.availability}</span>
            </th>
            {WEEK_ORDER.map((d) => (
              <th
                key={d}
                scope="col"
                className="pb-1 text-center text-xs font-semibold text-muted-foreground"
              >
                <abbr title={longWeekday(d)} className="no-underline">
                  {shortWeekday(d)}
                </abbr>
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {PERIODS.map((p) => (
            <tr key={p.key}>
              <th scope="row" className="pr-2 text-left text-xs font-medium text-muted-foreground">
                {t.periods[p.key]}
              </th>
              {WEEK_ORDER.map((d) => {
                const hits = (days.get(d) ?? []).filter((r) => r.start < p.to && r.end > p.from)
                return (
                  <td
                    key={d}
                    className={
                      hits.length > 0
                        ? 'h-12 rounded-control bg-primary-soft px-1 text-center align-middle text-xs leading-tight text-foreground tabular-nums'
                        : 'h-12 rounded-control border border-dashed border-border'
                    }
                  >
                    {hits.length > 0 ? (
                      hits.map((r) => (
                        <span key={r.start} className="block">
                          {label(r)}
                        </span>
                      ))
                    ) : (
                      <span className="sr-only">—</span>
                    )}
                  </td>
                )
              })}
            </tr>
          ))}
        </tbody>
      </table>

      <ul className="flex flex-col divide-y divide-border rounded-card border border-border sm:hidden">
        {WEEK_ORDER.filter((d) => days.has(d)).map((d) => (
          <li key={d} className="flex items-baseline justify-between gap-4 px-4 py-3">
            <span className="font-medium text-foreground">{longWeekday(d)}</span>
            <span className="text-right text-sm text-foreground tabular-nums">
              {(days.get(d) ?? []).map(label).join(', ')}
            </span>
          </li>
        ))}
      </ul>
      <p className="text-sm text-muted-foreground">{t.availabilityNote}</p>
    </div>
  )
}
