import { CheckIcon, XIcon } from '@phosphor-icons/react'
import { useEffect } from 'react'

import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import { msUntil, secondsLeft } from '../clock'
import { OPTION_KEYS } from '../matchState'
import type { QuestionResult, QuestionStarted } from '../types'

const t = strings.quizBattle.match

/** Thanh + số giây còn lại, tính từ `deadline` của server và độ lệch đồng hồ đã ước lượng. */
function Timer({ question, offsetMs }: { question: QuestionStarted; offsetMs: number }) {
  const now = useNow(200)
  const total = Math.max(1, Number(question.durationSeconds)) * 1000
  const left = Math.min(total, msUntil(question.deadline, now, offsetMs))
  const seconds = secondsLeft(left)
  const urgent = seconds <= 5
  return (
    <div className="flex items-center gap-3">
      <div
        role="timer"
        aria-label={t.question.timeLabel}
        className="relative h-2 flex-1 overflow-hidden rounded-full bg-muted"
      >
        <div
          className={cn(
            'absolute inset-y-0 left-0 w-full origin-left rounded-full transition-transform duration-200 ease-linear motion-reduce:transition-none',
            urgent ? 'bg-warning' : 'bg-primary',
          )}
          style={{ transform: `scaleX(${left / total})` }}
        />
      </div>
      <span
        className={cn(
          'shrink-0 text-right text-sm font-semibold whitespace-nowrap tabular-nums',
          urgent ? 'text-warning' : 'text-foreground',
        )}
      >
        {format(t.question.timeLeft, { seconds })}
      </span>
    </div>
  )
}

export interface QuestionStageProps {
  question: QuestionStarted
  offsetMs: number
  myChoice: number | null
  answered: boolean
  /** Có kết quả của câu này ⇒ hiện đáp án đúng + giải thích. */
  result: QuestionResult | null
  myId: string
  opponentName: string
  onAnswer: (choice: number) => void
}

/**
 * Câu hỏi + 4 đáp án lớn (bấm hoặc phím 1–4). Sau khi chọn: khoá đáp án. Khi có `result`: đánh dấu
 * đáp án đúng (viền `success` + dấu ✓) và đáp án sai mình chọn (viền `danger` + dấu ✗) — ý nghĩa
 * không chỉ nằm ở màu.
 */
