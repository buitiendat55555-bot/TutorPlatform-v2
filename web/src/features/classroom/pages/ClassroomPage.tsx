import {
  ArrowLeftIcon,
  ArrowSquareOutIcon,
  FlagCheckeredIcon,
  NotePencilIcon,
} from '@phosphor-icons/react'
import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { toast } from 'sonner'

import { isApiError } from '@/api/problem'
import { NotFoundPage } from '@/app/NotFoundPage'
import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { ClassroomAssistant } from '@/features/ai'
import { useAuthState } from '@/features/auth'
import { cn } from '@/lib/cn'
import { formatDateTime, formatTime } from '@/lib/format'
import { useMediaQuery, useNow } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'
import { getRealtimeErrorMessage, hubManager, type HubStatus } from '@/lib/realtime'

import { Lobby } from '../components/Lobby'
import { VideoPanel } from '../components/VideoPanel'
import { useClassroomSession, type ClassroomSession } from '../queries'
import type { SignalEvent } from '../types'
import { useClassroomRoom } from '../useClassroomRoom'
import {
  getLocalMedia,
  getScreenTrack,
  stopStream,
  type LocalMedia,
  type MediaProblem,
} from '../webrtc/media'
import { ClassTools } from '../tools/ClassTools'
import { usePeerConnection } from '../webrtc/usePeerConnection'
import { Whiteboard } from '../whiteboard/Whiteboard'

const t = strings.classroom

/** Cửa sổ vào lớp lấy thẳng mốc của server (`canJoinFrom/Until`), giờ Việt Nam. */
function windowText(info: Pick<ClassroomSession, 'canJoinFrom' | 'canJoinUntil'>) {
  return format(t.ended.body, {
    from: formatDateTime(info.canJoinFrom),
    until: formatDateTime(info.canJoinUntil),
  })
}

function homeFor(role: string | null) {
  return role === 'Tutor' ? '/gia-su-cua-toi/lich-day' : '/hoc-vien/lich-hoc'
}

function EndedScreen({
  body,
  role,
  title = t.ended.title,
}: {
  body: string
  role: string | null
  title?: string
}) {
  return (
    <div className="mx-auto flex min-h-dvh max-w-xl flex-col items-start justify-center gap-4 px-6">
      <FlagCheckeredIcon size={40} aria-hidden="true" className="text-primary" />
      <h1 className="text-3xl font-extrabold">{title}</h1>
      <p className="text-muted-foreground">{body}</p>
      <Button asChild>
        <Link to={homeFor(role)}>{t.ended.back}</Link>
      </Button>
    </div>
  )
}

function StatusDot({ status, joined }: { status: HubStatus; joined: boolean }) {
  const s = t.status
  const [label, tone] =
    status === 'connected' && joined
      ? [s.connected, 'bg-success']
      : status === 'reconnecting' || status === 'connecting' || status === 'connected'
        ? [status === 'reconnecting' ? s.reconnecting : s.connecting, 'bg-warning']
        : [s.disconnected, 'bg-danger']
  return (
    <span role="status" className="flex shrink-0 items-center gap-2 text-sm text-muted-foreground">
      <span aria-hidden="true" className={cn('size-2 rounded-full', tone)} />
      <span className="max-sm:sr-only">{label}</span>
    </span>
  )
}

function Banner({ tone, children }: { tone: 'muted' | 'warning'; children: React.ReactNode }) {
  return (
    <div
      role="status"
      className={cn(
        'flex flex-wrap items-center gap-2 rounded-control border px-3 py-2 text-sm',
        tone === 'warning'
          ? 'border-warning/50 bg-warning/10 text-foreground'
          : 'border-border bg-surface text-muted-foreground',
      )}
    >
      {children}
    </div>
  )
}

