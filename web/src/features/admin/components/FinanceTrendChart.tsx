import { useId, useState } from 'react'

import { ErrorState } from '@/components/ErrorState'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatShortDay, formatVnd, toMoney } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import { useFinanceTrend, type FinanceTrend } from '../queries'

import { compactVnd, niceMax } from './trendScale'

const t = strings.admin.trend
const METRICS = ['gatewayInflow', 'releasedToTutors', 'platformFees'] as const
type Metric = (typeof METRICS)[number]

// Hệ toạ độ SVG (viewBox), co giãn theo chiều rộng thẻ.
const W = 720
const H = 240
const PAD = { top: 12, right: 8, bottom: 28, left: 56 }

function Chart({ data, metric }: { data: FinanceTrend; metric: Metric }) {
  const [active, setActive] = useState<number | null>(null)
  const days = data.days
  const values = days.map((d) => toMoney(d[metric]))
  const top = niceMax(Math.max(...values))
  const plotW = W - PAD.left - PAD.right
  const plotH = H - PAD.top - PAD.bottom
  const slot = plotW / days.length
  const barW = Math.max(2, slot - 2) // khe 2px giữa các cột
  const y = (v: number) => PAD.top + plotH - (v / top) * plotH
  const total = values.reduce((a, b) => a + b, 0)
  const ticks = [0, 1, 2, 3, 4].map((i) => (top / 4) * i)
  const labelEvery = Math.ceil(days.length / 6)
  const a =
    active === null
      ? null
      : { day: days[active]!, value: values[active]!, x: PAD.left + slot * active + slot / 2 }

  return (
    // Màn hẹp: giữ bề rộng tối thiểu để chữ trục đọc được, cuộn ngang thay vì co nhỏ.
    <div className="-mx-1 overflow-x-auto px-1">
      <div className="relative min-w-[560px]">
        <svg
          viewBox={`0 0 ${W} ${H}`}
          // group (không phải img): img ẩn phần tử con khỏi trình đọc màn hình, mà từng cột cần đọc được.
          role="group"
          aria-label={t.chartLabel(t.metrics[metric], formatVnd(total))}
          className="h-auto w-full"
          onMouseLeave={() => setActive(null)}
        >
          {ticks.map((v) => (
            <g key={v}>
              <line
                x1={PAD.left}
                x2={W - PAD.right}
                y1={y(v)}
                y2={y(v)}
                className={v === 0 ? 'stroke-muted-foreground/60' : 'stroke-border'}
                strokeWidth={1}
              />
              <text
                x={PAD.left - 8}
                y={y(v) + 4}
                textAnchor="end"
                className="fill-muted-foreground text-[11px] tabular-nums"
              >
                {compactVnd(v)}
              </text>
            </g>
          ))}
          {days.map((d, i) => {
            const v = values[i]!
            const h = Math.max(0, y(0) - y(v))
            const x = PAD.left + slot * i + (slot - barW) / 2
            return (
              <g key={d.date}>
                {v > 0 && (
                  <path
                    // Cột bo 4px ở đầu, chân vuông bám trục.
                    d={roundedTop(x, y(v), barW, h, Math.min(4, barW / 2, h))}
                    className={cn(
                      'origin-bottom fill-primary transition-opacity duration-150 motion-safe:animate-[bar-grow_480ms_cubic-bezier(0.2,0,0,1)_both]',
                      active !== null && active !== i && 'opacity-45',
                    )}
                    style={{ animationDelay: `${i * 12}ms`, transformBox: 'fill-box' }}
                  />
                )}
                {i % labelEvery === 0 && (
                  <text
                    x={PAD.left + slot * i + slot / 2}
                    y={H - 8}
                    textAnchor="middle"
                    className="fill-muted-foreground text-[11px]"
                  >
                    {`${d.date.slice(8, 10)}/${d.date.slice(5, 7)}`}
                  </text>
                )}
                {/* Vùng chạm cao hết khung, rộng hết khe: dễ trỏ hơn chính cột. */}
                <rect
                  role="img"
                  x={PAD.left + slot * i}
                  y={PAD.top}
                  width={slot}
                  height={plotH}
                  fill="transparent"
                  onMouseEnter={() => setActive(i)}
                  onFocus={() => setActive(i)}
                  onBlur={() => setActive(null)}
                  tabIndex={0}
                  aria-label={`${formatShortDay(d.date)}: ${formatVnd(v)}`}
                  className="outline-none focus-visible:stroke-ring focus-visible:stroke-2"
                />
              </g>
            )
          })}
        </svg>
        {a && (
          <div
            role="status"
            className="pointer-events-none absolute top-0 z-10 -translate-x-1/2 rounded-md border border-border bg-surface px-3 py-2 text-sm shadow-md"
            style={{ left: `${(a.x / W) * 100}%` }}
          >
            <div className="text-xs text-muted-foreground">{formatShortDay(a.day.date)}</div>
            <div className="font-semibold text-foreground tabular-nums">{formatVnd(a.value)}</div>
          </div>
        )}
      </div>
    </div>
  )
}

