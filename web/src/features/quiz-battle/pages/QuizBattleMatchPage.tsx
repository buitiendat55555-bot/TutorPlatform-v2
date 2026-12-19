import { ArrowLeftIcon, SignOutIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useLocation, useNavigate, useParams } from 'react-router'

import { InlineAlert } from '@/components/InlineAlert'
import { EmptyState } from '@/components/EmptyState'
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from '@/components/ui/alert-dialog'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuthState } from '@/features/auth'
import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'
import { getRealtimeErrorMessage, hubErrorCode, type HubStatus } from '@/lib/realtime'

import { msUntil, secondsLeft } from '../clock'
import { MatchSummary } from '../components/MatchSummary'
import { QuestionStage } from '../components/QuestionStage'
import { Scoreboard } from '../components/Scoreboard'
import { WaitingRoom } from '../components/WaitingRoom'
import type { MatchView } from '../matchState'
import { QUIZ_BATTLE_PATH } from '../paths'
import { useBattleSubjects } from '../queries'
import { useQuizBattleMatch } from '../useQuizBattleMatch'

const t = strings.quizBattle.match

function ConnectionDot({ status, joined }: { status: HubStatus; joined: boolean }) {
  const [label, tone] =
    status === 'connected' && joined
      ? [t.connected, 'bg-success']
      : status === 'reconnecting'
        ? [t.connecting, 'bg-warning']
        : status === 'disconnected' || status === 'limited'
          ? [t.disconnected, 'bg-danger']
          : [t.connecting, 'bg-warning']
  return (
    <span className="flex min-w-0 items-center gap-2 text-sm text-muted-foreground">
      <span aria-hidden="true" className={cn('size-2 shrink-0 rounded-full', tone)} />
      <span className="max-sm:sr-only">{label}</span>
    </span>
  )
}

function Countdown({ target, offsetMs }: { target: string | null; offsetMs: number }) {
  const now = useNow(100)
  const seconds = target ? Math.max(1, secondsLeft(msUntil(target, now, offsetMs))) : 3
  return (
    <div className="flex min-h-[40dvh] flex-col items-center justify-center gap-4 text-center">
      <p className="text-sm font-medium tracking-wide text-muted-foreground uppercase">
        {t.countdown.title}
      </p>
      <p
        key={seconds}
        aria-hidden="true"
        className="text-8xl font-display leading-none font-extrabold text-primary tabular-nums motion-safe:animate-in motion-safe:duration-200 motion-safe:fade-in-0 motion-safe:zoom-in-90"
      >
        {seconds}
      </p>
      <p className="sr-only">{format(t.countdown.label, { seconds: 3 })}</p>
    </div>
  )
}

function StageSkeleton() {
  return (
    <div role="status" aria-live="polite" className="flex flex-col gap-6">
      <span className="sr-only">{t.loading}</span>
      <Skeleton className="h-24 w-full rounded-card" />
      <Skeleton className="h-8 w-3/4" />
      <div className="grid gap-3 sm:grid-cols-2">
        {[0, 1, 2, 3].map((i) => (
          <Skeleton key={i} className="h-20 rounded-card" />
        ))}
      </div>
    </div>
  )
}

/** Câu thông báo cho trình đọc màn hình theo pha (câu mới, kết quả câu, tổng kết). */
function announcement(v: MatchView, myId: string): string {
  if (v.phase === 'question' && v.question)
    return `${format(t.question.progress, {
      index: Number(v.question.index) + 1,
      total: Number(v.question.total),
    })}. ${v.question.text}`
  if (v.phase === 'result' && v.lastResult) {
    const mine = v.lastResult.players.find((p) => p.userId === myId)
    return mine?.correct
      ? format(t.result.correct, { points: Number(mine.points) })
      : mine?.choice === null || mine?.choice === undefined
        ? t.result.noAnswer
        : t.result.wrong
  }
  if (v.phase === 'countdown') return format(t.countdown.label, { seconds: 3 })
  return ''
}

/**
 * Màn trận `/dau-tri/:matchId` (toàn màn hình): phòng chờ → đếm ngược → 5 câu (câu hỏi, kết quả
 * từng câu) → tổng kết. Trạng thái do server điều khiển qua hub; rớt mạng tự vào lại bằng `JoinMatch`.
 */