function Room({
  info,
  media,
  onLeft,
}: {
  info: ClassroomSession
  media: { stream: MediaStream | null }
  onLeft: () => void
}) {
  const { user } = useAuthState()
  const myId = user?.id ?? ''
  const now = useNow(30_000)
  const wide = useMediaQuery('(min-width: 1024px)')
  const signalHandler = useRef<(e: SignalEvent) => void>(() => {})
  const room = useClassroomRoom({
    sessionId: info.sessionId,
    myId,
    onSignal: (e) => signalHandler.current(e),
  })
  const peer = usePeerConnection({
    sessionId: info.sessionId,
    active: room.joined && room.peer !== null,
    epoch: room.peerEpoch,
    polite: info.myRole !== 'Tutor',
    iceServers: info.iceServers.map((s) => ({
      urls: s.urls,
      username: s.username ?? undefined,
      credential: s.credential ?? undefined,
    })),
    localStream: media.stream,
  })
  useEffect(() => {
    signalHandler.current = (e) => void peer.handleSignal(e.type, e.payload)
  })

  const [aiOpen, setAiOpen] = useState(false)
  const aiButton = useRef<HTMLButtonElement>(null)
  const [micOn, setMicOn] = useState(true)
  const [camOn, setCamOn] = useState(true)
  const [sharing, setSharing] = useState<MediaStreamTrack | null>(null)
  const [localView, setLocalView] = useState<MediaStream | null>(media.stream)
  // Track chia sẻ màn hình + listener `ended` để gỡ/dừng khi rời phòng hoặc unmount (không để
  // trình duyệt tiếp tục chia sẻ màn hình sau khi đã rời lớp).
  const share = useRef<{ track: MediaStreamTrack; onEnded: () => void } | null>(null)
  const mounted = useRef(true)

  const stopSharing = useCallback(() => {
    const current = share.current
    if (!current) return
    share.current = null
    current.track.removeEventListener('ended', current.onEnded)
    current.track.stop()
  }, [])

  useEffect(() => {
    mounted.current = true
    return () => {
      mounted.current = false
      stopSharing()
    }
  }, [stopSharing])

  function toggleTrack(kind: 'audio' | 'video', on: boolean) {
    media.stream?.getTracks().forEach((tr) => {
      if (tr.kind === kind) tr.enabled = on
    })
  }

  async function backToCamera() {
    stopSharing()
    setSharing(null)
    setLocalView(media.stream)
    const camera = media.stream?.getVideoTracks()[0] ?? null
    try {
      await peer.replaceVideoTrack(camera)
      if (!camera) toast(t.video.noCameraAfterShare)
    } catch {
      toast.error(t.video.switchError)
    }
  }

  async function toggleShare() {
    if (share.current) {
      await backToCamera()
      return
    }
    const track = await getScreenTrack()
    if (!track) {
      toast.error(t.video.shareError)
      return
    }
    // Rời phòng trong lúc đang chọn màn hình ⇒ không giữ track.
    if (!mounted.current) {
      track.stop()
      return
    }
    const onEnded = () => void backToCamera()
    track.addEventListener('ended', onEnded)
    share.current = { track, onEnded }
    try {
      await peer.replaceVideoTrack(track)
    } catch {
      stopSharing()
      toast.error(t.video.shareError)
      return
    }
    setSharing(track)
    setLocalView(new MediaStream([track]))
  }

  async function leave() {
    stopSharing()
    peer.hangup()
    await room.leave()
    onLeft()
  }

  if (room.ended)
    return (
      <EndedScreen
        role={info.myRole}
        body={room.ended === 'classroom.outside_window' ? windowText(info) : t.ended.unavailable}
      />
    )

  const ends = Date.parse(info.endsAt)
  const minutesLeft = Math.round((ends - now) / 60_000)
  const fallback = info.fallbackMeetingUrl

  const video = (
    <VideoPanel
      compact={!wide || aiOpen}
      peerName={info.counterpart.fullName}
      remoteStream={peer.remoteStream}
      localStream={localView}
      micOn={micOn}
      camOn={camOn}
      sharing={sharing !== null}
      hungUp={peer.hungUp}
      canShare={typeof navigator !== 'undefined' && !!navigator.mediaDevices?.getDisplayMedia}
      onToggleMic={() => {
        toggleTrack('audio', !micOn)
        setMicOn(!micOn)
      }}
      onToggleCam={() => {
        toggleTrack('video', !camOn)
        setCamOn(!camOn)
      }}
      onToggleShare={() => void toggleShare()}
      onHangup={peer.hangup}
      onCallAgain={peer.callAgain}
    />
  )

  const tools = (
    <ClassTools
      sessionId={info.sessionId}
      myId={myId}
      isTutor={info.myRole === 'Tutor'}
      timer={room.breakTimer}
      nameOf={(id) => (room.peer?.userId === id ? room.peer.fullName : info.counterpart.fullName)}
    />
  )

  return (
    <div className="flex min-h-dvh flex-col">
      <header className="sticky top-0 z-20 flex min-h-14 items-center gap-3 border-b border-border bg-background px-2 sm:px-4">
        <Button variant="ghost" onClick={() => void leave()} className="shrink-0">
          <ArrowLeftIcon aria-hidden="true" />
          <span className="max-sm:sr-only">{t.leave}</span>
        </Button>
        <div className="min-w-0 flex-1">
          <h1 className="truncate font-sans text-base font-semibold tracking-normal">
            {format(t.header, { subject: info.subjectName, name: info.counterpart.fullName })}
          </h1>
          <p className="truncate text-xs text-muted-foreground tabular-nums sm:text-sm">
            {format(t.timeRange, {
              start: formatTime(info.startsAt),
              end: formatTime(info.endsAt),
            })}
            {' · '}
            {minutesLeft >= 0
              ? format(t.remaining, { minutes: minutesLeft })
              : format(t.overtime, { minutes: -minutesLeft })}
          </p>
        </div>
        <StatusDot status={room.status} joined={room.joined} />
        <Button
          ref={aiButton}
          variant={aiOpen ? 'secondary' : 'ghost'}
          className="shrink-0"
          aria-label={strings.ai.classroom.openLabel}
          aria-expanded={aiOpen}
          aria-controls={aiOpen ? 'classroom-ai' : undefined}
          onClick={() => setAiOpen((o) => !o)}
        >
          <NotePencilIcon aria-hidden="true" />
          <span className="max-sm:sr-only">{strings.ai.classroom.open}</span>
        </Button>
      </header>

      <div
        className={cn(
          'mx-auto grid w-full max-w-[1440px] flex-1 gap-4 p-3 sm:p-4',
          wide && aiOpen
            ? 'lg:grid-cols-[minmax(0,1fr)_360px]'
            : 'lg:grid-cols-[minmax(0,1fr)_320px]',
        )}
      >
        <div className="flex min-w-0 flex-col gap-3">
          {room.status === 'limited' && (
            <Banner tone="warning">
              {strings.errors.realtime.tooManyConnections}
              <Button variant="link" size="sm" onClick={() => hubManager.retry('classroom')}>
                {strings.chat.reconnect}
              </Button>
            </Banner>
          )}
          {room.joinError !== null && (
            <ErrorState
              error={null}
              title={getRealtimeErrorMessage(room.joinError)}
              onRetry={() => hubManager.retry('classroom')}
            />
          )}
          {room.joined && room.peer === null && (
            <Banner tone="muted">{t.status.peerWaiting}</Banner>
          )}
          {peer.displaced && <Banner tone="muted">{t.status.videoElsewhere}</Banner>}
          {room.peer && !peer.hungUp && !peer.displaced && peer.state === 'connecting' && (
            <Banner tone="muted">{t.status.videoConnecting}</Banner>
          )}
          {peer.videoLost && (
            <Banner tone="warning">
              {t.status.videoLost}
              {fallback && (
                <a
                  href={fallback}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="inline-flex items-center gap-1 font-medium text-primary underline underline-offset-2"
                >
                  {t.lobby.fallbackLink}
                  <ArrowSquareOutIcon size={14} aria-hidden="true" />
                  <span className="sr-only">{t.lobby.newTab}</span>
                </a>
              )}
            </Banner>
          )}
          {peer.hungUp && <Banner tone="muted">{t.video.callEnded}</Banner>}
          {(!wide || aiOpen) && video}
          {(!wide || aiOpen) && tools}
          <Whiteboard
            strokes={room.strokes}
            userId={myId}
            disabled={!room.joined}
            saving={room.saving}
            onDraw={room.draw}
            onUndo={room.undo}
            onClear={room.clear}
            onSave={room.save}
          />
          <p className="text-xs text-muted-foreground sm:hidden">{t.board.rotateHint}</p>
        </div>
        {wide && !aiOpen && (
          <aside className="flex flex-col gap-4">
            {video}
            {tools}
          </aside>
        )}
        {(aiOpen || !wide) && (
          <ClassroomAssistant
            id="classroom-ai"
            bookingId={info.bookingId}
            open={aiOpen}
            onOpenChange={setAiOpen}
            docked={wide}
            returnFocus={aiButton}
          />
        )}
      </div>
    </div>
  )
}