function roundedTop(x: number, top: number, w: number, h: number, r: number): string {
  const bottom = top + h
  return `M${x},${bottom} V${top + r} Q${x},${top} ${x + r},${top} H${x + w - r} Q${x + w},${top} ${x + w},${top + r} V${bottom} Z`
}

/** Biểu đồ cột dòng tiền 30 ngày (một chuỗi, chọn số liệu bằng nút), có tooltip, phím Tab và bảng thay thế. */
export function FinanceTrendChart() {
  const trend = useFinanceTrend()
  const [metric, setMetric] = useState<Metric>('gatewayInflow')
  const [table, setTable] = useState(false)
  const titleId = useId()

  const values = trend.data?.days.map((d) => toMoney(d[metric])) ?? []
  const total = values.reduce((a, b) => a + b, 0)

  return (
    <section
      aria-labelledby={titleId}
      className="flex flex-col gap-4 rounded-card border border-border bg-surface p-4 sm:p-5"
    >
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div className="flex flex-col gap-1">
          <h2 id={titleId} className="text-xl font-semibold text-foreground">
            {t.title}
          </h2>
          <p className="text-sm text-muted-foreground">
            {t.total}:{' '}
            <span className="font-display text-lg font-extrabold text-foreground tabular-nums">
              {trend.data ? formatVnd(total) : '…'}
            </span>
          </p>
        </div>
        <div
          role="radiogroup"
          aria-label={t.metricLabel}
          className="grid w-full grid-cols-3 gap-1 rounded-full border border-border p-1 sm:w-auto"
        >
          {METRICS.map((m) => (
            <button
              key={m}
              type="button"
              role="radio"
              aria-checked={metric === m}
              onClick={() => setMetric(m)}
              className={cn(
                'min-h-9 rounded-full px-2 text-xs font-medium whitespace-nowrap transition-colors duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring sm:px-3 sm:text-sm',
                metric === m
                  ? 'bg-primary text-primary-foreground'
                  : 'text-muted-foreground hover:text-foreground',
              )}
            >
              {t.metrics[m]}
            </button>
          ))}
        </div>
      </div>

      {trend.isError ? (
        <ErrorState error={trend.error} title={t.errorTitle} onRetry={() => trend.refetch()} />
      ) : !trend.data ? (
        <Skeleton className="aspect-[3/1] w-full" />
      ) : total === 0 ? (
        <p className="py-10 text-center text-sm text-muted-foreground">{t.empty}</p>
      ) : (
        <Chart key={metric} data={trend.data} metric={metric} />
      )}

      {trend.data && total > 0 && (
        <div className="flex flex-col gap-2">
          <button
            type="button"
            onClick={() => setTable((v) => !v)}
            aria-expanded={table}
            className="self-start text-sm font-medium text-primary underline-offset-4 hover:underline"
          >
            {table ? t.hideTable : t.showTable}
          </button>
          {table && (
            <div className="max-h-64 overflow-auto rounded-md border border-border">
              <table className="w-full text-sm">
                <thead className="sticky top-0 bg-surface">
                  <tr className="border-b border-border text-left text-muted-foreground">
                    <th className="px-3 py-2 font-medium">{t.date}</th>
                    <th className="px-3 py-2 text-right font-medium">{t.amount}</th>
                  </tr>
                </thead>
                <tbody>
                  {trend.data.days.map((d, i) => (
                    <tr key={d.date} className="border-b border-border last:border-b-0">
                      <td className="px-3 py-1.5">{formatShortDay(d.date)}</td>
                      <td className="px-3 py-1.5 text-right tabular-nums">
                        {formatVnd(values[i])}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}
    </section>
  )
}
