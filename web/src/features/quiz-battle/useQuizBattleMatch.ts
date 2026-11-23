import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useReducer, useRef, useState } from 'react'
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

import { betterSample, clockSample, type ClockSample } from './clock'
import { matchReducer } from './matchState'
import { quizBattleKeys } from './queries'
import type {
  AnswerAck,
  MatchFinished,
  MatchStartedEvent,
  MatchStateDto,
  OpponentAnsweredEvent,
  OpponentJoinedEvent,
  PlayerReadyEvent,
  PresenceEvent,
  QuestionResult,
  QuestionStarted,
} from './types'

const HUB = 'quiz-battle'
const t = strings.quizBattle.match

/**
 * Kết nối `/hubs/quiz-battle` cho một trận (dùng `hubManager` chung: token qua query, tự nối lại).
 * `JoinMatch` khi hub kết nối và lại sau mỗi lần nối lại (kết nối mới chưa ở phòng nào) — server trả
 * ảnh chụp trạng thái nên vào lại giữa trận vẫn chơi tiếp. Mỗi mốc giờ server kèm thời điểm gửi/nhận
 * được dùng để ước lượng độ lệch đồng hồ (xem `clock.ts`).
 */
export function useQuizBattleMatch(matchId: string, myId: string) {
  const status = useHub(HUB)
  const reducer = useMemo(() => matchReducer(myId), [myId])
  const [view, dispatch] = useReducer(reducer, null)
  const [joinError, setJoinError] = useState<unknown>(null)
  const [joinRound, setJoinRound] = useState(0)
  const [clock, setClock] = useState<ClockSample | null>(null)
  const [readying, setReadying] = useState(false)
  const queryClient = useQueryClient()
  const viewRef = useRef(view)
  useEffect(() => {
    viewRef.current = view
  })

  const sample = useCallback((serverTime: string, sentAt: number) => {
    const s = clockSample(serverTime, sentAt, Date.now())
    setClock((c) => betterSample(c, s))
  }, [])

  // ---- Vào phòng (và vào lại sau khi nối lại / khi cần làm mới ảnh chụp) ----
  useEffect(() => {
    if (status !== 'connected') return
    let alive = true
    const sentAt = Date.now()
    hubManager
      .invoke<MatchStateDto>(HUB, 'JoinMatch', matchId)
      .then((state) => {
        if (!alive) return
        sample(state.serverTime, sentAt)
        dispatch({ type: 'joined', state })
        setJoinError(null)
      })
      .catch((error: unknown) => {
        if (alive) setJoinError(error)
      })
    return () => {
      alive = false
    }
  }, [status, matchId, joinRound, sample])

  const rejoin = useCallback(() => setJoinRound((n) => n + 1), [])
  useHubReconnected(HUB, rejoin)

  // ---- Sự kiện ----
  const mine = (e: { matchId: string }) => e.matchId === matchId
  const nameOf = (userId: string) =>
    viewRef.current?.players.find((p) => p.userId === userId)?.displayName ?? t.opponentFallback

  useHubEvent<[OpponentJoinedEvent]>(HUB, 'OpponentJoined', (e) => {
    if (!mine(e) || e.userId === myId) return
    dispatch({ type: 'opponentJoined', userId: e.userId, displayName: e.displayName })
    toast(format(t.waiting.opponentJoined, { name: e.displayName }), { id: 'qb-opponent' })
  })
  useHubEvent<[PresenceEvent]>(HUB, 'PlayerPresenceChanged', (e) => {
    if (!mine(e) || e.userId === myId) return
    const known = viewRef.current?.players.some((p) => p.userId === e.userId)
    // Người lạ (vừa vào phòng sau ảnh chụp của mình) ⇒ lấy lại ảnh chụp để có tên + trạng thái.
    if (!known) {
      rejoin()
      return
    }
    const before = viewRef.current?.players.find((p) => p.userId === e.userId)?.connected
    dispatch({ type: 'presence', userId: e.userId, connected: e.connected })
    const playing = viewRef.current?.status === 'InProgress'
    if (playing && before && !e.connected)
      toast.warning(format(t.opponentOffline, { name: nameOf(e.userId) }), { id: 'qb-presence' })
    else if (playing && before === false && e.connected)
      toast(format(t.opponentBack, { name: nameOf(e.userId) }), { id: 'qb-presence' })
  })
  useHubEvent<[PlayerReadyEvent]>(HUB, 'PlayerReady', (e) => {
    if (mine(e)) dispatch({ type: 'ready', userId: e.userId })
  })
  useHubEvent<[MatchStartedEvent]>(HUB, 'MatchStarted', (e) => {
    if (mine(e)) dispatch({ type: 'started', event: e })
  })
  useHubEvent<[QuestionStarted]>(HUB, 'QuestionStarted', (q) => {
    if (mine(q)) dispatch({ type: 'question', question: q })
  })
  useHubEvent<[OpponentAnsweredEvent]>(HUB, 'OpponentAnswered', (e) => {
    if (mine(e))
      dispatch({ type: 'opponentAnswered', userId: e.userId, questionIndex: e.questionIndex })
  })
  useHubEvent<[QuestionResult]>(HUB, 'QuestionResult', (r) => {
    if (mine(r)) dispatch({ type: 'result', result: r })
  })
  useHubEvent<[MatchFinished]>(HUB, 'MatchFinished', (f) => {
    if (!mine(f)) return
    dispatch({ type: 'finished', result: f })
    void queryClient.invalidateQueries({ queryKey: quizBattleKeys.all })
    void queryClient.invalidateQueries({ queryKey: ['gamification'] })
  })

  // ---- Thao tác ----
  const fail = useCallback(
    (error: unknown) => {
      const code = hubErrorCode(error)
      // Kết nối chưa/không còn ở phòng (vd. server vừa khởi động lại) ⇒ vào lại.
      if (code === 'quiz_battle.not_joined') rejoin()
      toast.error(getRealtimeErrorMessage(error), { id: `qb-${code ?? 'error'}` })
    },
    [rejoin],
  )

  const ready = useCallback(() => {
    setReadying(true)
    hubManager
      .invoke(HUB, 'Ready')
      .then(() => dispatch({ type: 'ready', userId: myId }))
      .catch((error: unknown) => {
        if (hubErrorCode(error) === 'quiz_battle.already_started') rejoin()
        else fail(error)
      })
      .finally(() => setReadying(false))
  }, [myId, fail, rejoin])

  const answer = useCallback(
    (choice: number) => {
      const v = viewRef.current
      if (!v || v.phase !== 'question' || v.answered || !v.question) return
      const index = v.question.index
      dispatch({ type: 'pick', choice, index })
      const sentAt = Date.now()
      hubManager
        .invoke<AnswerAck>(HUB, 'SubmitAnswer', index, choice)
        .then((ack) => sample(ack.receivedAt, sentAt))
        .catch((error: unknown) => {
          const code = hubErrorCode(error)
          // Đã nộp trước đó (vd. thiết bị khác) ⇒ giữ khoá; hết giờ ⇒ giữ khoá, chờ kết quả.
          if (code === 'quiz_battle.already_answered') return
          if (code !== 'quiz_battle.question_closed') dispatch({ type: 'pickFailed', index })
          fail(error)
        })
    },
    [fail, sample],
  )

  const leave = useCallback(async () => {
    if (!hubManager.isConnected(HUB)) return
    await hubManager.invoke(HUB, 'LeaveMatch').catch(() => {})
  }, [])

  const retry = useCallback(() => {
    if (status === 'connected') rejoin()
    else hubManager.retry(HUB)
  }, [status, rejoin])

  return {
    status,
    view,
    joinError,
    offsetMs: clock?.offsetMs ?? 0,
    readying,
    ready,
    answer,
    leave,
    retry,
  }
}
