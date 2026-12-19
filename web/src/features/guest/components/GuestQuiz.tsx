import { CheckIcon, XIcon } from '@phosphor-icons/react'
import { useEffect, useRef } from 'react'

import { cn } from '@/lib/cn'
import { useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import { isTop3, myEntry, OPTION_KEYS, quizPhase, secondsLeft } from '../quizPhase'
import type { LiveQuiz } from '../types'
import { Confetti } from './Confetti'
import { GuestLeaderboard } from './GuestLeaderboard'

const t = strings.guest.quiz

/** Hình riêng cho từng đáp án (ý nghĩa không chỉ nằm ở màu, kiểu Kahoot). */
const SHAPES = [
  <circle key="a" cx="8" cy="8" r="6" />,
  <rect key="b" x="2.5" y="2.5" width="11" height="11" rx="1.5" />,
  <path key="c" d="M8 2 14.5 13.5h-13Z" />,
  <path key="d" d="M8 1.5 14.5 8 8 14.5 1.5 8Z" />,
]

function Shape({ index, className }: { index: number; className?: string }) {
  return (
    <svg viewBox="0 0 16 16" aria-hidden="true" className={cn('size-4 fill-current', className)}>
      {SHAPES[index]}
    </svg>
  )
}

/**
 * Kiểm tra nhanh cho khách: đếm ngược "Chuẩn bị" → câu hỏi + 4 đáp án lớn (đếm giây) → đáp án đúng +
 * bảng xếp hạng → kết quả, pháo giấy nếu vào top 3. Mọi mốc giờ theo server (`offsetMs`).
 */
export function GuestQuiz({
  quiz,
  guestId,
  offsetMs,
  onAnswer,
  onReveal,
}: {
  quiz: LiveQuiz
  guestId: string
  offsetMs: number
  onAnswer: (index: number, choice: number) => void
  onReveal: () => void
}) {
  const now = useNow(200) + offsetMs
  const phase = quizPhase(quiz, now)

  // Câu vừa đóng mà chưa có đáp án ⇒ hỏi server một lần (đáp án chỉ lộ sau khi đóng).
  const asked = useRef(new Set<string>())
  const revealKey =
    phase.kind === 'reveal' ? `r${phase.index}` : phase.kind === 'finished' ? 'end' : null
  const needsAnswer =
    (phase.kind === 'reveal' && quiz.questions[phase.index]?.correctIndex === null) ||
    (phase.kind === 'finished' && quiz.questions.some((q) => q.correctIndex === null))
  useEffect(() => {
    if (!revealKey || !needsAnswer || asked.current.has(revealKey)) return
    asked.current.add(revealKey)
    onReveal()
  }, [revealKey, needsAnswer, onReveal])

  if (phase.kind === 'countdown') {
    return (
      <section aria-live="polite" className="flex flex-col items-center gap-4 py-10 text-center">
        <p className="font-display text-2xl font-extrabold text-foreground">{t.getReady}</p>
        <p className="text-muted-foreground">{t.startsIn}</p>
        <span
          role="timer"
          className="text-6xl flex size-28 items-center justify-center rounded-full border-4 border-primary bg-primary-soft font-display font-extrabold text-primary tabular-nums"
        >
          {secondsLeft(phase.msLeft)}
        </span>
      </section>
    )
  }

  if (phase.kind === 'finished') {
    const me = myEntry(quiz.leaderboard, guestId)
    const top3 = isTop3(quiz.leaderboard, guestId)
    return (
      <section className="flex flex-col gap-6" aria-live="polite">
        {top3 && <Confetti />}
        <div className="relative rounded-card border border-border bg-surface p-5">
          <h2 className="font-display text-3xl font-extrabold text-foreground">
            {t.finishedTitle}
          </h2>
          <p className="mt-2 text-lg text-foreground">
            {top3 && me
              ? format(t.finishedTop3, { rank: me.rank })
              : me
                ? format(t.finishedRank, { rank: me.rank, score: me.score })
                : t.finishedNone}
          </p>
          {quiz.stopped && <p className="mt-1 text-sm text-muted-foreground">{t.stoppedEarly}</p>}
          {top3 && (
            <span
              aria-hidden="true"
              className="stamp-in absolute top-3 right-4 rounded-control border-[3px] border-danger px-3 py-1 font-hand text-2xl text-danger"
            >
              {t.stamp}
            </span>
          )}
        </div>
        <GuestLeaderboard leaderboard={quiz.leaderboard} guestId={guestId} />
      </section>
    )
  }

  const index = phase.index
  const question = quiz.questions[index]
  if (!question) return null
  const mine = quiz.myAnswers.find((a) => a.questionIndex === index)
  const revealed = phase.kind === 'reveal'
  const locked = revealed || !!mine
  const correctIndex = revealed ? question.correctIndex : null
  const total = quiz.questions.length

  return (
    <section className="flex flex-col gap-5">
      <div className="flex flex-col gap-3">
        <p className="text-sm font-medium text-muted-foreground tabular-nums">
          {format(t.progress, { index: index + 1, total })}
        </p>
        <h2 className="font-display text-2xl leading-snug font-extrabold text-foreground">
          {question.question}
        </h2>
        {phase.kind === 'question' && (
          <div className="flex items-center gap-3">
            <div
              role="timer"
              aria-label={t.timeLabel}
              className="relative h-2 flex-1 overflow-hidden rounded-full bg-muted"
            >
              <div
                className={cn(
                  'absolute inset-y-0 left-0 w-full origin-left rounded-full transition-transform duration-200 ease-linear motion-reduce:transition-none',
                  phase.msLeft <= 5000 ? 'bg-warning' : 'bg-primary',
                )}
                style={{ transform: `scaleX(${phase.msLeft / phase.totalMs})` }}
              />
            </div>
            <span
              className={cn(
                'w-16 shrink-0 text-right text-sm font-semibold tabular-nums',
                phase.msLeft <= 5000 ? 'text-warning' : 'text-foreground',
              )}
            >
              {format(t.timeLeft, { seconds: secondsLeft(phase.msLeft) })}
            </span>
          </div>
        )}
      </div>

      <ol className="grid grid-cols-1 gap-3 sm:grid-cols-2" aria-label={question.question}>
        {question.options.map((text, i) => {
          const key = OPTION_KEYS[i] ?? String(i + 1)
          const picked = mine?.choice === i
          const isCorrect = correctIndex === i
          const isWrongPick = correctIndex !== null && picked && !isCorrect
          return (
            <li key={i}>
              <button
                type="button"
                disabled={locked}
                aria-pressed={picked}
                aria-label={format(t.optionLabel, { key, text })}
                onClick={() => onAnswer(index, i)}
                className={cn(
                  'flex min-h-16 w-full items-center gap-3 rounded-card border-2 border-b-4 bg-surface px-4 py-3 text-left text-base text-foreground',
                  'transition-[border-color,background-color,transform] duration-100 ease-standard active:translate-y-0.5 active:border-b-2',
                  'focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none',
                  !locked && 'border-border hover:border-primary',
                  locked && !picked && !isCorrect && 'border-border opacity-60',
                  picked && correctIndex === null && 'border-primary bg-primary-soft',
                  isCorrect && 'border-success bg-success/10',
                  isWrongPick && 'border-danger bg-danger/10',
                  locked && 'cursor-default',
                )}
              >
                <span
                  aria-hidden="true"
                  className={cn(
                    'flex size-10 shrink-0 items-center justify-center gap-0.5 rounded-control border text-sm font-bold',
                    picked && correctIndex === null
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
                      <Shape index={i} className="size-3" />
                      {key}
                    </>
                  )}
                </span>
                <span className="min-w-0 flex-1 break-words">{text}</span>
              </button>
            </li>
          )
        })}
      </ol>

      {phase.kind === 'question' && (
        <p className="text-sm text-muted-foreground" role="status">
          {mine ? t.locked : ''}
        </p>
      )}

      {revealed && (
        <div className="flex flex-col gap-4" aria-live="polite">
          <div className="rounded-card border border-border bg-surface p-4">
            <p
              className={cn(
                'text-lg font-semibold',
                mine?.correct ? 'text-success' : 'text-foreground',
              )}
            >
              {mine?.correct
                ? format(t.correct, { points: mine.points })
                : mine
                  ? t.wrong
                  : t.noAnswer}
            </p>
            {correctIndex !== null && (
              <p className="mt-1 text-sm text-muted-foreground">
                {format(t.answerIs, { key: OPTION_KEYS[correctIndex] ?? '' })}
                {question.explanation ? `. ${question.explanation}` : ''}
              </p>
            )}
            {index + 1 < total && (
              <p className="mt-1 text-sm text-muted-foreground">{t.nextSoon}</p>
            )}
          </div>
          <GuestLeaderboard leaderboard={quiz.leaderboard} guestId={guestId} limit={5} />
        </div>
      )}
    </section>
  )
}
