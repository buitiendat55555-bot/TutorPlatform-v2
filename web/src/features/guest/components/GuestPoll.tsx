import { CheckCircleIcon, ChartBarHorizontalIcon } from '@phosphor-icons/react'

import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import type { Poll } from '../types'

const t = strings.guest.poll

const percent = (votes: number, total: number) => (total ? Math.round((votes / total) * 100) : 0)

/**
 * Kết quả bình chọn dạng thanh ngang (một chuỗi, màu chính): mỗi lựa chọn ghi rõ chữ + phần trăm + số lượt, nên không
 * cần chú giải. Thanh rộng ra mượt khi có phiếu mới (tắt khi giảm chuyển động). Dùng chung cho trang khách và máy chiếu.
 */
export function PollBars({
  poll,
  myVote,
  large = false,
}: {
  poll: Poll
  myVote?: number | null
  large?: boolean
}) {
  return (
    <ul className="flex flex-col gap-3">
      {poll.options.map((o) => {
        const p = percent(o.votes, poll.totalVotes)
        const mine = myVote === o.index
        return (
          <li
            key={o.index}
            aria-label={format(t.option, { text: o.text, percent: p, votes: o.votes })}
          >
            <div
              className={cn(
                'flex items-baseline justify-between gap-3',
                large ? 'text-2xl' : 'text-base',
              )}
            >
              <span className="flex min-w-0 items-center gap-2 font-semibold break-words text-foreground">
                {mine && (
                  <CheckCircleIcon
                    weight="fill"
                    aria-label={t.mine}
                    className="shrink-0 text-primary"
                  />
                )}
                {o.text}
              </span>
              <span className="shrink-0 font-display font-extrabold text-foreground tabular-nums">
                {p}%
              </span>
            </div>
            <div
              className={cn('mt-1.5 overflow-hidden rounded-full bg-muted', large ? 'h-5' : 'h-3')}
            >
              <div
                className="h-full rounded-full bg-primary motion-safe:transition-[width] motion-safe:duration-500 motion-safe:ease-out"
                style={{ width: `${p}%` }}
              />
            </div>
          </li>
        )
      })}
    </ul>
  )
}

/** Khối bình chọn trên trang khách: bấm lựa chọn (đổi được khi còn mở), xem kết quả trực tiếp. */
export function GuestPoll({
  poll,
  myVote,
  onVote,
}: {
  poll: Poll
  myVote: number | null
  onVote: (index: number) => void
}) {
  return (
    <section aria-labelledby="guest-poll-title" className="flex flex-col gap-3">
      <div className="flex items-baseline justify-between gap-3">
        <h2
          id="guest-poll-title"
          className="flex items-center gap-2 text-xl font-semibold text-foreground"
        >
          <ChartBarHorizontalIcon aria-hidden="true" className="text-primary" />
          {t.title}
        </h2>
        <span className="text-sm text-muted-foreground">
          {poll.closed ? t.closed : format(t.votes, { count: poll.totalVotes })}
        </span>
      </div>
      <div className="flex flex-col gap-4 rounded-card border border-border bg-surface p-4">
        <p className="text-lg font-semibold break-words text-foreground">{poll.question}</p>
        {!poll.closed && (
          <>
            <p className="text-sm text-muted-foreground">{t.lead}</p>
            <div role="radiogroup" aria-label={poll.question} className="grid gap-2 sm:grid-cols-2">
              {poll.options.map((o) => (
                <button
                  key={o.index}
                  type="button"
                  role="radio"
                  aria-checked={myVote === o.index}
                  aria-label={format(t.choose, { text: o.text })}
                  onClick={() => onVote(o.index)}
                  className={cn(
                    'min-h-12 rounded-xl border-2 px-4 text-left text-base font-semibold break-words transition-colors duration-150 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
                    myVote === o.index
                      ? 'border-primary bg-primary text-primary-foreground'
                      : 'border-border bg-surface text-foreground hover:border-primary',
                  )}
                >
                  {o.text}
                </button>
              ))}
            </div>
          </>
        )}
        <PollBars poll={poll} myVote={myVote} />
      </div>
    </section>
  )
}
