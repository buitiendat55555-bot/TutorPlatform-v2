import { useSearchParams } from 'react-router'

import { DataTable, type Column } from '@/components/DataTable'
import { DateTime } from '@/components/DateTime'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { StatusBadge, type StatusTone } from '@/components/StatusBadge'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import {
  AI_PERIODS,
  formatDay,
  formatMs,
  healthState,
  parsePeriod,
  percent,
  toCount,
  type AiPeriod,
} from '../aiOverview'
import { displayDate, vnIsoDate } from '../dates'
import { useAiOverview, type AiOverview, type AiOverviewDay } from '../queries'

const t = strings.admin.ai

function PeriodSwitch({ value, onChange }: { value: AiPeriod; onChange: (p: AiPeriod) => void }) {
  return (
    <div
      role="group"
      aria-label={t.periodLabel}
      className="inline-flex w-fit gap-1 rounded-control border border-border bg-surface p-1"
    >
      {AI_PERIODS.map((p) => {
        const selected = p === value
        return (
          <button
            key={p}
            type="button"
            aria-pressed={selected}
            onClick={() => onChange(p)}
            className={cn(
              'min-h-11 rounded-[6px] px-3 text-sm whitespace-nowrap tabular-nums transition-colors duration-150 ease-standard outline-none focus-visible:ring-2 focus-visible:ring-primary/40 sm:min-h-9',
              selected
                ? 'bg-primary-soft font-semibold text-primary'
                : 'text-muted-foreground hover:text-foreground',
            )}
          >
            {format(t.period, { days: p })}
          </button>
        )
      })}
    </div>
  )
}

function HealthCard({ data }: { data: AiOverview | undefined }) {
  const health = data?.health
  const state = health ? healthState(health) : null
  const model = (name: string, ready: boolean) => (
    <span className="flex flex-wrap items-center gap-2">
      <span className="font-mono text-sm break-all text-foreground">{name || '—'}</span>
      <StatusBadge tone={ready ? 'success' : 'warning'}>
        {ready ? t.health.modelReady : t.health.modelNotReady}
      </StatusBadge>
    </span>
  )
  return (
    <section
      aria-labelledby="ai-health-title"
      className="flex flex-col gap-4 rounded-card border border-border bg-surface p-4 sm:p-5"
    >
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 id="ai-health-title" className="text-xl font-semibold text-foreground">
          {t.health.title}
        </h2>
        {state ? (
          <span role="status">
            <StatusBadge tone={state.tone} className="text-sm">
              {state.label}
            </StatusBadge>
          </span>
        ) : (
          <Skeleton className="h-6 w-24" />
        )}
      </div>
      <dl className="grid gap-x-8 gap-y-3 text-sm sm:grid-cols-2">
        {[
          [
            t.health.provider,
            health ? <span className="text-foreground">{health.provider}</span> : null,
          ],
          [t.health.chatModel, health ? model(health.chatModel, health.chatModelReady) : null],
          [
            t.health.embeddingModel,
            health ? model(health.embeddingModel, health.embeddingModelReady) : null,
          ],
          [t.health.checkedAt, health ? <DateTime value={health.checkedAt} /> : null],
        ].map(([label, value], i) => (
          <div key={i} className="flex flex-col gap-1">
            <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
              {label}
            </dt>
            <dd className="text-foreground">{value ?? <Skeleton className="h-5 w-40" />}</dd>
          </div>
        ))}
      </dl>
    </section>
  )
}

/** Số lớn đậm `font-display`, đơn vị (ms, s) nhỏ hơn bằng chữ sans để không lệch nhịp. */
function TileValue({ value }: { value: string }) {
  const m = /^(.*\d)\s+(ms|s)$/.exec(value)
  if (!m) return value
  return (
    <>
      {m[1]}
      <span className="ml-1 font-sans text-base font-medium text-muted-foreground">{m[2]}</span>
    </>
  )
}

