import { CheckCircleIcon, HeartIcon, PaperPlaneTiltIcon } from '@phosphor-icons/react'
import { useState, type FormEvent } from 'react'

import { Button } from '@/components/ui/button'
import { Textarea } from '@/components/ui/textarea'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { normalizeQuestion } from '../api'
import type { Qna, QnaQuestion } from '../types'

const t = strings.guest.qna

/** Một câu hỏi: dòng kẻ vở, tim bên phải; câu đã trả lời mờ đi và có dấu tích. */
export function QnaItem({
  question,
  liked,
  onLike,
  large = false,
}: {
  question: QnaQuestion
  liked?: boolean
  onLike?: (value: boolean) => void
  large?: boolean
}) {
  const label = format(liked ? t.unlike : t.like, { text: question.text })
  return (
    <li
      className={cn(
        'flex items-start gap-3 px-4 py-3 motion-safe:transition-colors motion-safe:duration-200',
        question.answered && 'opacity-60',
      )}
    >
      <div className="min-w-0 flex-1">
        <p
          className={cn(
            'break-words text-foreground',
            large ? 'text-2xl leading-snug font-semibold' : 'text-base',
          )}
        >
          {question.text}
        </p>
        <p
          className={cn(
            'mt-1 flex flex-wrap gap-2 text-muted-foreground',
            large ? 'text-base' : 'text-xs',
          )}
        >
          {question.answered && (
            <span className="inline-flex items-center gap-1 font-semibold text-success">
              <CheckCircleIcon aria-hidden="true" weight="fill" />
              {t.answered}
            </span>
          )}
          {question.fromGuest && <span>{t.fromGuest}</span>}
        </p>
      </div>
      {onLike ? (
        <button
          type="button"
          aria-pressed={liked}
          aria-label={label}
          onClick={() => onLike(!liked)}
          className={cn(
            'flex min-h-11 min-w-14 shrink-0 items-center justify-center gap-1 rounded-full border-2 px-3 font-semibold tabular-nums',
            'focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-ring',
            liked
              ? 'border-primary bg-primary text-primary-foreground'
              : 'border-border bg-surface text-foreground hover:border-primary',
          )}
        >
          <HeartIcon aria-hidden="true" weight={liked ? 'fill' : 'regular'} />
          {question.likes}
        </button>
      ) : (
        <span
          aria-label={format(t.likes, { count: question.likes })}
          className={cn(
            'flex shrink-0 items-center gap-1 rounded-full bg-highlight px-3 py-1 font-bold text-highlight-foreground tabular-nums',
            large ? 'text-2xl' : 'text-sm',
          )}
        >
          <HeartIcon aria-hidden="true" weight="fill" />
          {question.likes}
        </span>
      )}
    </li>
  )
}

/** Hỏi đáp ẩn danh cho khách (Đợt 17): ô gửi câu hỏi + danh sách có tim. */
export function GuestQna({
  qna,
  liked,
  disabled,
  onAsk,
  onLike,
}: {
  qna: Qna | null
  liked: ReadonlySet<string>
  disabled?: boolean
  onAsk: (text: string) => Promise<boolean>
  onLike: (id: string, value: boolean) => void
}) {
  const [text, setText] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const questions = qna?.questions ?? []

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const clean = normalizeQuestion(text)
    if (!clean) {
      setError(t.invalid)
      return
    }
    setError(null)
    setBusy(true)
    try {
      if (await onAsk(clean)) setText('')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section aria-labelledby="guest-qna" className="flex flex-col gap-3">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h2 id="guest-qna" className="font-display text-lg font-bold text-foreground">
          {t.title}
        </h2>
        <span className="text-sm text-muted-foreground tabular-nums">
          {format(t.count, { count: questions.length })}
        </span>
      </div>
      <p className="text-sm text-muted-foreground">{t.lead}</p>
      <form noValidate onSubmit={submit} className="flex flex-col gap-2">
        <label htmlFor="guest-qna-text" className="sr-only">
          {t.label}
        </label>
        <Textarea
          id="guest-qna-text"
          rows={2}
          maxLength={200}
          placeholder={t.placeholder}
          value={text}
          aria-invalid={error ? true : undefined}
          aria-describedby={error ? 'guest-qna-error' : undefined}
          onChange={(e) => setText(e.target.value)}
        />
        {error && (
          <p id="guest-qna-error" role="alert" className="text-sm text-destructive">
            {error}
          </p>
        )}
        <Button type="submit" disabled={disabled || busy} className="self-end">
          <PaperPlaneTiltIcon aria-hidden="true" />
          {t.submit}
        </Button>
      </form>
      {questions.length === 0 ? (
        <p className="rounded-card border border-dashed border-border px-4 py-5 text-center text-muted-foreground">
          {t.empty}
        </p>
      ) : (
        <ul className="divide-y divide-border overflow-hidden rounded-card border border-border bg-surface">
          {questions.map((q) => (
            <QnaItem
              key={q.id}
              question={q}
              liked={liked.has(q.id)}
              onLike={disabled ? undefined : (v) => onLike(q.id, v)}
            />
          ))}
        </ul>
      )}
    </section>
  )
}
