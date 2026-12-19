import { useCallback, useState } from 'react'
import { toast } from 'sonner'

import { getRealtimeErrorMessage, hubManager, useHubEvent } from '@/lib/realtime'

import {
  raisedHands,
  type ReactionEvent,
  type ReactionKind,
  type ReceivedReaction,
  WINDOW_MS,
} from './classToolsLogic'

/** Cảm xúc nhận được trong phòng (giữ 5 phút) + hạ tay hộ học viên. */
export function useClassReactions(sessionId: string, myId: string) {
  const [reactions, setReactions] = useState<ReceivedReaction[]>([])
  useHubEvent<[ReactionEvent]>('classroom', 'ReactionReceived', (e) => {
    if (e.sessionId !== sessionId || e.fromUserId === myId) return
    const now = Date.now()
    setReactions((list) => [
      ...list.filter((r) => now - r.at <= WINDOW_MS),
      { kind: e.kind, fromUserId: e.fromUserId, at: now },
    ])
  })
  const lowerHands = useCallback(async () => {
    try {
      await hubManager.invoke('classroom', 'SendReaction', sessionId, 'lower_hand')
      const now = Date.now()
      setReactions((list) => [
        ...list,
        ...raisedHands(list).map((id) => ({
          kind: 'lower_hand' as ReactionKind,
          fromUserId: id,
          at: now,
        })),
      ])
    } catch (error) {
      toast.error(getRealtimeErrorMessage(error))
    }
  }, [sessionId])
  return { reactions, lowerHands }
}
