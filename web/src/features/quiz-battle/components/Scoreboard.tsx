import { CheckCircleIcon, WifiSlashIcon } from '@phosphor-icons/react'

import { cn } from '@/lib/cn'
import { formatNumber } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { PlayerState } from '../types'

const t = strings.quizBattle.match

interface ScoreboardProps {
  me: PlayerState | undefined
  opponent: PlayerState | undefined
  /** Đang có câu mở: hiện "đã trả lời / đang suy nghĩ" dưới tên đối thủ. */
  answering?: { opponent: boolean }
}

function Side({
  player,
  label,
  status,
  align,
  mine,
}: {
  player: PlayerState | undefined
  label: string
  status?: { text: string; done: boolean }
  align: 'start' | 'end'
  mine?: boolean
}) {
  const offline = player ? !player.connected : false
  return (
    <div className={cn('flex min-w-0 flex-col gap-0.5', align === 'end' && 'items-end text-right')}>
      <span className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
        {label}
      </span>
      <span
        className={cn(
          'truncate text-base font-semibold text-foreground',
          mine && 'text-primary',
          !mine && offline && 'text-muted-foreground',
        )}
      >
        {player?.displayName ?? t.opponentFallback}
      </span>
      <span className="font-serif text-3xl leading-none font-semibold text-foreground tabular-nums">
        {formatNumber(player?.score ?? 0)}
      </span>
      {offline && !mine ? (
        <span className="mt-1 inline-flex items-center gap-1 text-xs text-danger">
          <WifiSlashIcon size={14} aria-hidden="true" />
          {t.waiting.offlineLabel}
        </span>
      ) : (
        status && (
          <span
            className={cn(
              'mt-1 inline-flex items-center gap-1 text-xs',
              status.done ? 'text-success' : 'text-muted-foreground',
            )}
          >
            {status.done && <CheckCircleIcon size={14} weight="fill" aria-hidden="true" />}
            {status.text}
          </span>
        )
      )}
    </div>
  )
}

/** Dải điểm hai bên: mình bên trái (màu `primary`), đối thủ bên phải. */
export function Scoreboard({ me, opponent, answering }: ScoreboardProps) {
  const oppName = opponent?.displayName ?? t.opponentFallback
  return (
    <section
      aria-label={t.scoreboard}
      className="grid grid-cols-[minmax(0,1fr)_auto_minmax(0,1fr)] items-start gap-4 rounded-card border border-border bg-surface px-4 py-3 sm:px-6"
    >
      <Side player={me} label={t.you} align="start" mine />
      <span
        aria-hidden="true"
        className="self-center font-serif text-lg text-muted-foreground italic"
      >
        vs
      </span>
      <Side
        player={opponent}
        label={t.opponentFallback}
        align="end"
        status={
          answering
            ? {
                done: answering.opponent,
                text: format(
                  answering.opponent ? t.question.opponentAnswered : t.question.opponentThinking,
                  { name: oppName },
                ),
              }
            : undefined
        }
      />
    </section>
  )
}
