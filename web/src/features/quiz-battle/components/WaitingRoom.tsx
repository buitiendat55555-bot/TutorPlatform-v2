import { CheckCircleIcon, CopyIcon, UserIcon, WifiSlashIcon } from '@phosphor-icons/react'
import { toast } from 'sonner'

import { Button } from '@/components/ui/button'
import { copyText } from '@/lib/browser'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import type { PlayerState } from '../types'

const t = strings.quizBattle.match

function Seat({ player, mine }: { player: PlayerState | undefined; mine?: boolean }) {
  if (!player)
    return (
      <li className="flex min-h-24 flex-col justify-center gap-1 rounded-card border-2 border-dashed border-border px-4 py-3">
        <span className="text-sm font-medium text-muted-foreground">{t.waiting.emptySeat}</span>
        <span className="text-sm text-muted-foreground">{t.waiting.waitingOpponent}</span>
      </li>
    )
  const state = !player.connected
    ? { text: t.waiting.offlineLabel, tone: 'text-danger', Icon: WifiSlashIcon }
    : player.ready
      ? { text: t.waiting.readyLabel, tone: 'text-success', Icon: CheckCircleIcon }
      : { text: t.waiting.notReadyLabel, tone: 'text-muted-foreground', Icon: UserIcon }
  return (
    <li
      className={cn(
        'flex min-h-24 flex-col justify-center gap-1 rounded-card border bg-surface px-4 py-3',
        mine ? 'border-primary' : 'border-border',
      )}
    >
      <span className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
        {mine ? t.you : t.opponentFallback}
      </span>
      <span className="truncate text-base font-semibold text-foreground">{player.displayName}</span>
      <span className={cn('inline-flex items-center gap-1.5 text-sm', state.tone)}>
        <state.Icon size={16} weight={player.ready ? 'fill' : 'regular'} aria-hidden="true" />
        {state.text}
      </span>
    </li>
  )
}

interface WaitingRoomProps {
  code: string
  me: PlayerState | undefined
  opponent: PlayerState | undefined
  /** Phòng tạo bằng "Ghép nhanh" (không cần gửi mã). */
  quick: boolean
  connected: boolean
  readying: boolean
  onReady: () => void
}

/** Phòng chờ: mã phòng lớn + sao chép, hai ghế, nút "Sẵn sàng". */
export function WaitingRoom({
  code,
  me,
  opponent,
  quick,
  connected,
  readying,
  onReady,
}: WaitingRoomProps) {
  const copy = async () => {
    if (await copyText(code)) toast.success(format(t.waiting.copied, { code }))
    else toast.error(t.waiting.copyFailed)
  }
  const iAmReady = Boolean(me?.ready)
  return (
    <div className="flex flex-col gap-8">
      <div className="flex flex-col gap-2">
        <h2 className="font-display text-2xl font-extrabold text-foreground md:text-3xl">
          {t.waiting.title}
        </h2>
        <p className="max-w-[60ch] text-muted-foreground">
          {quick && !opponent ? t.waiting.quickBody : t.waiting.shareBody}
        </p>
      </div>

      <div className="flex flex-col gap-3 rounded-card border border-border bg-surface p-5 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
            {t.waiting.code}
          </p>
          <p className="mt-1 text-4xl font-semibold tracking-[0.2em] text-foreground tabular-nums select-all">
            {code}
          </p>
        </div>
        <Button variant="secondary" onClick={() => void copy()}>
          <CopyIcon aria-hidden="true" />
          {t.waiting.copy}
        </Button>
      </div>

      <ul className="grid gap-3 sm:grid-cols-2">
        <Seat player={me} mine />
        <Seat player={opponent} />
      </ul>

      <div className="flex flex-col gap-3 sm:flex-row sm:items-center">
        {iAmReady ? (
          <p role="status" className="text-base text-foreground">
            {format(t.waiting.youReady, { name: opponent?.displayName ?? t.opponentFallback })}
          </p>
        ) : (
          <Button size="lg" onClick={onReady} disabled={!connected || readying}>
            {readying ? t.waiting.readying : t.waiting.ready}
          </Button>
        )}
      </div>
    </div>
  )
}