/**
 * Phòng học `/phong-hoc/:sessionId` (W10, thiết kế §4.16): toàn màn hình. Ngoài cửa sổ ⇒ sảnh chờ
 * đếm ngược; buổi không còn mở ⇒ "Buổi học đã kết thúc"; không có camera vẫn vào được với bảng trắng.
 */
export function ClassroomPage() {
  const { sessionId = '' } = useParams()
  const { activeRole } = useAuthState()
  const navigate = useNavigate()
  const query = useClassroomSession(sessionId)
  const now = useNow(1000)
  const [entered, setEntered] = useState(false)
  const [media, setMedia] = useState<{
    stream: MediaStream | null
    problem: MediaProblem
    checking: boolean
  }>({ stream: null, problem: null, checking: true })
  const streamRef = useRef<MediaStream | null>(null)
  const enteredRef = useRef(false)
  const [mediaAttempt, setMediaAttempt] = useState(0)

  // Xin camera/micro ở sảnh chờ, dùng lại trong phòng; tắt hẳn khi rời trang. Hộp xin quyền bỏ
  // ngỏ quá lâu ⇒ vẫn cho vào lớp; người dùng cấp muộn (còn ở sảnh) ⇒ nhận luồng muộn.
  useEffect(() => {
    let alive = true
    const adopt = (m: LocalMedia) => {
      if (!alive || enteredRef.current) {
        stopStream(m.stream)
        return
      }
      if (streamRef.current !== m.stream) stopStream(streamRef.current)
      streamRef.current = m.stream
      setMedia({ ...m, checking: false })
    }
    void getLocalMedia({ onLate: adopt }).then(adopt)
    return () => {
      alive = false
      stopStream(streamRef.current)
      streamRef.current = null
    }
  }, [mediaAttempt])

  const retryDevices = useCallback(() => {
    setMedia({ stream: null, problem: null, checking: true })
    setMediaAttempt((n) => n + 1)
  }, [])

  // Tới giờ mở lớp ⇒ tải lại thông tin (canJoinNow do server quyết).
  const opensAt = query.data ? Date.parse(query.data.canJoinFrom) : 0
  const { refetch } = query
  const opened = query.data?.canJoinNow === true || (opensAt > 0 && now >= opensAt)
  useEffect(() => {
    if (opened && query.data && !query.data.canJoinNow) void refetch()
  }, [opened, query.data, refetch])

  const onLeft = useCallback(() => navigate(homeFor(activeRole)), [navigate, activeRole])

  if (query.isPending)
    return (
      <div role="status" className="mx-auto grid max-w-5xl gap-6 px-4 py-16 md:grid-cols-2">
        <span className="sr-only">{strings.common.states.loading}</span>
        <div className="flex flex-col gap-4">
          <Skeleton className="h-10 w-3/4" />
          <Skeleton className="h-5 w-1/2" />
          <Skeleton className="h-12 w-32" />
        </div>
        <Skeleton className="aspect-video rounded-card" />
      </div>
    )

  if (query.isError) {
    const e = query.error
    if (isApiError(e) && e.status === 404) return <NotFoundPage />
    if (isApiError(e) && e.code === 'classroom.session_unavailable')
      return <EndedScreen role={activeRole} body={t.ended.unavailable} />
    return (
      <div className="mx-auto max-w-2xl px-4 py-16">
        <ErrorState error={e} title={t.errorTitle} onRetry={() => query.refetch()} />
      </div>
    )
  }

  const info = query.data
  // Lớp nhóm (WebRTC mesh, lưới video) chỉ làm trên app; web là bản tối giản (ADR 0023).
  if (info.isGroup)
    return <EndedScreen role={activeRole} title={t.ended.groupTitle} body={t.ended.groupBody} />
  if (now > Date.parse(info.canJoinUntil))
    return <EndedScreen role={activeRole} body={windowText(info)} />

  if (!entered)
    return (
      <Lobby
        canJoinFrom={info.canJoinFrom}
        now={now}
        canJoin={info.canJoinNow}
        checking={media.checking}
        stream={media.stream}
        problem={media.problem}
        fallbackUrl={info.fallbackMeetingUrl}
        backTo={homeFor(activeRole)}
        onRetryDevices={retryDevices}
        session={{
          subjectName: info.subjectName,
          counterpartName: info.counterpart.fullName,
          startsAt: info.startsAt,
          endsAt: info.endsAt,
        }}
        onJoin={() => {
          enteredRef.current = true
          setEntered(true)
        }}
      />
    )

  return <Room info={info} media={media} onLeft={onLeft} />
}
