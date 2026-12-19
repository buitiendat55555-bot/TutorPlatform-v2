import { useCallback, useEffect, useRef, useState } from 'react'
import { toast } from 'sonner'

import { format, strings } from '@/lib/i18n/vi'
import { getRealtimeErrorMessage, hubErrorCode } from '@/lib/realtime/errors'
import type { HubConnectionLike } from '@/lib/realtime/types'

import { createGuestHub } from './api'
import { applyScores, clockOffset, mergeSnapshot, withMyAnswer } from './quizPhase'
import type {
  GuestReactionKind,
  GuestRoom,
  LiveQuiz,
  LiveQuizAnswerResult,
  LiveQuizEnded,
  LiveQuizScores,
  Poll,
  PollState,
  Qna,
  QnaState,
} from './types'

export type GuestStatus = 'connecting' | 'connected' | 'reconnecting' | 'ended' | 'expired'

const t = strings.guest

/**
 * Kết nối hub khách (`/hubs/classroom-guest?guest=<token>`): nhận kiểm tra nhanh + bảng xếp hạng
 * trực tiếp, gửi cảm xúc và câu trả lời. Token sai/hết hạn ⇒ server cắt kết nối ⇒ `expired`;
 * gia sư thu hồi lời mời ⇒ `ended`.
 */
