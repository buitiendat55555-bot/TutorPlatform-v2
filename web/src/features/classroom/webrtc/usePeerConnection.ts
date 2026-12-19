import { useCallback, useEffect, useRef, useState } from 'react'

import { hubManager } from '@/lib/realtime'

import { PeerSession, type OutgoingSignal, type PeerState, type SignalType } from './peerSession'

/** Mất kết nối P2P quá lâu ⇒ gợi ý link phòng dự phòng (W10). */
export const VIDEO_LOST_AFTER_MS = 20_000

interface UsePeerConnectionOptions {
  sessionId: string
  /** Đã vào phòng và đối phương đang trong phòng. */
  active: boolean
  /** Học viên `polite`, gia sư `impolite` (W10). */
  polite: boolean
  iceServers: RTCIceServer[]
  localStream: MediaStream | null
  /** Đổi giá trị ⇒ dựng lại phiên (đối phương chuyển thiết bị giữ video). */
  epoch?: number
  createConnection?: (config: RTCConfiguration) => RTCPeerConnection
}

export function usePeerConnection({
  sessionId,
  active,
  polite,
  iceServers,
  localStream,
  epoch = 0,
  createConnection,
}: UsePeerConnectionOptions) {
  const session = useRef<PeerSession | null>(null)
  const [remoteStream, setRemoteStream] = useState<MediaStream | null>(null)
  const [state, setState] = useState<PeerState>('idle')
  const [hungUp, setHungUp] = useState(false)
  const [videoLost, setVideoLost] = useState(false)
  // Video của mình chuyển sang thiết bị khác (server gửi hangup lý do "displaced").
  const [displaced, setDisplaced] = useState(false)
  const config = useRef({ sessionId, polite, iceServers, localStream, createConnection })
  useEffect(() => {
    config.current = { sessionId, polite, iceServers, localStream, createConnection }
  })

  const ensure = useCallback(() => {
    if (session.current && !session.current.isClosed) return session.current
    const c = config.current
    // Trình duyệt không hỗ trợ WebRTC ⇒ chỉ dùng bảng trắng.
    if (!c.createConnection && typeof RTCPeerConnection === 'undefined') return null
    const send = (signal: OutgoingSignal) => {
      hubManager.invoke('classroom', 'SendSignal', c.sessionId, signal).catch(() => {
        // Đối phương vừa rời/hub đang nối lại: vòng đàm phán sau gửi lại.
      })
    }
    const s = new PeerSession({
      polite: c.polite,
      iceServers: c.iceServers,
      send,
      onRemoteStream: setRemoteStream,
      onState: setState,
      createConnection: c.createConnection,
    })
    s.attachLocal(c.localStream)
    session.current = s
    return s
  }, [])

  // Có đối phương ⇒ lập kết nối; đối phương rời ⇒ đóng (không gửi hangup).
  useEffect(() => {
    if (!active || hungUp) return
    ensure()
    return () => {
      session.current?.hangup(false)
      session.current = null
    }
  }, [active, hungUp, ensure, epoch])

  // Rời phòng/unmount: đóng mọi phiên còn lại — kể cả phiên tạo từ offer đến khi hiệu ứng trên
  // không chạy (đối phương gọi lại sau khi gác máy).
  useEffect(
    () => () => {
      session.current?.hangup(false)
      session.current = null
    },
    [],
  )

  // Mất kết nối video kéo dài ⇒ báo để hiện link dự phòng.
  useEffect(() => {
    if (state !== 'disconnected' && state !== 'failed') return
    const timer = setTimeout(() => setVideoLost(true), VIDEO_LOST_AFTER_MS)
    return () => {
      clearTimeout(timer)
      setVideoLost(false)
    }
  }, [state])

  const handleSignal = useCallback(
    async (type: SignalType, payload: unknown) => {
      if (type === 'hangup') {
        if ((payload as { reason?: unknown } | null)?.reason === 'displaced') setDisplaced(true)
        session.current?.hangup(false)
        session.current = null
        return
      }
      const live = session.current && !session.current.isClosed ? session.current : null
      // Chỉ offer mới mở phiên: ICE/answer tới muộn sau khi gác máy/đối phương rời bị bỏ qua
      // (không dựng lại một phiên "ma" gửi offer cho người đã rời).
      if (!live && type !== 'offer') return
      // Đối phương gọi lại sau khi mình/họ đã gác máy ⇒ nhận cuộc gọi mới.
      if (type === 'offer') {
        setHungUp(false)
        setDisplaced(false)
      }
      try {
        await (live ?? ensure())?.handleSignal(type, payload)
      } catch {
        // Ứng viên ICE lỗi (đã bỏ qua offer) — không ảnh hưởng phiên.
      }
    },
    [ensure],
  )

  const hangup = useCallback(() => {
    session.current?.hangup(true)
    session.current = null
    setHungUp(true)
  }, [])

  const callAgain = useCallback(() => setHungUp(false), [])

  /** Ném lỗi nếu trình duyệt không thay được track (bên gọi hiện toast). */
  const replaceVideoTrack = useCallback(async (track: MediaStreamTrack | null) => {
    const live = session.current && !session.current.isClosed ? session.current : null
    await live?.replaceVideoTrack(track)
  }, [])

  return {
    remoteStream,
    state,
    hungUp,
    videoLost,
    displaced,
    handleSignal,
    hangup,
    callAgain,
    replaceVideoTrack,
  }
}