export function QuestionStage({
  question,
  offsetMs,
  myChoice,
  answered,
  result,
  myId,
  opponentName,
  onAnswer,
}: QuestionStageProps) {
  const revealed = result !== null && result.index === question.index
  const locked = answered || revealed
  const now = useNow(1000)
  const expired = !revealed && msUntil(question.deadline, now, offsetMs) === 0

  useEffect(() => {
    if (locked) return
    const onKey = (e: KeyboardEvent) => {
      if (e.altKey || e.ctrlKey || e.metaKey || e.repeat) return
      const target = e.target as HTMLElement | null
      if (target?.closest('input, textarea, select, [role="dialog"], [role="alertdialog"]')) return
      const n = Number(e.key)
      if (n >= 1 && n <= 4) {
        e.preventDefault()
        onAnswer(n - 1)
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [locked, onAnswer])

  const mine = revealed ? result.players.find((p) => p.userId === myId) : undefined
  const theirs = revealed ? result.players.find((p) => p.userId !== myId) : undefined
  const myPick = revealed ? (mine?.choice ?? null) : myChoice
  const correctIndex = revealed ? Number(result.correctIndex) : -1

  return (
    <div className="flex flex-col gap-6">
      <div className="flex flex-col gap-3">
        <p className="text-sm font-medium text-muted-foreground tabular-nums">
          {format(t.question.progress, {
            index: Number(question.index) + 1,
            total: Number(question.total),
          })}
        </p>
        <h2 className="max-w-[60ch] font-display text-2xl leading-snug font-extrabold text-foreground md:text-3xl">
          {question.text}
        </h2>
        {!revealed && <Timer question={question} offsetMs={offsetMs} />}
      </div>

      <ol className="grid gap-3 sm:grid-cols-2" aria-label={question.text}>
        {question.options.map((text, i) => {
          const key = OPTION_KEYS[i] ?? String(i + 1)
          const picked = myPick === i
          const isCorrect = revealed && i === correctIndex
          const isWrongPick = revealed && picked && !isCorrect
          return (
            <li key={i}>
              <button
                type="button"
                disabled={locked}
                aria-pressed={picked}
                aria-label={format(t.question.optionLabel, { key, text })}
                onClick={() => onAnswer(i)}
                className={cn(
                  'group flex min-h-16 w-full items-center gap-4 rounded-card border-2 bg-surface px-4 py-3 text-left text-base text-foreground transition-[border-color,background-color] duration-150 ease-standard md:min-h-20',
                  'focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
                  !locked && 'border-border hover:border-primary hover:bg-accent',
                  locked && !picked && !isCorrect && 'border-border opacity-70',
                  picked && !revealed && 'border-primary bg-primary-soft',
                  isCorrect && 'border-success bg-success/10 opacity-100',
                  isWrongPick && 'border-danger bg-danger/10 opacity-100',
                  locked && 'cursor-default',
                )}
              >
                <span
                  aria-hidden="true"
                  className={cn(
                    'flex size-9 shrink-0 items-center justify-center rounded-control border text-sm font-semibold tabular-nums',
                    picked && !revealed
                      ? 'border-primary bg-primary text-primary-foreground'
                      : 'border-border bg-background text-muted-foreground',
                    isCorrect && 'border-success bg-success text-surface',
                    isWrongPick && 'border-danger bg-danger text-surface',
                  )}
                >
                  {isCorrect ? (
                    <CheckIcon size={18} weight="bold" />
                  ) : isWrongPick ? (
                    <XIcon size={18} weight="bold" />
                  ) : (
                    <>
                      <span className="max-md:hidden">{i + 1}</span>
                      <span className="md:hidden">{key}</span>
                    </>
                  )}
                </span>
                <span className="min-w-0 flex-1 break-words">{text}</span>
                {revealed && (isCorrect || picked) && (
                  <span className="shrink-0 text-xs font-medium text-muted-foreground max-sm:sr-only">
                    {isCorrect ? t.result.rightPick : t.result.yourPick}
                  </span>
                )}
              </button>
            </li>
          )
        })}
      </ol>

      {!revealed && (
        <p className="text-sm text-muted-foreground" role="status">
          {answered ? (
            t.question.locked
          ) : expired ? (
            t.question.timeUp
          ) : (
            <span className="max-md:hidden">{t.question.keyboardHint}</span>
          )}
        </p>
      )}

      {revealed && (
        <div className="grid gap-4 md:grid-cols-[minmax(0,7fr)_minmax(0,5fr)]">
          <div className="rounded-card border border-border bg-surface p-5">
            <p
              className={cn(
                'text-lg font-semibold',
                mine?.correct ? 'text-success' : 'text-foreground',
              )}
            >
              {mine?.correct
                ? format(t.result.correct, { points: Number(mine.points) })
                : mine?.choice === null || mine?.choice === undefined
                  ? t.result.noAnswer
                  : t.result.wrong}
            </p>
            <p className="mt-1 text-sm text-muted-foreground">
              {format(t.result.correctAnswer, {
                key: OPTION_KEYS[correctIndex] ?? '',
                text: question.options[correctIndex] ?? '',
              })}
            </p>
            {theirs && (
              <p className="mt-3 text-sm text-foreground">
                {format(t.result.opponentPick, {
                  name: opponentName,
                  outcome:
                    theirs.choice === null
                      ? t.result.opponentNone
                      : theirs.correct
                        ? format(t.result.opponentCorrect, { points: Number(theirs.points) })
                        : t.result.opponentWrong,
                })}
              </p>
            )}
          </div>
          {result.explanation && (
            <div className="rounded-card border border-primary/25 bg-primary-soft p-5">
              <p className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
                {t.result.explanation}
              </p>
              <p className="mt-2 text-base text-foreground">{result.explanation}</p>
            </div>
          )}
        </div>
      )}
    </div>
  )
}