function Tiles({ data }: { data: AiOverview | undefined }) {
  const requests = toCount(data?.requests)
  const completed = toCount(data?.completed)
  const problems = data
    ? toCount(data.moderated) +
      toCount(data.failed) +
      toCount(data.timedOut) +
      toCount(data.cancelled)
    : 0
  const tiles: { key: string; label: string; value: string; detail: string }[] = data
    ? [
        {
          key: 'requests',
          label: t.stats.requests,
          value: formatNumber(requests),
          detail: format(t.stats.tokens, {
            count: formatNumber(data.perDay.reduce((sum, d) => sum + toCount(d.outputTokens), 0)),
          }),
        },
        {
          key: 'completed',
          label: t.stats.completed,
          value: formatNumber(completed),
          detail: format(t.stats.completedRate, { rate: percent(completed, requests) }),
        },
        {
          key: 'ttft',
          label: t.stats.ttft,
          value: data.ttft.p50Ms == null ? '—' : formatMs(data.ttft.p50Ms),
          detail:
            toCount(data.ttft.samples) > 0
              ? `${format(t.stats.ttftValue, { p50: formatMs(data.ttft.p50Ms), p95: formatMs(data.ttft.p95Ms) })} · ${format(t.stats.ttftSamples, { count: formatNumber(toCount(data.ttft.samples)) })}`
              : t.stats.ttftNone,
        },
        {
          key: 'problems',
          label: t.stats.problems,
          value: formatNumber(problems),
          detail: format(t.stats.problemsDetail, {
            moderated: toCount(data.moderated),
            failed: toCount(data.failed),
            timedOut: toCount(data.timedOut),
            cancelled: toCount(data.cancelled),
          }),
        },
      ]
    : []
  return (
    <dl
      aria-label={t.stats.label}
      aria-busy={!data}
      className="grid grid-cols-1 overflow-hidden rounded-card border border-border bg-surface min-[420px]:grid-cols-2 lg:grid-cols-4"
    >
      {(data ? tiles : [0, 1, 2, 3]).map((tile, i) => (
        <div
          key={typeof tile === 'number' ? tile : tile.key}
          className={cn(
            'flex flex-col gap-2 border-border p-4 sm:p-5',
            i > 0 && 'border-t',
            'min-[420px]:border-t-0',
            i % 2 === 1 && 'min-[420px]:border-l',
            i >= 2 && 'min-[420px]:border-t lg:border-t-0',
            i === 2 && 'lg:border-l',
          )}
        >
          {typeof tile === 'number' ? (
            <>
              <Skeleton className="h-4 w-24" />
              <Skeleton className="h-8 w-20" />
              <Skeleton className="h-4 w-32" />
            </>
          ) : (
            <>
              <dt className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                {tile.label}
              </dt>
              <dd className="flex flex-col gap-1">
                <span className="font-display text-2xl font-extrabold text-foreground tabular-nums">
                  <TileValue value={tile.value} />
                </span>
                <span className="text-sm text-muted-foreground tabular-nums">{tile.detail}</span>
              </dd>
            </>
          )}
        </div>
      ))}
    </dl>
  )
}

const DOC_TONES: Record<'pending' | 'processing' | 'ready' | 'failed', StatusTone> = {
  pending: 'muted',
  processing: 'warning',
  ready: 'success',
  failed: 'danger',
}

function Documents({ data }: { data: AiOverview | undefined }) {
  return (
    <section aria-labelledby="ai-docs-title" className="flex flex-col gap-3">
      <h2 id="ai-docs-title" className="text-xl font-semibold text-foreground">
        {t.documents.title}
      </h2>
      <ul className="flex flex-wrap gap-2">
        {(Object.keys(DOC_TONES) as (keyof typeof DOC_TONES)[]).map((k) => (
          <li
            key={k}
            className="flex items-center gap-3 rounded-control border border-border bg-surface px-3 py-2"
          >
            <StatusBadge tone={DOC_TONES[k]}>{t.documents[k]}</StatusBadge>
            {data ? (
              <span className="font-semibold text-foreground tabular-nums">
                {formatNumber(toCount(data.documents[k]))}
              </span>
            ) : (
              <Skeleton className="h-5 w-8" />
            )}
          </li>
        ))}
      </ul>
    </section>
  )
}