export function useGuestRoom(joined: { token: string }) {
  const [status, setStatus] = useState<GuestStatus>('connecting')
  const [room, setRoom] = useState<GuestRoom | null>(null)
  const [quiz, setQuiz] = useState<LiveQuiz | null>(null)
  const [offsetMs, setOffsetMs] = useState(0)
  const [qna, setQna] = useState<Qna | null>(null)
  const [liked, setLiked] = useState<ReadonlySet<string>>(new Set())
  const [poll, setPoll] = useState<Poll | null>(null)
  const [myVote, setMyVote] = useState<number | null>(null)
  const hubRef = useRef<HubConnectionLike | null>(null)
  const finalRef = useRef(false)

  const takeSnapshot = useCallback((next: LiveQuiz | null) => {
    if (!next) return
    setOffsetMs(clockOffset(next.serverNow, Date.now()))
    setQuiz((current) => mergeSnapshot(current, next))
  }, [])

  useEffect(() => {
    const hub = createGuestHub(joined.token)
    hubRef.current = hub
    finalRef.current = false
    let disposed = false
    const finish = (next: GuestStatus) => {
      finalRef.current = true
      setStatus(next)
    }

    hub.on('GuestLiveQuizStarted', ((next: LiveQuiz) => takeSnapshot(next)) as never)
    hub.on('GuestLiveQuizScoresChanged', ((scores: LiveQuizScores) =>
      setQuiz((q) => (q ? applyScores(q, scores) : q))) as never)
    hub.on('GuestLiveQuizEnded', ((ended: LiveQuizEnded) =>
      setQuiz((q) =>
        q && q.quizId === ended.quizId ? { ...q, stopped: true, endsAt: ended.endedAt } : q,
      )) as never)
    hub.on('GuestQnaChanged', ((next: Qna) => setQna(next)) as never)
    hub.on('GuestPollChanged', ((next: Poll) => {
      // Bình chọn mới ⇒ bỏ lựa chọn cũ (thuộc bình chọn trước).
      setPoll((current) => {
        if (current?.pollId !== next.pollId) setMyVote(null)
        return next
      })
    }) as never)
    hub.on('GuestSessionEnded', (() => {
      finish('ended')
      void hub.stop()
    }) as never)
    hub.onreconnecting(() => {
      if (!finalRef.current) setStatus('reconnecting')
    })
    hub.onreconnected(() => {
      void hub
        .invoke<GuestRoom>('Join')
        .then((r) => {
          setRoom(r)
          applyQnaState(r.qna)
          applyPollState(r.poll)
          takeSnapshot(r.liveQuiz)
          setStatus('connected')
        })
        .catch(() => finish('expired'))
    })
    hub.onclose(() => {
      if (!disposed && !finalRef.current) finish('expired')
    })

    void (async () => {
      try {
        await hub.start()
        const r = await hub.invoke<GuestRoom>('Join')
        if (disposed) return
        setRoom(r)
        applyQnaState(r.qna)
        applyPollState(r.poll)
        takeSnapshot(r.liveQuiz)
        setStatus('connected')
      } catch {
        if (!disposed) finish('expired')
      }
    })()

    function applyQnaState(state: QnaState | null | undefined) {
      if (!state) return
      setQna(state.qna)
      setLiked(new Set(state.liked))
    }

    function applyPollState(state: PollState | null | undefined) {
      if (!state) return
      setPoll(state.poll)
      setMyVote(state.myVote)
    }

    return () => {
      disposed = true
      hubRef.current = null
      void hub.stop()
    }
  }, [joined.token, takeSnapshot])

  /** Lấy lại ảnh chụp (đáp án câu vừa đóng, bảng xếp hạng cuối). */
  const refresh = useCallback(async () => {
    const hub = hubRef.current
    if (!hub) return
    try {
      takeSnapshot(await hub.invoke<LiveQuiz | null>('GetLiveQuiz'))
    } catch {
      // Lần sau thử lại; không làm phiền người dùng.
    }
  }, [takeSnapshot])

  const answer = useCallback(
    async (index: number, choice: number) => {
      const hub = hubRef.current
      if (!hub || !quiz) return
      try {
        const result = await hub.invoke<LiveQuizAnswerResult>(
          'AnswerLiveQuiz',
          quiz.quizId,
          index,
          choice,
        )
        setQuiz((q) =>
          q
            ? withMyAnswer(q, {
                questionIndex: result.questionIndex,
                choice: result.choice,
                correct: result.correct,
                points: result.points,
              })
            : q,
        )
      } catch (error) {
        if (hubErrorCode(error) === 'classroom.guest_unauthorized') {
          finalRef.current = true
          setStatus('expired')
          return
        }
        toast.error(getRealtimeErrorMessage(error), { id: 'guest-answer' })
      }
    },
    [quiz],
  )

  const react = useCallback(async (kind: GuestReactionKind) => {
    const hub = hubRef.current
    if (!hub) return
    try {
      await hub.invoke('SendReaction', kind)
      const label = kind === 'understood' ? t.reactions.understood : t.reactions.slowDown
      toast.success(format(t.reactions.sent, { kind: label }), { id: 'guest-reaction' })
    } catch (error) {
      toast.error(getRealtimeErrorMessage(error), { id: 'guest-reaction' })
    }
  }, [])

  /** Gửi câu hỏi ẩn danh; trả `true` nếu gửi được (để xoá ô nhập). */
  const ask = useCallback(async (text: string) => {
    const hub = hubRef.current
    if (!hub) return false
    try {
      setQna(await hub.invoke<Qna>('AskQuestion', text))
      toast.success(t.qna.sent, { id: 'guest-qna' })
      return true
    } catch (error) {
      toast.error(getRealtimeErrorMessage(error), { id: 'guest-qna' })
      return false
    }
  }, [])

  const like = useCallback(async (questionId: string, value: boolean) => {
    const hub = hubRef.current
    if (!hub) return
    try {
      const state = await hub.invoke<QnaState>('LikeQuestion', questionId, value)
      setQna(state.qna)
      setLiked(new Set(state.liked))
    } catch (error) {
      toast.error(getRealtimeErrorMessage(error), { id: 'guest-qna' })
    }
  }, [])

  /** Chọn một lựa chọn (đổi được khi bình chọn còn mở). */
  const vote = useCallback(
    async (index: number) => {
      const hub = hubRef.current
      if (!hub || !poll) return
      try {
        const state = await hub.invoke<PollState>('VotePoll', poll.pollId, index)
        setPoll(state.poll)
        setMyVote(state.myVote)
      } catch (error) {
        toast.error(getRealtimeErrorMessage(error), { id: 'guest-poll' })
      }
    },
    [poll],
  )

  return {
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
  }
}
