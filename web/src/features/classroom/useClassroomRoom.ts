import { useCallback, useEffect, useReducer, useRef, useState } from 'react'
import { toast } from 'sonner'

import { format, strings } from '@/lib/i18n/vi'
import {
  getRealtimeErrorMessage,
  hubErrorCode,
  hubManager,
  useHub,
  useHubEvent,
  useHubReconnected,
} from '@/lib/realtime'

import type {
  ClassroomJoined,
  PeerEvent,
  SignalEvent,
  SnapshotDto,
  StrokeDrawnEvent,
  StrokeUndoneEvent,
} from './types'
import { type BreakTimerDto, isStale, receiveTimer, type TimerState } from './tools/classToolsLogic'
import { boardReducer } from './whiteboard/boardState'
import { createRateLimitedQueue } from './whiteboard/strokeBatcher'
import type { Stroke } from './whiteboard/tools'

/** Lỗi nghĩa là buổi học không còn vào được ⇒ màn "Buổi học đã kết thúc". */
const ENDED_CODES = new Set(['classroom.session_unavailable', 'classroom.outside_window'])

type Outgoing = { kind: 'draw'; stroke: Stroke } | { kind: 'undo'; strokeId: string }

export interface RoomOptions {
  sessionId: string
  myId: string
  onSignal: (e: SignalEvent) => void
}

/**
 * Kết nối `/hubs/classroom` cho một buổi: `JoinSession` khi hub kết nối (và lại sau mỗi lần nối lại —
 * kết nối mới chưa ở phòng nào), giữ danh sách nét (bỏ trùng theo id), người trong phòng, chuyển
 * tín hiệu WebRTC. Nét/undo đi qua hàng đợi ≤ 50 sự kiện/giây (server giới hạn 60).
 */