const count = (v: number | string) => formatNumber(toCount(v))

const columns: Column<AiOverviewDay>[] = [
  { key: 'day', header: t.perDay.day, cell: (d) => formatDay(d.day), mobile: 'title' },
  {
    key: 'requests',
    header: t.perDay.requests,
    cell: (d) => count(d.requests),
    numeric: true,
    mobile: 'meta',
  },
  { key: 'completed', header: t.perDay.completed, cell: (d) => count(d.completed), numeric: true },
  // Màn hẹp: bốn cột "không trọn vẹn" ẩn khỏi thẻ (tổng đã có ở ô số liệu) để thẻ ngày gọn.
  ...(['moderated', 'failed', 'timedOut', 'cancelled'] as const).map(
    (k): Column<AiOverviewDay> => ({
      key: k,
      header: t.perDay[k],
      cell: (d) => count(d[k]),
      numeric: true,
      mobile: 'hide',
    }),
  ),
  {
    key: 'outputTokens',
    header: t.perDay.outputTokens,
    cell: (d) => count(d.outputTokens),
    numeric: true,
    mobile: 'meta',
  },
]

function PerDay({ data, days }: { data: AiOverview | undefined; days: number }) {
  return (
    <section aria-labelledby="ai-days-title" className="flex flex-col gap-3">
      <h2 id="ai-days-title" className="text-xl font-semibold text-foreground">
        {t.perDay.title}
      </h2>
      {!data ? (
        <div role="status" className="flex flex-col gap-2">
          <span className="sr-only">{strings.common.states.loading}</span>
          {[0, 1, 2, 3, 4].map((i) => (
            <Skeleton key={i} className="h-12 w-full" />
          ))}
        </div>
      ) : toCount(data.requests) === 0 ? (
        <EmptyState title={format(t.perDay.empty, { days })} description={t.perDay.emptyHint} />
      ) : (
        // Mới nhất lên đầu (API trả cũ nhất trước).
        <DataTable
          caption={t.perDay.caption}
          columns={columns}
          rows={[...data.perDay].reverse()}
          rowKey={(d) => d.day}
        />
      )}
    </section>
  )
}

/**
 * Tổng quan trợ giảng AI `/quan-tri/tro-giang` (thiết kế ai-screens §2.10): trạng thái máy chạy mô
 * hình, số lượt trả lời, TTFT p50/p95, lượt không trọn vẹn, tài liệu theo trạng thái, bảng theo
 * ngày (giờ VN). Chỉ số liệu tổng hợp — API không trả nội dung hội thoại.
 */
export function AiOverviewPage() {
  const [params, setParams] = useSearchParams()
  const days = parsePeriod(params.get('ngay'))
  const overview = useAiOverview(days)
  const data = overview.data

  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        title={t.title}
        description={
          <>
            {t.privacy}
            {data && (
              <span className="block text-sm">
                {format(t.range, {
                  from: displayDate(vnIsoDate(Date.parse(data.from))),
                  to: displayDate(vnIsoDate(Date.parse(data.to))),
                })}
              </span>
            )}
          </>
        }
        actions={
          <PeriodSwitch
            value={days}
            onChange={(p) => setParams(p === 7 ? {} : { ngay: String(p) }, { replace: true })}
          />
        }
      />

      {overview.isError && !data ? (
        <ErrorState
          error={overview.error}
          title={t.errorTitle}
          onRetry={() => overview.refetch()}
        />
      ) : (
        <div
          className={cn(
            'flex flex-col gap-8 transition-opacity',
            overview.isPlaceholderData && 'opacity-60',
          )}
        >
          <HealthCard data={data} />
          <Tiles data={data} />
          <Documents data={data} />
          <PerDay data={data} days={days} />
        </div>
      )}
    </div>
  )
}
