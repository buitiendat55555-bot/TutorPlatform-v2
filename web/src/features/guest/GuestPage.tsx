import { HandWavingIcon, SmileyIcon, HourglassIcon } from '@phosphor-icons/react'
import { useState, type FormEvent } from 'react'
import { useNavigate, useParams } from 'react-router'

import { getErrorMessage } from '@/api/problem'
import { BrandMark } from '@/app/layouts/Brand'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { formatTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import {
  clearGuestSession,
  isGuestCode,
  joinAsGuest,
  loadGuestSession,
  normalizeGuestName,
  saveGuestSession,
} from './api'
import { GuestPoll } from './components/GuestPoll'
import { GuestQna } from './components/GuestQna'
import { GuestQuiz } from './components/GuestQuiz'
import type { GuestJoined } from './types'
import { useGuestRoom } from './useGuestRoom'

const t = strings.guest

function Header({ subtitle }: { subtitle?: string }) {
  return (
    <header className="flex items-center gap-3 border-b-2 border-margin-line bg-surface px-5 py-3">
      <BrandMark size={32} />
      <div className="min-w-0 flex-1">
        <p className="font-display text-base font-bold text-foreground">{strings.app.name}</p>
        {subtitle && <p className="truncate text-sm text-muted-foreground">{subtitle}</p>}
      </div>
      <span className="shrink-0 rounded-full bg-primary-soft px-3 py-1 text-sm font-semibold text-primary">
        {t.badge}
      </span>
    </header>
  )
}

/**
 * Form "nhãn vở": khách ghi mã + tên như điền nhãn bìa vở. Mã lấy sẵn từ đường dẫn QR (`/khach/:code`).
 */
function JoinForm({
  initialCode,
  onJoined,
}: {
  initialCode: string
  onJoined: (j: GuestJoined, code: string) => void
}) {
  const [code, setCode] = useState(initialCode)
  const [name, setName] = useState('')
  const [errors, setErrors] = useState<{ code?: string; name?: string; form?: string }>({})
  const [busy, setBusy] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    const cleanName = normalizeGuestName(name)
    const next = {
      code: isGuestCode(code) ? undefined : t.join.codeInvalid,
      name: cleanName ? undefined : t.join.nameInvalid,
    }
    setErrors(next)
    if (next.code || next.name || !cleanName) return
    setBusy(true)
    try {
      onJoined(await joinAsGuest(code, cleanName), code)
    } catch (error) {
      setErrors({ form: getErrorMessage(error) })
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="mx-auto flex w-full max-w-md flex-col gap-6 px-5 py-8">
      <div className="flex flex-col gap-2">
        <h1 className="font-display text-3xl font-extrabold text-foreground">{t.join.title}</h1>
        <p className="text-muted-foreground">{t.join.lead}</p>
      </div>
      <form
        noValidate
        onSubmit={submit}
        aria-label={t.join.title}
        className="relative flex flex-col gap-5 rounded-[18px] border-2 border-b-4 border-primary bg-surface p-5 pt-7"
      >
        <span
          aria-hidden="true"
          className="absolute -top-3 left-5 rounded-full bg-highlight px-3 py-0.5 font-hand text-lg text-highlight-foreground"
        >
          {t.badge}
        </span>
        {errors.form && <InlineAlert>{errors.form}</InlineAlert>}
        <FormField label={t.join.codeLabel} hint={t.join.codeHint} error={errors.code}>
          <Input
            inputMode="numeric"
            autoComplete="one-time-code"
            maxLength={6}
            value={code}
            onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
            className="font-display text-2xl font-bold tracking-[0.3em] tabular-nums"
          />
        </FormField>
        <FormField label={t.join.nameLabel} hint={t.join.nameHint} error={errors.name}>
          <Input
            autoComplete="nickname"
            maxLength={40}
            placeholder={t.join.namePlaceholder}
            value={name}
            onChange={(e) => setName(e.target.value)}
          />
        </FormField>
        <Button type="submit" size="lg" disabled={busy}>
          {busy ? t.join.submitting : t.join.submit}
        </Button>
      </form>
      <p className="text-sm text-muted-foreground">{t.join.privacy}</p>
    </div>
  )
}

function Room({ joined, onLeave }: { joined: GuestJoined; onLeave: () => void }) {
  const {
    status,
    room,
    quiz,
    offsetMs,
    answer,
    react,
    refresh,
    qna,
    liked,
    ask,
    like,
    poll,
    myVote,
    vote,
  } = useGuestRoom(joined)
  const title = room?.title ?? joined.title
  const subtitle = format(t.room.tutor, { name: room?.tutorName ?? joined.tutorName })

  if (status === 'ended' || status === 'expired') {
    return (
      <>
        <Header subtitle={title} />
        <div className="mx-auto flex max-w-md flex-col gap-4 px-5 py-10">
          <HandWavingIcon size={40} className="text-primary" aria-hidden="true" />
          <p className="text-lg text-foreground" role="status">
            {status === 'ended' ? t.room.ended : t.room.expired}
          </p>
          <Button variant="secondary" onClick={onLeave} className="self-start">
            {t.join.title}
          </Button>
        </div>
      </>
    )
  }

  return (
    <>
      <Header subtitle={`${title}. ${subtitle}`} />
      <div className="mx-auto flex w-full max-w-2xl flex-col gap-6 px-5 py-6">
        <div className="flex flex-wrap items-baseline justify-between gap-2">
          <p className="text-foreground">{format(t.room.youAre, { name: joined.name })}</p>
          <p className="text-sm text-muted-foreground tabular-nums">
            {format(t.room.until, { time: formatTime(joined.expiresAt) })}
          </p>
        </div>
        {status !== 'connected' && (
          <p
            role="status"
            className="rounded-card border border-warning bg-surface px-4 py-3 text-sm text-foreground"
          >
            {status === 'connecting' ? t.room.connecting : t.room.reconnecting}
          </p>
        )}

        {quiz ? (
          <GuestQuiz
            quiz={quiz}
            guestId={room?.guestId ?? joined.guestId}
            offsetMs={offsetMs}
            onAnswer={(i, c) => void answer(i, c)}
            onReveal={() => void refresh()}
          />
        ) : (
          <section className="rounded-card border border-border bg-surface bg-ruled px-5 py-6">
            <h1 className="font-display text-xl font-bold text-foreground">
              {t.room.waitingTitle}
            </h1>
            <p className="mt-2 max-w-[60ch] text-muted-foreground">{t.room.waitingBody}</p>
          </section>
        )}

        <section aria-labelledby="guest-reactions" className="flex flex-col gap-3">
          <h2 id="guest-reactions" className="font-display text-lg font-bold text-foreground">
            {t.reactions.title}
          </h2>
          <div className="grid grid-cols-2 gap-3">
            <Button
              variant="secondary"
              size="lg"
              disabled={status !== 'connected'}
              onClick={() => void react('understood')}
            >
              <SmileyIcon aria-hidden="true" />
              {t.reactions.understood}
            </Button>
            <Button
              variant="secondary"
              size="lg"
              disabled={status !== 'connected'}
              onClick={() => void react('slow_down')}
            >
              <HourglassIcon aria-hidden="true" />
              {t.reactions.slowDown}
            </Button>
          </div>
        </section>
        {poll && <GuestPoll poll={poll} myVote={myVote} onVote={(i) => void vote(i)} />}
        <GuestQna
          qna={qna}
          liked={liked}
          disabled={status !== 'connected'}
          onAsk={ask}
          onLike={(id, value) => void like(id, value)}
        />
        <Button variant="link" onClick={onLeave} className="self-start">
          {t.room.leave}
        </Button>
      </div>
    </>
  )
}

/** `/khach/:code?` — trang công khai cho khách quét mã QR (không cần đăng nhập). */
export function GuestPage() {
  const { code: rawCode = '' } = useParams()
  const navigate = useNavigate()
  const code = isGuestCode(rawCode) ? rawCode : ''
  const [joined, setJoined] = useState<GuestJoined | null>(() =>
    code ? loadGuestSession(code) : null,
  )

  if (joined) {
    return (
      <Room
        key={joined.token}
        joined={joined}
        onLeave={() => {
          clearGuestSession(code)
          setJoined(null)
        }}
      />
    )
  }

  return (
    <>
      <Header />
      <JoinForm
        initialCode={code}
        onJoined={(j, used) => {
          saveGuestSession(used, j)
          // Mã nhập tay (không qua QR) ⇒ đưa vào đường dẫn để tải lại trang vẫn giữ phiên.
          if (used !== code) void navigate(`/khach/${used}`, { replace: true })
          setJoined(j)
        }}
      />
    </>
  )
}
