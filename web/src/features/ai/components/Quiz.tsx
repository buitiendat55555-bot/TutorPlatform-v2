import { CheckCircleIcon, MinusCircleIcon, XCircleIcon } from '@phosphor-icons/react'
import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'

import { getErrorMessage } from '@/api/problem'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Switch } from '@/components/ui/switch'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import type { QuizAttempt, QuizQuestion } from '../api'
import { useSubmitQuizAttempt } from '../queries'

const t = strings.ai.quiz
const L: readonly string[] = t.letters

function ProgressBar({ value, max }: { value: number; max: number }) {
  return (
    <div
      role="progressbar"
      aria-label={t.progressLabel}
      aria-valuemin={0}
      aria-valuemax={max}
      aria-valuenow={value}
      className="h-1 w-40 overflow-hidden rounded-full bg-muted"
    >
      <div
        className="h-full bg-primary transition-[width] duration-200 ease-standard"
        style={{ width: `${max ? (value / max) * 100 : 0}%` }}
      />
    </div>
  )
}

/**
 * Làm quiz (thiết kế §2.4): một câu một lần, lựa chọn là hàng 56px (`radio`), phím 1–4/A–D chọn,
 * ←/→ chuyển câu. Chấm ở server sau khi nộp — không lộ đúng/sai từng câu trước (trừ quiz tự tạo
 * bật "Xem đáp án ngay").
 */
