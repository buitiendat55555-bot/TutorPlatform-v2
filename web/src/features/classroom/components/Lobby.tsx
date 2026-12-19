import { ArrowLeftIcon, ArrowSquareOutIcon, VideoCameraSlashIcon } from '@phosphor-icons/react'
import { useEffect, useRef } from 'react'
import { Link } from 'react-router'

import { Button } from '@/components/ui/button'
import { formatShortDay, formatTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { formatCountdown } from '../time'
import type { MediaProblem } from '../webrtc/media'

const t = strings.classroom.lobby

interface LobbyProps {
  canJoinFrom: string
  now: number
  canJoin: boolean
  checking: boolean
  stream: MediaStream | null
  problem: MediaProblem
  fallbackUrl: string | null
  backTo: string
  onJoin: () => void
  /** Xin lại camera/micro (sau khi bị từ chối, không thấy thiết bị hoặc hộp xin quyền quá lâu). */
  onRetryDevices?: () => void
  /** Buổi học sắp vào: môn, đối phương, giờ (hiện như một phiếu nhỏ trên tiêu đề). */
  session?: { subjectName: string; counterpartName: string; startsAt: string; endsAt: string }
}

/**
 * Sảnh chờ (thiết kế §4.16): đếm ngược tới `canJoinFrom`, xem trước camera, nút "Vào lớp" khoá tới
 * giờ; không camera/micro vẫn vào được để dùng bảng trắng; link dự phòng mở tab mới.
 */
export function Lobby({
  canJoinFrom,
  now,
  canJoin,
  checking,
  stream,
  problem,
  fallbackUrl,
  backTo,
  onJoin,
  onRetryDevices,
  session,
}: LobbyProps) {
  const videoRef = useRef<HTMLVideoElement>(null)
  useEffect(() => {
    if (videoRef.current) videoRef.current.srcObject = stream
  }, [stream])
  const hasVideo = !!stream?.getVideoTracks().length

  return (
    <div className="mx-auto grid w-full max-w-5xl gap-6 px-4 py-6 md:grid-cols-12 md:gap-8 md:py-10">
      <Link
        to={backTo}
        className="inline-flex min-h-11 items-center gap-2 self-start rounded-control text-sm text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none md:col-span-12"
      >
        <ArrowLeftIcon size={16} aria-hidden="true" />
        {strings.classroom.ended.back}
      </Link>
      <div className="flex flex-col gap-4 md:col-span-5">
        {session && (
          <p className="flex flex-col border-l-2 border-primary pl-3 text-sm">
            <span className="font-semibold text-foreground">
              {format(strings.classroom.header, {
                subject: session.subjectName,
                name: session.counterpartName,
              })}
            </span>
            <span className="text-muted-foreground tabular-nums">
              {format(strings.classroom.timeRange, {
                start: formatTime(session.startsAt),
                end: formatTime(session.endsAt),
              })}
              {' · '}
              {formatShortDay(session.startsAt)}
            </span>
          </p>
        )}
        {canJoin ? (
          <>
            <h1 className="text-3xl font-extrabold">{t.ready}</h1>
            <p className="text-muted-foreground">{t.readyBody}</p>
          </>
        ) : (
          <>
            <h1 className="text-3xl font-extrabold">
              {format(t.opensAt, {
                time: `${formatTime(canJoinFrom)} ${formatShortDay(canJoinFrom)}`,
              })}
            </h1>
            <p className="text-lg text-muted-foreground tabular-nums" aria-live="polite">
              {format(t.opensIn, { countdown: formatCountdown(Date.parse(canJoinFrom) - now) })}
            </p>
          </>
        )}
        {problem && !checking && (
          <div
            role="status"
            className="flex flex-col items-start gap-2 rounded-control border border-warning/50 bg-warning/10 p-3 text-sm"
          >
            <p>
              {problem === 'denied'
                ? t.devicesDenied
                : problem === 'pending'
                  ? t.devicesPending
                  : t.devicesMissing}
            </p>
            {onRetryDevices && (
              <Button variant="secondary" size="sm" onClick={onRetryDevices}>
                {t.retryDevices}
              </Button>
            )}
          </div>
        )}
        <Button size="lg" className="self-start" disabled={!canJoin || checking} onClick={onJoin}>
          {t.join}
        </Button>
        {fallbackUrl && (
          <p className="text-sm text-muted-foreground">
            {t.fallbackQuestion}{' '}
            <a
              href={fallbackUrl}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 font-medium text-primary underline underline-offset-2"
            >
              {t.fallbackLink}
              <ArrowSquareOutIcon size={14} aria-hidden="true" />
              <span className="sr-only">{t.newTab}</span>
            </a>
          </p>
        )}
      </div>
      <div className="md:col-span-7">
        <div className="relative aspect-video overflow-hidden rounded-card border border-border bg-muted">
          <video
            ref={videoRef}
            autoPlay
            playsInline
            muted
            aria-label={t.preview}
            className={hasVideo ? 'size-full -scale-x-100 object-cover' : 'hidden'}
          />
          {!hasVideo && (
            <div className="absolute inset-0 flex flex-col items-center justify-center gap-2 text-muted-foreground">
              <VideoCameraSlashIcon size={32} aria-hidden="true" />
              <span className="text-sm">{checking ? t.checking : t.noCamera}</span>
            </div>
          )}
        </div>
      </div>
    </div>
  )
}
