import {
  MicrophoneIcon,
  MicrophoneSlashIcon,
  MonitorArrowUpIcon,
  PhoneDisconnectIcon,
  PhoneIcon,
  VideoCameraIcon,
  VideoCameraSlashIcon,
  UserIcon,
} from '@phosphor-icons/react'
import { useEffect, useRef } from 'react'

import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

const t = strings.classroom.video

function Video({
  stream,
  muted,
  label,
  mirrored,
  off,
  small,
  className,
}: {
  stream: MediaStream | null
  muted?: boolean
  label: string
  mirrored?: boolean
  off?: boolean
  /** Ô nhỏ (thanh video gọn): icon nhỏ hơn, chữ không xuống dòng. */
  small?: boolean
  className?: string
}) {
  const ref = useRef<HTMLVideoElement>(null)
  useEffect(() => {
    if (ref.current) ref.current.srcObject = stream
  }, [stream])
  const hasVideo =
    !off && !!stream && stream.getVideoTracks().some((tr) => tr.readyState === 'live')
  return (
    <div
      className={cn(
        'relative overflow-hidden rounded-card border border-border bg-muted',
        className,
      )}
    >
      <video
        ref={ref}
        autoPlay
        playsInline
        muted={muted}
        aria-label={label}
        className={cn(
          'size-full object-cover',
          mirrored && '-scale-x-100',
          !hasVideo && 'invisible',
        )}
      />
      {!hasVideo && (
        <div
          className={cn(
            'absolute inset-0 flex flex-col items-center justify-center text-muted-foreground',
            small ? 'gap-1 px-1' : 'gap-2',
          )}
        >
          <UserIcon size={small ? 18 : 28} aria-hidden="true" />
          <span className={cn('text-xs', small && 'truncate')}>{off ? t.camOff : t.noVideo}</span>
        </div>
      )}
    </div>
  )
}

export interface VideoPanelProps {
  peerName: string
  remoteStream: MediaStream | null
  localStream: MediaStream | null
  micOn: boolean
  camOn: boolean
  sharing: boolean
  hungUp: boolean
  canShare: boolean
  onToggleMic: () => void
  onToggleCam: () => void
  onToggleShare: () => void
  onHangup: () => void
  onCallAgain: () => void
  compact?: boolean
}

/** Video đối phương 16:9 + video mình nhỏ + nút mic/cam/chia sẻ/kết thúc (thiết kế §4.16). */
export function VideoPanel(p: VideoPanelProps) {
  return (
    <div
      className={cn(
        'flex gap-3',
        p.compact
          ? 'flex-wrap items-center rounded-card border border-border bg-surface p-2'
          : 'flex-col',
      )}
    >
      <div className={cn('flex gap-2', p.compact ? 'flex-row' : 'flex-col gap-3')}>
        <Video
          stream={p.remoteStream}
          small={p.compact}
          label={format(t.remote, { name: p.peerName })}
          className={p.compact ? 'aspect-video w-40' : 'aspect-video w-full'}
        />
        <Video
          stream={p.localStream}
          muted
          mirrored={!p.sharing}
          off={!p.camOn && !p.sharing}
          small={p.compact}
          label={t.local}
          className={p.compact ? 'aspect-video w-28' : 'aspect-video w-36 self-end'}
        />
      </div>
      <div className={cn('flex flex-wrap gap-2', p.compact && 'sm:ml-auto')}>
        <Button
          variant="secondary"
          size="icon"
          aria-label={p.micOn ? t.micOn : t.micOff}
          aria-pressed={!p.micOn}
          disabled={!p.localStream?.getAudioTracks().length}
          onClick={p.onToggleMic}
        >
          {p.micOn ? (
            <MicrophoneIcon aria-hidden="true" />
          ) : (
            <MicrophoneSlashIcon aria-hidden="true" />
          )}
        </Button>
        <Button
          variant="secondary"
          size="icon"
          aria-label={p.camOn ? t.camOn : t.camOffAction}
          aria-pressed={!p.camOn}
          disabled={!p.localStream?.getVideoTracks().length}
          onClick={p.onToggleCam}
        >
          {p.camOn ? (
            <VideoCameraIcon aria-hidden="true" />
          ) : (
            <VideoCameraSlashIcon aria-hidden="true" />
          )}
        </Button>
        {p.canShare && (
          <Button
            variant="secondary"
            size="icon"
            aria-label={p.sharing ? t.stopShare : t.share}
            aria-pressed={p.sharing}
            disabled={p.hungUp}
            onClick={p.onToggleShare}
          >
            <MonitorArrowUpIcon aria-hidden="true" />
          </Button>
        )}
        {p.hungUp ? (
          <Button
            variant="secondary"
            onClick={p.onCallAgain}
            className={cn(!p.compact && 'flex-1')}
          >
            <PhoneIcon aria-hidden="true" />
            {t.callAgain}
          </Button>
        ) : (
          <Button
            variant="danger"
            onClick={p.onHangup}
            aria-label={t.hangup}
            className={cn(!p.compact && 'flex-1')}
          >
            <PhoneDisconnectIcon aria-hidden="true" />
            <span className={cn(p.compact && 'sr-only')}>{t.hangup}</span>
          </Button>
        )}
      </div>
    </div>
  )
}