export function QuizPlayer({
  studyItemId,
  questions,
  canReveal,
  onSubmitted,
}: {
  studyItemId: string
  questions: QuizQuestion[]
  canReveal: boolean
  onSubmitted: (attempt: QuizAttempt) => void
}) {
  const submit = useSubmitQuizAttempt(studyItemId)
  const [answers, setAnswers] = useState<number[]>(() => questions.map(() => -1))
  const [current, setCurrent] = useState(0)
  const [reveal, setReveal] = useState(false)
  const q = questions[current]!
  const chosen = answers[current]!
  const last = current === questions.length - 1
  const unanswered = answers.filter((a) => a < 0).length
  const correct =
    q.correctIndex === null || q.correctIndex === undefined ? null : Number(q.correctIndex)

  const choose = (i: number) => setAnswers((a) => a.map((v, idx) => (idx === current ? i : v)))

  useEffect(() => {
    function onKey(e: KeyboardEvent) {
      const target = e.target as HTMLElement | null
      if (target && ['INPUT', 'TEXTAREA', 'SELECT'].includes(target.tagName)) return
      const k = e.key.toUpperCase()
      const n = ['1', '2', '3', '4'].indexOf(k)
      const l = L.indexOf(k)
      const i = n >= 0 ? n : l
      if (i >= 0 && i < q.options.length) {
        e.preventDefault()
        setAnswers((a) => a.map((v, idx) => (idx === current ? i : v)))
      } else if (e.key === 'ArrowRight' && !last) setCurrent((c) => c + 1)
      else if (e.key === 'ArrowLeft' && current > 0) setCurrent((c) => c - 1)
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [current, last, q.options.length])

  return (
    <div className="flex max-w-2xl flex-col gap-6">
      <div className="flex flex-wrap items-center gap-4">
        <span className="text-sm text-muted-foreground tabular-nums">
          {format(t.progress, { current: current + 1, total: questions.length })}
        </span>
        <ProgressBar value={current + 1} max={questions.length} />
        {canReveal && (
          <label className="ml-auto inline-flex items-center gap-2 text-sm text-foreground">
            <Switch checked={reveal} onCheckedChange={setReveal} />
            {t.showAnswers}
          </label>
        )}
      </div>

      <fieldset className="flex flex-col gap-4 rounded-card border border-border bg-surface p-5">
        <legend className="sr-only">{format(t.optionsLabel, { index: current + 1 })}</legend>
        <p className="font-display text-xl leading-snug font-extrabold text-foreground md:text-[22px]">
          {q.question}
        </p>
        <div
          role="radiogroup"
          aria-label={format(t.optionsLabel, { index: current + 1 })}
          className="flex flex-col gap-2"
        >
          {q.options.map((opt, i) => {
            const selected = chosen === i
            const showRight = reveal && correct === i
            const showWrong = reveal && selected && correct !== null && correct !== i
            return (
              <button
                key={i}
                type="button"
                role="radio"
                aria-checked={selected}
                onClick={() => choose(i)}
                className={cn(
                  'flex min-h-14 items-center gap-3 rounded-control border px-4 py-2 text-left text-base transition-colors duration-150 ease-standard outline-none focus-visible:ring-2 focus-visible:ring-primary/40',
                  selected
                    ? 'border-primary bg-primary-soft text-foreground'
                    : 'border-border text-foreground hover:border-primary',
                  showRight && 'border-success',
                  showWrong && 'border-danger',
                )}
              >
                <span
                  aria-hidden="true"
                  className={cn(
                    'inline-flex size-7 shrink-0 items-center justify-center rounded-full border text-sm font-semibold',
                    selected
                      ? 'border-primary bg-primary text-primary-foreground'
                      : 'border-border text-muted-foreground',
                  )}
                >
                  {L[i]}
                </span>
                <span className="min-w-0 flex-1 break-words">{opt}</span>
                {showRight && <span className="text-sm font-medium text-success">{t.correct}</span>}
                {showWrong && <span className="text-sm font-medium text-danger">{t.wrong}</span>}
              </button>
            )
          })}
        </div>
        {reveal && q.explanation && (
          <p className="text-sm text-muted-foreground">{q.explanation}</p>
        )}
      </fieldset>

      {last && unanswered > 0 && (
        <p className="text-sm text-warning">{format(t.unanswered, { count: unanswered })}</p>
      )}
      {submit.isError && <InlineAlert>{getErrorMessage(submit.error)}</InlineAlert>}

      <div className="sticky bottom-0 flex items-center justify-between gap-3 bg-background py-3">
        <Button
          variant="secondary"
          disabled={current === 0}
          onClick={() => setCurrent((c) => c - 1)}
        >
          {t.previous}
        </Button>
        {last ? (
          <Button
            disabled={submit.isPending}
            onClick={() => submit.mutate(answers, { onSuccess: onSubmitted })}
          >
            {submit.isPending ? t.submitting : t.submit}
          </Button>
        ) : (
          <Button onClick={() => setCurrent((c) => c + 1)}>{t.next}</Button>
        )}
      </div>
    </div>
  )
}

/** Kết quả (thiết kế §2.4): điểm đậm `font-display` 36, mỗi câu Đúng/Sai/Bỏ trống luôn kèm chữ + giải thích. */
export function QuizResult({
  attempt,
  questions,
  onRetake,
}: {
  attempt: QuizAttempt
  questions: QuizQuestion[]
  onRetake: () => void
}) {
  const navigate = useNavigate()
  const wrong = attempt.results
    .map((r, i) => (r.correct ? null : questions[i]?.question))
    .filter((x): x is string => !!x)

  return (
    <div className="flex max-w-2xl flex-col gap-6">
      <div>
        <h2 className="font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase">
          {t.resultTitle}
        </h2>
        <p className="mt-1 font-display text-3xl font-extrabold text-foreground sm:text-4xl">
          {format(t.score, { score: Number(attempt.score), total: Number(attempt.total) })}
        </p>
      </div>
      <ol className="flex flex-col gap-4">
        {attempt.results.map((r, i) => {
          const q = questions[i]
          const chosen = Number(r.chosen)
          const right = Number(r.correctIndex)
          const skipped = chosen < 0
          const Icon = r.correct ? CheckCircleIcon : skipped ? MinusCircleIcon : XCircleIcon
          return (
            <li
              key={i}
              className="flex flex-col gap-2 rounded-card border border-border bg-surface p-4"
            >
              <p className="flex items-start gap-2 font-medium text-foreground">
                <Icon
                  size={20}
                  aria-hidden="true"
                  className={cn(
                    'mt-0.5 shrink-0',
                    r.correct ? 'text-success' : skipped ? 'text-muted-foreground' : 'text-danger',
                  )}
                />
                <span className="min-w-0">
                  <span
                    className={cn(
                      'mr-2 text-sm font-semibold',
                      r.correct
                        ? 'text-success'
                        : skipped
                          ? 'text-muted-foreground'
                          : 'text-danger',
                    )}
                  >
                    {r.correct ? t.correct : skipped ? t.skipped : t.wrong}
                  </span>
                  {q?.question}
                </span>
              </p>
              {q && (
                <div className="flex flex-col gap-1 pl-7 text-sm">
                  {!r.correct && !skipped && (
                    <p className="text-muted-foreground">
                      {format(t.yourAnswer, { option: `${L[chosen]}. ${q.options[chosen] ?? ''}` })}
                    </p>
                  )}
                  <p className="text-foreground">
                    {format(t.correctAnswer, { option: `${L[right]}. ${q.options[right] ?? ''}` })}
                  </p>
                  {r.explanation && <p className="text-muted-foreground">{r.explanation}</p>}
                </div>
              )}
            </li>
          )
        })}
      </ol>
      <div className="flex flex-wrap gap-3">
        <Button onClick={onRetake}>{t.retake}</Button>
        {wrong.length > 0 && (
          <Button
            variant="secondary"
            onClick={() =>
              void navigate(
                `/tro-giang/on-tap?tao=flashcard&chu-de=${encodeURIComponent(wrong.join('; ').slice(0, 200))}`,
              )
            }
          >
            {t.flashFromWrong}
          </Button>
        )}
      </div>
    </div>
  )
}