export function QuizBattleMatchPage() {
  const { matchId = '' } = useParams()
  const { user } = useAuthState()
  const myId = user?.id ?? ''
  const navigate = useNavigate()
  const location = useLocation()
  const quick = (location.state as { quick?: boolean } | null)?.quick === true
  const room = useQuizBattleMatch(matchId, myId)
  const subjects = useBattleSubjects()
  const [confirmLeave, setConfirmLeave] = useState(false)
  const { view, status } = room

  const me = view?.players.find((p) => p.userId === myId)
  const opponent = view?.players.find((p) => p.userId !== myId)
  const opponentName = opponent?.displayName ?? t.opponentFallback
  const subjectName = view
    ? view.subjectKey === null
      ? t.subjectMixed
      : (subjects.data?.find((s) => s.key === view.subjectKey)?.name ?? view.subjectKey)
    : ''

  const inProgress = view?.status === 'InProgress' && view.phase !== 'finished'
  const leave = async () => {
    await room.leave()
    navigate(QUIZ_BATTLE_PATH)
  }

  // Trận không tồn tại / không phải của mình (chống IDOR: server trả cùng mã).
  const joinCode = hubErrorCode(room.joinError)
  if (!view && joinCode === 'quiz_battle.match_not_found')
    return (
      <div className="mx-auto flex min-h-dvh max-w-xl flex-col justify-center px-4 py-10">
        <EmptyState
          title={t.notFoundTitle}
          description={t.notFoundBody}
          action={
            <Button asChild>
              <Link to={QUIZ_BATTLE_PATH}>{t.back}</Link>
            </Button>
          }
        />
      </div>
    )

  let stage
  if (!view) {
    stage =
      room.joinError || status === 'disconnected' || status === 'limited' ? (
        <div className="flex flex-col items-start gap-4">
          <InlineAlert>
            <p className="font-semibold">{t.errorTitle}</p>
            <p className="mt-1 text-muted-foreground">
              {room.joinError ? getRealtimeErrorMessage(room.joinError) : t.disconnected}
            </p>
          </InlineAlert>
          <Button variant="secondary" onClick={room.retry}>
            {t.reconnect}
          </Button>
        </div>
      ) : (
        <StageSkeleton />
      )
  } else if (view.phase === 'finished' && view.finished) {
    stage = <MatchSummary result={view.finished} myId={myId} questionCount={view.questionCount} />
  } else if (view.phase === 'waiting') {
    stage = (
      <WaitingRoom
        code={view.code}
        me={me}
        opponent={opponent}
        quick={quick}
        connected={status === 'connected'}
        readying={room.readying}
        onReady={room.ready}
      />
    )
  } else if (view.phase === 'countdown' || (view.phase === 'between' && !view.question)) {
    stage = (
      <div className="flex flex-col gap-6">
        <Scoreboard me={me} opponent={opponent} />
        <Countdown target={view.firstQuestionAt} offsetMs={room.offsetMs} />
      </div>
    )
  } else if (view.question) {
    const isLast = Number(view.question.index) + 1 >= Number(view.question.total)
    const result =
      view.phase === 'result' && view.lastResult?.index === view.question.index
        ? view.lastResult
        : null
    stage = (
      <div className="flex flex-col gap-6">
        <Scoreboard
          me={me}
          opponent={opponent}
          answering={view.phase === 'question' ? { opponent: view.opponentAnswered } : undefined}
        />
        <QuestionStage
          question={view.question}
          offsetMs={room.offsetMs}
          myChoice={view.myChoice}
          answered={view.answered}
          result={result}
          myId={myId}
          opponentName={opponentName}
          onAnswer={room.answer}
        />
        {result && (
          <p className="text-sm text-muted-foreground" aria-hidden="true">
            {isLast ? t.result.last : t.result.next}
          </p>
        )}
      </div>
    )
  } else {
    stage = <StageSkeleton />
  }

  const finished = view?.phase === 'finished'
  return (
    <div className="flex min-h-dvh flex-col">
      <header className="sticky top-0 z-10 border-b border-border bg-background/95 backdrop-blur-sm">
        <div className="mx-auto grid h-14 w-full max-w-4xl grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-3 px-4 md:grid-cols-[minmax(0,1fr)_auto_minmax(0,1fr)]">
          {inProgress ? (
            <Button
              variant="ghost"
              size="sm"
              className="justify-self-start"
              onClick={() => setConfirmLeave(true)}
            >
              <SignOutIcon aria-hidden="true" />
              {t.leave}
            </Button>
          ) : (
            <Button variant="ghost" size="sm" className="justify-self-start" asChild>
              <Link to={QUIZ_BATTLE_PATH} onClick={() => void room.leave()}>
                <ArrowLeftIcon aria-hidden="true" />
                {t.back}
              </Link>
            </Button>
          )}
          <p className="min-w-0 truncate text-sm font-medium text-foreground">
            {strings.quizBattle.title}
            {subjectName && <span className="text-muted-foreground"> · {subjectName}</span>}
          </p>
          <div className="flex justify-end">
            {!finished && <ConnectionDot status={status} joined={view !== null} />}
          </div>
        </div>
        {status === 'reconnecting' && (
          <p
            role="status"
            className="border-t border-border bg-warning/12 px-4 py-2 text-center text-sm text-foreground"
          >
            {t.reconnecting}
          </p>
        )}
      </header>

      <div className="mx-auto w-full max-w-4xl flex-1 px-4 py-6 md:py-10">
        <h1 className="sr-only">{t.pageTitle}</h1>
        <div aria-live="polite" aria-atomic="true" className="sr-only">
          {view ? announcement(view, myId) : ''}
        </div>
        {stage}
      </div>

      <AlertDialog open={confirmLeave} onOpenChange={setConfirmLeave}>
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>{t.confirmLeave.title}</AlertDialogTitle>
            <AlertDialogDescription>{t.confirmLeave.body}</AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>{t.confirmLeave.cancel}</AlertDialogCancel>
            <AlertDialogAction variant="danger" onClick={() => void leave()}>
              {t.confirmLeave.confirm}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </div>
  )
}
