import {
  ArrowsOutIcon,
  ChartBarHorizontalIcon,
  ChatCircleTextIcon,
  TrophyIcon,
} from '@phosphor-icons/react'
import { QRCodeSVG } from 'qrcode.react'
import { useCallback, useEffect, useState } from 'react'
import { useLocation, useParams } from 'react-router'

import { ApiError } from '@/api/problem'
import { BrandMark } from '@/app/layouts/Brand'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { formatTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { guestJoinUrl, isGuestCode, presentGuest, presenterKeyFromHash } from './api'
import { PollBars } from './components/GuestPoll'
import { QnaItem } from './components/GuestQna'
import type { GuestPresenter, LiveQuizLeader } from './types'
import { useGuestRoom } from './useGuestRoom'

const t = strings.guest.present

function Panel({
  icon,
  title,
  children,
  className,
}: {
  icon: React.ReactNode
  title: string
  children: React.ReactNode
  className?: string
}) {
  return (
    <section
      aria-label={title}
      className={cn(
        'flex min-h-0 min-w-0 flex-col gap-4 rounded-[22px] border-2 border-b-[6px] border-border bg-surface p-4 sm:p-6',
        className,
      )}
    >
      <h2 className="flex items-center gap-3 font-display text-3xl font-extrabold text-foreground">
        <span className="text-primary" aria-hidden="true">
          {icon}
        </span>
        {title}
      </h2>
      {children}
    </section>
  )
}

function Leaderboard({ leaders }: { leaders: LiveQuizLeader[] }) {
  return (
    <ol className="flex flex-col gap-3">
      {leaders.slice(0, 5).map((e) => (
        <li
          key={e.userId}
          className="flex items-center gap-4 rounded-card border border-border bg-background px-5 py-3 motion-safe:transition-all motion-safe:duration-300"
        >
          <span
            className={cn(
              'flex size-12 shrink-0 items-center justify-center rounded-full font-display text-2xl font-extrabold tabular-nums',
              e.rank <= 3 && e.score > 0
                ? 'bg-highlight text-highlight-foreground'
                : 'bg-muted text-muted-foreground',
            )}
          >
            {e.rank}
          </span>
          <span className="min-w-0 flex-1 truncate text-2xl font-semibold text-foreground">
            {e.name}
          </span>
          <span className="shrink-0 font-display text-2xl font-bold text-foreground tabular-nums">
            {format(strings.guest.quiz.points, { score: e.score })}
          </span>
        </li>
      ))}
    </ol>
  )
}

function Stage({ presenter, onExpired }: { presenter: GuestPresenter; onExpired: () => void }) {
  const { status, room, quiz, qna, poll } = useGuestRoom(presenter)
  // Cột giữa: hoạt động mới nhất — bình chọn mở sau kiểm tra nhanh thì hiện bình chọn, và ngược lại.
  const showPoll = !!poll && (!quiz || Date.parse(poll.createdAt) >= Date.parse(quiz.startsAt))
  useEffect(() => {
    if (status === 'expired' || status === 'ended') onExpired()
  }, [status, onExpired])

  const joinUrl = guestJoinUrl(window.location.origin, presenter.code)
  const questions = (qna?.questions ?? []).filter((q) => !q.answered).slice(0, 5)
  const title = room?.title ?? presenter.title
  const tutor = room?.tutorName ?? presenter.tutorName

  return (
    <div className="flex min-h-dvh flex-col bg-background bg-ruled">
      <header className="flex items-center gap-3 border-b-2 border-margin-line bg-surface px-4 py-3 sm:gap-4 sm:px-8 sm:py-4">
        <BrandMark size={44} />
        <div className="min-w-0 flex-1">
          <h1 className="truncate font-display text-2xl font-extrabold text-foreground sm:text-3xl">
            {title}
          </h1>
          <p className="truncate text-lg text-muted-foreground">
            {format(strings.guest.room.tutor, { name: tutor })}
          </p>
        </div>
        <span
          role="status"
          className={cn(
            'flex items-center gap-2 rounded-full px-4 py-1.5 text-lg font-semibold',
            status === 'connected'
              ? 'bg-primary-soft text-primary'
              : 'bg-muted text-muted-foreground',
          )}
        >
          <span
            aria-hidden="true"
            className={cn(
              'size-3 rounded-full',
              status === 'connected' ? 'bg-primary motion-safe:animate-pulse' : 'bg-warning',
            )}
          />
          {status === 'connected' ? t.live : t.reconnecting}
        </span>
        <Button
          variant="ghost"
          size="icon"
          aria-label={t.fullscreen}
          onClick={() => void document.documentElement.requestFullscreen?.()}
        >
          <ArrowsOutIcon aria-hidden="true" />
        </Button>
      </header>

      <main className="grid flex-1 grid-cols-1 gap-4 p-4 sm:gap-6 sm:p-8 lg:grid-cols-[minmax(0,30rem)_minmax(0,1fr)_minmax(0,1fr)]">
        <section
          aria-label={t.scan}
          className="flex min-w-0 flex-col items-center gap-5 rounded-[22px] border-2 border-b-[6px] border-primary bg-surface p-4 text-center sm:p-6"
        >
          <p className="font-hand text-3xl text-primary">{t.scan}</p>
          <div className="rounded-2xl bg-white p-4">
            <QRCodeSVG
              value={joinUrl}
              size={380}
              level="M"
              marginSize={2}
              title={joinUrl}
              className="h-auto w-full max-w-[380px]"
            />
          </div>
          <div>
            <p className="text-lg text-muted-foreground">{t.code}</p>
            <p
              data-testid="present-code"
              className="font-display text-6xl font-extrabold tracking-[0.12em] text-foreground tabular-nums xl:text-7xl"
            >
              {presenter.code}
            </p>
          </div>
          <p className="text-base [overflow-wrap:anywhere] text-muted-foreground">
            {format(t.orOpen, { url: joinUrl.replace(/\/khach\/\d+$/, '/khach') })}
          </p>
          <p className="mt-auto text-base text-muted-foreground tabular-nums">
            {format(t.until, { time: formatTime(presenter.expiresAt) })}
          </p>
        </section>

        {showPoll && poll ? (
          <Panel icon={<ChartBarHorizontalIcon size={32} weight="fill" />} title={t.poll}>
            <p className="text-3xl leading-snug font-semibold break-words text-foreground">
              {poll.question}
            </p>
            <PollBars poll={poll} large />
            <p className="text-xl text-muted-foreground">
              {poll.closed
                ? strings.guest.poll.closed
                : format(strings.guest.poll.votes, { count: poll.totalVotes })}
            </p>
          </Panel>
        ) : (
          <Panel icon={<TrophyIcon size={32} weight="fill" />} title={t.leaderboard}>
            {quiz && quiz.leaderboard.length > 0 ? (
              <Leaderboard leaders={quiz.leaderboard} />
            ) : (
              <p className="text-2xl text-muted-foreground">{t.noQuiz}</p>
            )}
          </Panel>
        )}

        <Panel icon={<ChatCircleTextIcon size={32} weight="fill" />} title={t.qna}>
          {questions.length > 0 ? (
            <ul className="flex flex-col divide-y divide-border overflow-hidden rounded-card border border-border bg-background">
              {questions.map((q) => (
                <QnaItem key={q.id} question={q} large />
              ))}
            </ul>
          ) : (
            <p className="text-2xl text-muted-foreground">{t.noQna}</p>
          )}
        </Panel>
      </main>
    </div>
  )
}

/**
 * `/trinh-chieu/:code` — màn hình lớn cho máy chiếu (Đợt 17): mã QR + mã vào lớp, bảng xếp hạng
 * kiểm tra nhanh và câu hỏi ẩn danh nổi bật, cập nhật trực tiếp. Không cần đăng nhập: đổi mã lấy
 * vé máy chiếu (chỉ xem). Vé mất ⇒ tự lấy vé mới bằng chính mã + khoá. Đợt 19: cần khoá máy chiếu `#k=` từ thẻ mời
 * của gia sư (mã QR công khai không đủ); API khởi động lại ⇒ khoá mới, gia sư mở lại thẻ mời lấy link mới.
 */
export function PresentPage() {
  const { code: rawCode = '' } = useParams()
  const code = isGuestCode(rawCode) ? rawCode : ''
  const key = presenterKeyFromHash(useLocation().hash)
  const [presenter, setPresenter] = useState<GuestPresenter | null>(null)
  const [state, setState] = useState<'loading' | 'ready' | 'notFound' | 'error'>(
    code && key ? 'loading' : 'notFound',
  )
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    if (!code || !key) return
    let cancelled = false
    presentGuest(code, key)
      .then((p) => {
        if (cancelled) return
        setPresenter(p)
        setState('ready')
      })
      .catch((error: unknown) => {
        if (cancelled) return
        setPresenter(null)
        setState(error instanceof ApiError && error.status === 404 ? 'notFound' : 'error')
      })
    return () => {
      cancelled = true
    }
  }, [code, key, attempt])

  const renew = useCallback(() => {
    setPresenter(null)
    setState('loading')
    setAttempt((a) => a + 1)
  }, [])

  if (state === 'ready' && presenter) {
    return <Stage key={presenter.token} presenter={presenter} onExpired={renew} />
  }

  return (
    <div className="flex min-h-dvh flex-col items-center justify-center gap-6 bg-background bg-ruled p-8 text-center">
      <BrandMark size={64} />
      <h1 className="font-display text-4xl font-extrabold text-foreground">{t.title}</h1>
      <p role="status" className="max-w-[48ch] text-2xl text-muted-foreground">
        {state === 'loading'
          ? t.loading
          : !code
            ? t.invalid
            : !key
              ? t.noKey
              : state === 'notFound'
                ? t.notFound
                : strings.errors.network}
      </p>
      {code && key && state !== 'loading' && (
        <Button size="lg" onClick={renew}>
          {t.retry}
        </Button>
      )}
    </div>
  )
}
