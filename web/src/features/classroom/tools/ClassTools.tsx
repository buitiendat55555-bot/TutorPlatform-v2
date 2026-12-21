import { CoffeeIcon, HandIcon, HourglassIcon, ThumbsUpIcon, TimerIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { toast } from 'sonner'

import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'
import { getRealtimeErrorMessage, hubManager } from '@/lib/realtime'

import {
  formatCountdown,
  raisedHands,
  type ReactionKind,
  statusAt,
  type TimerState,
  understandingLevel,
} from './classToolsLogic'
import { useClassReactions } from './useClassReactions'

const t = strings.classroom.tools

const PRESETS: { study: number; rest: number }[] = [
  { study: 25, rest: 5 },
  { study: 50, rest: 10 },
  { study: 1, rest: 1 },
]

const reactionIcon = (kind: ReactionKind) =>
  kind === 'understood' ? ThumbsUpIcon : kind === 'slow_down' ? HourglassIcon : HandIcon

/**
 * Công cụ lớp trên web (bản tối giản, Đợt 3): gia sư đặt/dừng đồng hồ giải lao cho cả lớp, xem cảm xúc
 * và thanh mức hiểu bài, hạ tay học viên. Học viên chỉ thấy đồng hồ đang chạy.
 */
export function ClassTools({
  sessionId,
  myId,
  isTutor,
  timer,
  nameOf,
}: {
  sessionId: string
  myId: string
  isTutor: boolean
  timer: TimerState | null
  nameOf: (userId: string) => string
}) {
  const now = useNow(1000)
  const status = statusAt(timer, now)
  const { reactions, lowerHands } = useClassReactions(sessionId, myId)
  const [busy, setBusy] = useState(false)

  const run = async (method: 'SetBreakTimer' | 'StopBreakTimer', ...args: unknown[]) => {
    setBusy(true)
    try {
      await hubManager.invoke('classroom', method, sessionId, ...args)
      toast.success(method === 'SetBreakTimer' ? t.started : t.stopped, { id: 'class-timer' })
    } catch (error) {
      toast.error(getRealtimeErrorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  if (!isTutor && status.phase === 'idle') return null

  const level = understandingLevel(reactions, now)
  const hands = raisedHands(reactions)
  const recent = reactions
    .filter((r) => r.kind !== 'lower_hand')
    .slice(-3)
    .reverse()
  const count = (kind: ReactionKind) => reactions.filter((r) => r.kind === kind).length
  const levelColor =
    level === null
      ? 'bg-muted-foreground/40'
      : level < 0.4
        ? 'bg-destructive'
        : level < 0.65
          ? 'bg-warning'
          : 'bg-success'
  const rest = status.phase === 'rest'

  return (
    <section
      aria-labelledby="class-tools-title"
      className="flex flex-col gap-4 rounded-card border border-border bg-surface p-4"
    >
      <h2 id="class-tools-title" className="font-sans text-sm font-semibold tracking-normal">
        {isTutor ? t.title : t.studentTimer}
      </h2>

      <div className="flex flex-col gap-2">
        {status.phase === 'idle' ? (
          <p className="text-sm text-muted-foreground">{t.idle}</p>
        ) : (
          <p className="flex items-center gap-2 text-sm" aria-live="polite">
            {rest ? (
              <CoffeeIcon size={20} className="text-highlight" aria-hidden="true" />
            ) : (
              <TimerIcon size={20} className="text-primary" aria-hidden="true" />
            )}
            <span className="font-medium">{rest ? t.rest : t.study}</span>
            <span className="text-lg font-semibold tabular-nums">
              {formatCountdown(status.remainingMs)}
            </span>
          </p>
        )}
        {isTutor && (
          <div className="flex flex-wrap gap-2">
            {PRESETS.map((p) => (
              <Button
                key={`${p.study}-${p.rest}`}
                variant="secondary"
                size="sm"
                disabled={busy}
                className="tabular-nums"
                onClick={() =>
                  void run('SetBreakTimer', { studyMinutes: p.study, breakMinutes: p.rest })
                }
              >
                {p.study === 1 ? t.presetQuick : format(t.preset, { study: p.study, rest: p.rest })}
              </Button>
            ))}
            {status.phase !== 'idle' && (
              <Button
                variant="ghost"
                size="sm"
                disabled={busy}
                onClick={() => void run('StopBreakTimer')}
              >
                {t.stop}
              </Button>
            )}
          </div>
        )}
      </div>

      {isTutor && (
        <>
          {hands.map((id) => (
            <div
              key={id}
              role="status"
              className="flex items-center gap-2 rounded-control border border-highlight/50 bg-highlight/10 px-3 py-2 text-sm"
            >
              <HandIcon size={20} className="text-highlight" aria-hidden="true" />
              <span className="flex-1">{format(t.handRaised, { name: nameOf(id) })}</span>
              <Button variant="ghost" size="sm" onClick={() => void lowerHands()}>
                {t.lowerHand}
              </Button>
            </div>
          ))}
          <div className="flex flex-col gap-1">
            <div className="flex items-center gap-3 text-sm">
              <span className="font-medium">{t.meter}</span>
              <div
                role="meter"
                aria-label={t.meter}
                aria-valuemin={0}
                aria-valuemax={100}
                aria-valuenow={level === null ? undefined : Math.round(level * 100)}
                aria-valuetext={level === null ? t.noSignal : `${Math.round(level * 100)}%`}
                className="h-2 flex-1 overflow-hidden rounded-full bg-border"
              >
                <div
                  className={cn('h-full transition-[width] duration-200', levelColor)}
                  style={{ width: `${Math.round((level ?? 0) * 100)}%` }}
                />
              </div>
              <span className="w-24 text-right text-xs text-muted-foreground tabular-nums">
                {level === null ? t.noSignal : `${Math.round(level * 100)}%`}
              </span>
            </div>
            {level !== null && (
              <p className="text-xs text-muted-foreground">
                {format(t.counts, { understood: count('understood'), slow: count('slow_down') })}
              </p>
            )}
          </div>
          {recent.length > 0 && (
            <ul aria-live="polite" className="flex flex-wrap gap-2">
              {recent.map((r) => {
                const Icon = reactionIcon(r.kind)
                return (
                  <li
                    key={`${r.fromUserId}-${r.at}-${r.kind}`}
                    className="flex items-center gap-1 rounded-control border border-border px-2 py-1 text-xs"
                  >
                    <Icon size={16} aria-hidden="true" />
                    {nameOf(r.fromUserId)}: {t.reactions[r.kind]}
                  </li>
                )
              })}
            </ul>
          )}
        </>
      )}
    </section>
  )
}
