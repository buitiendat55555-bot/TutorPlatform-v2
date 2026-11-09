import { useState, type ReactNode } from 'react'

import { Checkbox } from '@/components/ui/checkbox'
import { cn } from '@/lib/cn'
import { formatDateTime, toVnDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { StudyPlan, Summary } from '../api'

const s = strings.ai.summary
const p = strings.ai.plan

/** Tóm tắt buổi (thiết kế §2.6): ý chính đánh số, thuật ngữ dạng danh sách định nghĩa, bài về nhà. */
export function SummaryView({
  summary,
  createdAt,
  footer,
}: {
  summary: Summary
  createdAt: string
  footer?: ReactNode
}) {
  return (
    <article className="flex flex-col gap-5 rounded-card border border-border bg-surface p-5">
      <section>
        <h3 className="text-lg font-semibold text-foreground">{s.keyPoints}</h3>
        <ol className="mt-2 flex list-decimal flex-col gap-1.5 pl-6 marker:text-muted-foreground">
          {summary.keyPoints.map((k, i) => (
            <li key={i} className="text-foreground">
              {k}
            </li>
          ))}
        </ol>
      </section>
      {summary.terms.length > 0 && (
        <section>
          <h3 className="text-lg font-semibold text-foreground">{s.terms}</h3>
          <dl className="mt-2 grid gap-x-4 gap-y-2 sm:grid-cols-[max-content_1fr]">
            {summary.terms.map((term, i) => (
              <div key={i} className="contents">
                <dt className="font-medium text-foreground">{term.term}</dt>
                <dd className="text-muted-foreground">{term.meaning}</dd>
              </div>
            ))}
          </dl>
        </section>
      )}
      {summary.homework.length > 0 && (
        <section>
          <h3 className="text-lg font-semibold text-foreground">{s.homework}</h3>
          <ul className="mt-2 flex list-disc flex-col gap-1.5 pl-6 marker:text-muted-foreground">
            {summary.homework.map((h, i) => (
              <li key={i} className="text-foreground">
                {h}
              </li>
            ))}
          </ul>
        </section>
      )}
      <div className="flex flex-wrap items-center justify-between gap-3 border-t border-border pt-3">
        <p className="text-xs text-muted-foreground">
          {format(s.meta, { date: formatDateTime(createdAt) })}
          {summary.citations.length > 0 && (
            <> · {summary.citations.map((c) => `[${Number(c)}]`).join(' ')}</>
          )}
        </p>
        {footer}
      </div>
    </article>
  )
}

function duration(minutes: number) {
  const h = Math.floor(minutes / 60)
  const m = minutes % 60
  return h ? `${h} giờ${m ? ` ${m}` : ''}` : format(p.minutes, { count: m })
}

/**
 * Kế hoạch theo tuần (thiết kế §2.7): dòng thời gian dọc, mỗi tuần viền trái 2px (`primary` cho
 * tuần hiện tại tính từ ngày tạo). Dấu tích chỉ lưu trên trình duyệt.
 */
export function StudyPlanView({
  id,
  plan,
  createdAt,
}: {
  id: string
  plan: StudyPlan
  createdAt: string
}) {
  const storageKey = `tp.ai.plan.${id}`
  const [done, setDone] = useState<Record<string, boolean>>(() => {
    try {
      return JSON.parse(localStorage.getItem(storageKey) ?? '{}') as Record<string, boolean>
    } catch {
      return {}
    }
  })
  const start = toVnDate(createdAt)
  const startDay = Date.UTC(start.year, start.month - 1, start.day)
  const today = toVnDate(Date.now())
  const currentWeek =
    Math.floor((Date.UTC(today.year, today.month - 1, today.day) - startDay) / (7 * 86_400_000)) + 1

  function toggle(key: string, value: boolean) {
    const next = { ...done, [key]: value }
    setDone(next)
    try {
      localStorage.setItem(storageKey, JSON.stringify(next))
    } catch {
      // bỏ qua
    }
  }

  return (
    <div className="flex flex-col gap-6">
      <ol className="flex flex-col gap-6">
        {plan.weeks.map((w) => {
          const week = Number(w.week)
          const total = w.tasks.reduce((sum, task) => sum + Number(task.minutes), 0)
          return (
            <li
              key={week}
              className={cn(
                'border-l-2 pl-4',
                week === currentWeek ? 'border-primary' : 'border-border',
              )}
            >
              <div className="flex flex-wrap items-baseline justify-between gap-2">
                <h3 className="font-sans text-sm font-semibold tracking-wide text-foreground uppercase">
                  {format(p.week, { week })} · <span className="normal-case">{w.focus}</span>
                </h3>
                <span className="text-sm text-muted-foreground tabular-nums">
                  {duration(total)}
                </span>
              </div>
              <ul className="mt-3 flex flex-col gap-2">
                {w.tasks.map((task, i) => {
                  const key = `${week}-${i}`
                  const checkId = `${id}-${key}`
                  return (
                    <li key={key} className="flex items-start gap-3">
                      <Checkbox
                        id={checkId}
                        checked={!!done[key]}
                        onCheckedChange={(v) => toggle(key, v === true)}
                        className="mt-0.5"
                      />
                      <label
                        htmlFor={checkId}
                        className={cn(
                          'text-sm text-foreground',
                          done[key] && 'text-muted-foreground line-through',
                        )}
                      >
                        {task.title}{' '}
                        <span className="text-muted-foreground tabular-nums">
                          ({format(p.minutes, { count: Number(task.minutes) })}) ·{' '}
                          {p.taskKinds[task.kind] ?? task.kind}
                        </span>
                      </label>
                    </li>
                  )
                })}
              </ul>
            </li>
          )
        })}
      </ol>
      {plan.tips.length > 0 && (
        <section className="rounded-card border border-border bg-surface p-4">
          <h3 className="text-base font-semibold text-foreground">{p.tips}</h3>
          <ul className="mt-2 flex list-disc flex-col gap-1 pl-6 text-sm text-foreground marker:text-muted-foreground">
            {plan.tips.map((tip, i) => (
              <li key={i}>{tip}</li>
            ))}
          </ul>
        </section>
      )}
      <p className="text-xs text-muted-foreground">{p.savedLocal}</p>
    </div>
  )
}
