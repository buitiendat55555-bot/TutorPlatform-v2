import { HandshakeIcon, TrophyIcon, WarningCircleIcon, FlagIcon } from '@phosphor-icons/react'
import { Link } from 'react-router'

import { Button } from '@/components/ui/button'
import { ACHIEVEMENTS_PATH } from '@/features/gamification/paths'
import { cn } from '@/lib/cn'
import { formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { outcomeFor, xpFor, type Outcome } from '../matchState'
import { QUIZ_BATTLE_PATH } from '../paths'
import type { MatchFinished } from '../types'

const t = strings.quizBattle.match.summary

const TITLES: Record<Outcome, string> = {
  win: t.win,
  loss: t.loss,
  draw: t.draw,
  winByForfeit: t.winByForfeit,
  lossByForfeit: t.lossByForfeit,
  expired: t.expired,
  serverError: t.serverError,
}

function body(outcome: Outcome, correct: number, total: number): string {
  switch (outcome) {
    case 'win':
      return format(t.winBody, { correct, total })
    case 'loss':
      return format(t.lossBody, { correct, total })
    case 'draw':
      return t.drawBody
    case 'expired':
      return t.expiredBody
    case 'serverError':
      return t.serverErrorBody
    default:
      return t.forfeitBody
  }
}

/** Tổng kết trận: thắng/thua/hoà (hoặc bỏ dở), bảng điểm hai bên, XP gợi ý theo hợp đồng. */
export function MatchSummary({
  result,
  myId,
  questionCount,
}: {
  result: MatchFinished
  myId: string
  questionCount: number
}) {
  const outcome = outcomeFor(result, myId)
  const me = result.players.find((p) => p.userId === myId)
  const xp = xpFor(outcome)
  const players = [...result.players].sort((a, b) => Number(a.rank) - Number(b.rank))
  const Icon =
    outcome === 'win' || outcome === 'winByForfeit'
      ? TrophyIcon
      : outcome === 'draw'
        ? HandshakeIcon
        : outcome === 'expired' || outcome === 'serverError'
          ? WarningCircleIcon
          : FlagIcon

  return (
    <div className="flex flex-col gap-8">
      <div className="flex flex-col items-start gap-3">
        <Icon
          size={44}
          weight="duotone"
          aria-hidden="true"
          className={cn(
            outcome === 'win' || outcome === 'winByForfeit' ? 'text-highlight' : 'text-primary',
          )}
        />
        <h2 className="font-display text-3xl font-extrabold text-foreground md:text-4xl">
          {TITLES[outcome]}
        </h2>
        <p className="max-w-[60ch] text-base text-muted-foreground">
          {body(outcome, Number(me?.correctCount ?? 0), questionCount)}
        </p>
        {xp > 0 && (
          <p className="flex flex-wrap items-center gap-x-3 gap-y-1">
            <span className="rounded-control bg-primary-soft px-2.5 py-1 text-sm font-semibold text-primary tabular-nums">
              {format(t.xp, { xp })}
            </span>
            <span className="text-sm text-muted-foreground">{t.xpHint}</span>
          </p>
        )}
      </div>

      <table className="w-full border-collapse overflow-hidden rounded-card border border-border bg-surface text-left">
        <caption className="sr-only">{t.tableCaption}</caption>
        <tbody>
          {players.map((p) => {
            const mine = p.userId === myId
            return (
              <tr
                key={p.userId}
                className={cn('border-b border-border last:border-b-0', mine && 'bg-primary-soft')}
              >
                <th scope="row" className="px-4 py-3 font-normal">
                  <span className="block text-xs text-muted-foreground tabular-nums">
                    {format(t.rank, { rank: Number(p.rank) })}
                  </span>
                  <span className="block truncate font-semibold text-foreground">
                    {p.displayName}
                    {mine && (
                      <span className="ml-2 text-xs font-medium text-primary">
                        ({strings.quizBattle.match.you})
                      </span>
                    )}
                  </span>
                </th>
                <td className="px-4 py-3 text-sm text-muted-foreground tabular-nums">
                  {format(t.correctCount, {
                    correct: Number(p.correctCount),
                    total: questionCount,
                  })}
                </td>
                <td className="px-4 py-3 text-right font-display text-xl font-extrabold text-foreground tabular-nums">
                  {format(t.score, { score: formatNumber(Number(p.score)) })}
                </td>
              </tr>
            )
          })}
        </tbody>
      </table>

      <div className="flex flex-col gap-3 sm:flex-row">
        <Button asChild size="lg">
          <Link to={QUIZ_BATTLE_PATH}>{t.again}</Link>
        </Button>
        {xp > 0 && (
          <Button asChild size="lg" variant="secondary">
            <Link to={ACHIEVEMENTS_PATH}>{t.achievements}</Link>
          </Button>
        )}
      </div>
    </div>
  )
}
