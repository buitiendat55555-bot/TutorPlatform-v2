import { CheckCircleIcon, ShieldCheckIcon, XCircleIcon } from '@phosphor-icons/react'
import { useState, type FormEvent } from 'react'
import { useSearchParams } from 'react-router'

import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { InlineAlert } from '@/components/InlineAlert'
import { Money } from '@/components/Money'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { StatTiles } from '../components/StatTiles'
import { displayDate, isValidRange, presetRange, type RangePreset } from '../dates'
import {
  useFinanceSummary,
  useLedgerIntegrity,
  type FinanceSummary,
  type IntegrityReport,
} from '../queries'

const t = strings.admin.finance
const DATE_RE = /^\d{4}-\d{2}-\d{2}$/
const PRESETS: readonly RangePreset[] = ['d7', 'd30', 'month']

function Flows({ s }: { s: FinanceSummary | undefined }) {
  const rows: [string, number | string | undefined][] = [
    [t.flows.walletPayments, s?.walletPayments],
    [t.flows.refunded, s?.refunded],
    [t.flows.promotionsFunded, s?.promotionsFunded],
    [t.flows.withdrawn, s?.withdrawn],
    [
      format(t.flows.pendingWithdrawals, { count: s ? Number(s.pendingWithdrawalCount) : 0 }),
      s?.pendingWithdrawals,
    ],
  ]
  return (
    <section aria-labelledby="flows-title" className="flex flex-col gap-3">
      <h2 id="flows-title" className="text-xl font-semibold text-foreground">
        {t.flowsTitle}
      </h2>
      <dl className="divide-y divide-border rounded-card border border-border bg-surface">
        {rows.map(([label, value]) => (
          <div key={label} className="flex items-baseline justify-between gap-4 px-4 py-3 sm:px-5">
            <dt className="text-sm text-muted-foreground">{label}</dt>
            <dd className="font-semibold text-foreground">
              {value === undefined ? <Skeleton className="h-5 w-24" /> : <Money value={value} />}
            </dd>
          </div>
        ))}
      </dl>
      <p className="max-w-[75ch] text-sm text-muted-foreground">
        {t.nowNote} {t.promotionsNote}
      </p>
    </section>
  )
}

function IntegrityResult({ report }: { report: IntegrityReport }) {
  const failed = report.checks.filter((c) => !c.ok)
  return (
    <div
      role={report.ok ? 'status' : 'alert'}
      className={cn(
        'flex flex-col gap-4 rounded-card border bg-surface p-4 sm:p-5',
        report.ok ? 'border-success' : 'border-danger',
      )}
    >
      <div className="flex items-start gap-2">
        {report.ok ? (
          <CheckCircleIcon size={20} aria-hidden="true" className="mt-0.5 shrink-0 text-success" />
        ) : (
          <XCircleIcon size={20} aria-hidden="true" className="mt-0.5 shrink-0 text-danger" />
        )}
        <p className="font-semibold text-foreground">
          {report.ok ? t.allOk : format(t.notOk, { count: failed.length })}
          <span className="block text-sm font-normal text-muted-foreground sm:ml-2 sm:inline">
            {t.checkedAt} <DateTime value={report.checkedAt} />
          </span>
        </p>
      </div>
      <ul aria-label={t.integrityTitle} className="flex flex-col gap-2">
        {/* Mục lệch lên đầu để thấy ngay. */}
        {[...failed, ...report.checks.filter((c) => c.ok)].map((c) => (
          <li
            key={c.name}
            className={cn(
              'flex gap-3 rounded-control px-3 py-2 text-sm',
              c.ok ? 'text-foreground' : 'bg-danger/12 text-foreground',
            )}
          >
            {c.ok ? (
              <CheckCircleIcon
                size={18}
                aria-hidden="true"
                className="mt-0.5 shrink-0 text-success"
              />
            ) : (
              <XCircleIcon size={18} aria-hidden="true" className="mt-0.5 shrink-0 text-danger" />
            )}
            <div className="min-w-0">
              <p>
                <span className="sr-only">{c.ok ? t.checkOk : t.checkFail}: </span>
                {t.checks[c.name] ?? c.name}
              </p>
              {!c.ok && <p className="mt-1 break-words text-muted-foreground">{c.detail}</p>}
            </div>
          </li>
        ))}
      </ul>
    </div>
  )
}

/**
 * Tài chính `/quan-tri/tai-chinh` (thiết kế §4.13): tổng hợp theo khoảng ngày (URL `?tu=&den=`,
 * trống ⇒ 30 ngày mặc định của API) và kiểm tra toàn vẹn sổ cái khi admin bấm.
 */
