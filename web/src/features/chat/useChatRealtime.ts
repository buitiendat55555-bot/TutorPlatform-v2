import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState } from 'react'

import { useHub, useHubEvent, useHubReconnected, type HubStatus } from '@/lib/realtime'

import { applyMessageToList, chatKeys, insertMessage, type Message } from './queries'

type TypingEvent = { conversationId: string; userId: string; isTyping: boolean }
type ReadEvent = { conversationId: string; userId: string; lastReadAt: string | null }

/** Ẩn "đang nhập…" nếu không nhận thêm sự kiện trong khoảng này (đối phương rớt mạng giữa chừng). */
export const TYPING_TIMEOUT_MS = 6000

export interface ChatRealtime {
  status: HubStatus
  /** Hội thoại → đối phương đang gõ. */
  typing: Record<string, boolean>
  /** Hội thoại → mốc đối phương đã đọc (từ `ConversationRead`). */
  peerReadAt: Record<string, string>
  /** Ghi nhận tin vừa gửi/nhận vào cache (dùng chung cho kết quả gửi qua REST/hub). */
  receive: (message: Message) => void
}

/**
 * Hub chat chỉ mở khi đang ở màn tin nhắn (W9) — để backend vẫn tạo thông báo `NewMessage` khi
 * người dùng không xem chat. Sự kiện ⇒ cập nhật cache Query; nối lại ⇒ làm mới để lấp khoảng hở.
 */
export function useChatRealtime(myId: string, openConversationId: string | null): ChatRealtime {
  const queryClient = useQueryClient()
  const status = useHub('chat')
  const [typing, setTyping] = useState<Record<string, boolean>>({})
  const [peerReadAt, setPeerReadAt] = useState<Record<string, string>>({})
  const typingTimers = useRef(new Map<string, ReturnType<typeof setTimeout>>())

  const receive = useCallback(
    (message: Message) => {
      insertMessage(queryClient, message)
      const known = applyMessageToList(queryClient, message, { myId, openConversationId })
      if (!known) void queryClient.invalidateQueries({ queryKey: chatKeys.list() })
    },
    [myId, openConversationId, queryClient],
  )

  useHubEvent<[Message]>('chat', 'MessageReceived', (message) => {
    receive(message)
    // Tin đến nghĩa là đối phương đã gửi xong ⇒ tắt "đang nhập…".
    if (message.senderId !== myId) setTyping((t) => ({ ...t, [message.conversationId]: false }))
  })

  useHubEvent<[TypingEvent]>('chat', 'TypingChanged', (e) => {
    if (e.userId === myId) return
    const timers = typingTimers.current
    const prev = timers.get(e.conversationId)
    if (prev) clearTimeout(prev)
    setTyping((t) => ({ ...t, [e.conversationId]: e.isTyping }))
    if (e.isTyping) {
      timers.set(
        e.conversationId,
        setTimeout(
          () => setTyping((t) => ({ ...t, [e.conversationId]: false })),
          TYPING_TIMEOUT_MS,
        ),
      )
    }
  })

  useHubEvent<[ReadEvent]>('chat', 'ConversationRead', (e) => {
    if (e.userId === myId || !e.lastReadAt) return
    const at = e.lastReadAt
    setPeerReadAt((r) =>
      r[e.conversationId] && Date.parse(r[e.conversationId]!) >= Date.parse(at)
        ? r
        : { ...r, [e.conversationId]: at },
    )
  })

  useHubReconnected('chat', () => {
    void queryClient.invalidateQueries({ queryKey: chatKeys.all })
  })

  useEffect(() => {
    const timers = typingTimers.current
    return () => timers.forEach((t) => clearTimeout(t))
  }, [])

  return { status, typing, peerReadAt, receive }
}