export function useClassroomRoom({ sessionId, myId, onSignal }: RoomOptions) {
  const status = useHub('classroom')
  const [strokes, dispatch] = useReducer(boardReducer, [])
  const [joined, setJoined] = useState(false)
  const [joinError, setJoinError] = useState<unknown>(null)
  const [ended, setEnded] = useState<string | null>(null)
  const [peer, setPeer] = useState<{ userId: string; fullName: string } | null>(null)
  // Tăng mỗi lần nhận PeerJoined: đối phương có thể "vào lại" khi đổi thiết bị giữ video mà vẫn đang trong phòng.
  const [peerEpoch, setPeerEpoch] = useState(0)
  // Đồng hồ giải lao của lớp (JoinSession + BreakTimerChanged).
  const [breakTimer, setBreakTimer] = useState<TimerState | null>(null)
  const [joinRound, setJoinRound] = useState(0)
  const [saving, setSaving] = useState(false)
  const signalRef = useRef(onSignal)
  useEffect(() => {
    signalRef.current = onSignal
  })

  const fail = useCallback((error: unknown) => {
    const code = hubErrorCode(error)
    if (code && ENDED_CODES.has(code)) {
      setEnded(code)
      return
    }
    toast.error(getRealtimeErrorMessage(error), { id: `classroom-${code ?? 'error'}` })
  }, [])

  // ---- Vào phòng ----
  useEffect(() => {
    if (status !== 'connected') return
    let alive = true
    hubManager
      .invoke<ClassroomJoined>('classroom', 'JoinSession', sessionId)
      .then((res) => {
        if (!alive) return
        dispatch({ type: 'reset', strokes: res.strokes })
        setPeer(res.participants.find((p) => p.userId !== myId) ?? null)
        if (res.breakTimer) setBreakTimer(receiveTimer(res.breakTimer, Date.now()))
        setJoined(true)
        setJoinError(null)
      })
      .catch((error: unknown) => {
        if (!alive) return
        const code = hubErrorCode(error)
        if (code && ENDED_CODES.has(code)) setEnded(code)
        else setJoinError(error)
      })
    return () => {
      alive = false
    }
  }, [status, sessionId, myId, joinRound])

  useHubReconnected('classroom', () => {
    setJoined(false)
    setJoinRound((n) => n + 1)
  })

  // ---- Sự kiện ----
  const mine = (e: { sessionId: string }) => e.sessionId === sessionId
  useHubEvent<[PeerEvent]>('classroom', 'PeerJoined', (e) => {
    if (!mine(e) || e.userId === myId) return
    setPeer({ userId: e.userId, fullName: e.fullName ?? '' })
    setPeerEpoch((n) => n + 1)
    toast(format(strings.classroom.status.peerJoined, { name: e.fullName ?? '' }), {
      id: 'classroom-peer',
    })
  })
  useHubEvent<[PeerEvent]>('classroom', 'PeerLeft', (e) => {
    if (!mine(e) || e.userId === myId) return
    setPeer((p) => {
      if (p)
        toast(format(strings.classroom.status.peerLeft, { name: p.fullName }), {
          id: 'classroom-peer',
        })
      return null
    })
  })
  useHubEvent<[StrokeDrawnEvent]>('classroom', 'StrokeDrawn', (e) => {
    if (mine(e)) dispatch({ type: 'add', stroke: e.stroke })
  })
  useHubEvent<[StrokeUndoneEvent]>('classroom', 'StrokeUndone', (e) => {
    if (mine(e)) dispatch({ type: 'remove', ids: [e.strokeId] })
  })
  useHubEvent<[PeerEvent]>('classroom', 'BoardCleared', (e) => {
    if (!mine(e)) return
    dispatch({ type: 'clear' })
    toast(format(strings.classroom.board.cleared, { name: peer?.fullName ?? '' }), {
      id: 'classroom-cleared',
    })
  })
  useHubEvent<[BreakTimerDto]>('classroom', 'BreakTimerChanged', (e) => {
    if (!mine(e)) return
    setBreakTimer((current) => (isStale(current, e) ? current : receiveTimer(e, Date.now())))
  })
  useHubEvent<[SignalEvent]>('classroom', 'SignalReceived', (e) => {
    if (mine(e) && e.fromUserId !== myId) signalRef.current(e)
  })

  // ---- Gửi nét/undo qua hàng đợi giới hạn tốc độ ----
  const queue = useRef<ReturnType<typeof createRateLimitedQueue<Outgoing>> | null>(null)
  useEffect(() => {
    const q = createRateLimitedQueue<Outgoing>((item) => {
      const call =
        item.kind === 'draw'
          ? hubManager.invoke('classroom', 'DrawStroke', sessionId, item.stroke)
          : hubManager.invoke('classroom', 'UndoStroke', sessionId, item.strokeId)
      call.catch((error: unknown) => {
        // Nét không lưu được (bảng đầy, quá nhanh…) ⇒ gỡ khỏi bảng cục bộ để hai bên khớp nhau.
        if (item.kind === 'draw') dispatch({ type: 'remove', ids: [item.stroke.id] })
        fail(error)
      })
    })
    queue.current = q
    return () => q.dispose()
  }, [sessionId, fail])

  const draw = useCallback((stroke: Stroke) => {
    dispatch({ type: 'add', stroke })
    queue.current?.push({ kind: 'draw', stroke })
  }, [])

  const undo = useCallback((ids: string[]) => {
    dispatch({ type: 'remove', ids })
    for (const strokeId of ids) queue.current?.push({ kind: 'undo', strokeId })
  }, [])

  const clear = useCallback(() => {
    hubManager
      .invoke('classroom', 'ClearBoard', sessionId)
      .then(() => dispatch({ type: 'clear' }))
      .catch(fail)
  }, [sessionId, fail])

  const save = useCallback(() => {
    setSaving(true)
    hubManager
      .invoke<SnapshotDto>('classroom', 'SaveSnapshot', sessionId)
      .then((s) =>
        toast.success(format(strings.classroom.board.saved, { count: Number(s.strokeCount) })),
      )
      .catch(fail)
      .finally(() => setSaving(false))
  }, [sessionId, fail])

  const leave = useCallback(async () => {
    if (!hubManager.isConnected('classroom')) return
    await hubManager.invoke('classroom', 'LeaveSession', sessionId).catch(() => {})
  }, [sessionId])

  return {
    status,
    joined,
    joinError,
    ended,
    peer,
    peerEpoch,
    breakTimer,
    strokes,
    saving,
    draw,
    undo,
    clear,
    save,
    leave,
  }
}