export function FinancePage() {
  const [params, setParams] = useSearchParams()
  const fromParam = params.get('tu') ?? ''
  const toParam = params.get('den') ?? ''
  const valid = DATE_RE.test(fromParam) && DATE_RE.test(toParam)
  const range = valid ? { from: fromParam, to: toParam } : { from: '', to: '' }
  const summary = useFinanceSummary(range)
  const integrity = useLedgerIntegrity()
  const [draftState, setDraft] = useState(range)
  // Chưa chọn khoảng ⇒ hiện khoảng mặc định API đã dùng (30 ngày) trong ô ngày.
  const draft =
    !draftState.from && !draftState.to && summary.data
      ? { from: summary.data.from, to: summary.data.to }
      : draftState
  const [rangeError, setRangeError] = useState(false)

  const apply = (r: { from: string; to: string }) => {
    if (!isValidRange(r.from, r.to)) {
      setRangeError(true)
      return
    }
    setRangeError(false)
    setDraft(r)
    setParams({ tu: r.from, den: r.to })
  }
  const onSubmit = (e: FormEvent) => {
    e.preventDefault()
    apply(draft)
  }

  const shown = summary.data
  return (
    <div className="flex flex-col gap-8">
      <PageHeader
        title={t.title}
        description={
          shown
            ? `${t.description} ${format(t.range, { from: displayDate(shown.from), to: displayDate(shown.to) })}.`
            : t.description
        }
      />

      <form
        noValidate
        onSubmit={onSubmit}
        aria-label={t.rangeLabel}
        className="flex flex-col gap-3 lg:flex-row lg:items-end"
      >
        <div className="grid grid-cols-2 gap-3 sm:flex sm:items-end">
          <div className="flex flex-col gap-2">
            <Label htmlFor="fin-from">{t.from}</Label>
            <Input
              id="fin-from"
              type="date"
              value={draft.from}
              onChange={(e) => setDraft({ ...draft, from: e.target.value })}
            />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="fin-to">{t.to}</Label>
            <Input
              id="fin-to"
              type="date"
              value={draft.to}
              onChange={(e) => setDraft({ ...draft, to: e.target.value })}
            />
          </div>
          <Button type="submit" variant="secondary" className="col-span-2 sm:col-span-1">
            {t.apply}
          </Button>
        </div>
        <div
          role="group"
          aria-label={t.presetsLabel}
          className="inline-flex w-fit gap-1 rounded-control border border-border bg-surface p-1 lg:ml-auto"
        >
          {PRESETS.map((p) => {
            const r = presetRange(p)
            const selected = !!shown && shown.from === r.from && shown.to === r.to
            return (
              <button
                key={p}
                type="button"
                aria-pressed={selected}
                onClick={() => apply(r)}
                className={cn(
                  'min-h-11 rounded-[6px] px-3 text-sm whitespace-nowrap transition-colors duration-150 ease-standard outline-none focus-visible:ring-2 focus-visible:ring-primary/40 sm:min-h-9',
                  selected
                    ? 'bg-primary-soft font-semibold text-primary'
                    : 'text-muted-foreground hover:text-foreground',
                )}
              >
                {t.presets[p]}
              </button>
            )
          })}
        </div>
      </form>
      {rangeError && <InlineAlert>{t.rangeInvalid}</InlineAlert>}

      {summary.isError ? (
        <ErrorState error={summary.error} title={t.errorTitle} onRetry={() => summary.refetch()} />
      ) : (
        <div className={cn('flex flex-col gap-8', summary.isPlaceholderData && 'opacity-60')}>
          <StatTiles summary={shown} />
          <Flows s={shown} />
        </div>
      )}

      <section aria-labelledby="integrity-title" className="flex flex-col gap-3">
        <div className="flex flex-col gap-3 sm:flex-row sm:items-start sm:justify-between">
          <div>
            <h2 id="integrity-title" className="text-xl font-semibold text-foreground">
              {t.integrityTitle}
            </h2>
            <p className="mt-1 max-w-[60ch] text-sm text-muted-foreground">{t.integrityHint}</p>
          </div>
          <Button onClick={() => void integrity.refetch()} disabled={integrity.isFetching}>
            <ShieldCheckIcon aria-hidden="true" />
            {integrity.isFetching ? t.running : t.runCheck}
          </Button>
        </div>
        {integrity.isError && !integrity.isFetching ? (
          <ErrorState
            error={integrity.error}
            title={t.integrityError}
            onRetry={() => integrity.refetch()}
          />
        ) : (
          integrity.data && <IntegrityResult report={integrity.data} />
        )}
      </section>
    </div>
  )
}
