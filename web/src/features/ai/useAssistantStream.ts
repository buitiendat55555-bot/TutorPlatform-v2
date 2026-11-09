import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState } from 'react'

import { isApiError } from '@/api/problem'

import { streamAssistantMessage, type AiMode, type StreamCitation } from './api'
import { aiKeys } from './queries'

export type LivePhase =
  | 'idle'
  /** Đã gửi, chưa có token nào. */
  | 'waiting'
  | 'streaming'
  | 'done'
  /** Người dùng bấm Dừng. */
  | 'stopped'
  /** Sự kiện `error` giữa luồng (hoặc luồng đứt). */
  | 'error'
  | 'moderated'

/** Câu hỏi đang/vừa trả lời trực tiếp (chưa thay bằng bản lưu). */
export interface LiveTurn {
  conversationId: string
  question: string
  mode: AiMode
  documentIds?: string[]
  phase: LivePhase
  text: string
  citations: StreamCitation[]
  citationsUsed: number[]
  grounded: boolean
  errorCode?: string
  userMessageId?: string
  assistantMessageId?: string
  startedAt: number
}

export interface SendInput {
  conversationId: string
  content: string
  mode: AiMode
  documentIds?: string[]
}

const ACTIVE: LivePhase[] = ['waiting', 'streaming']
export const isActivePhase = (p: LivePhase | undefined) => !!p && ACTIVE.includes(p)

/**
 * Luồng trả lời của trợ giảng (phase-7 A4/A5): `AbortController` để Dừng, `delta` gộp theo
 * `requestAnimationFrame` (một lần vẽ mỗi khung hình, không giật khi token về dày). Lỗi trước khi
 * mở luồng (ProblemDetails) ⇒ `onRejected` — câu hỏi không được lưu nên không có khối trực tiếp.
 */
export function useAssistantStream(options: { onRejected?: (error: unknown) => void } = {}) {
  const queryClient = useQueryClient()
  const [turn, setTurn] = useState<LiveTurn | null>(null)
  const controllerRef = useRef<AbortController | null>(null)
  const pendingRef = useRef('')
  const frameRef = useRef<number | null>(null)
  const onRejectedRef = useRef(options.onRejected)
  useEffect(() => {
    onRejectedRef.current = options.onRejected
  })

  const flush = useCallback(() => {
    frameRef.current = null
    const chunk = pendingRef.current
    if (!chunk) return
    pendingRef.current = ''
    setTurn((t) => (t ? { ...t, text: t.text + chunk, phase: 'streaming' } : t))
  }, [])

  const scheduleFlush = useCallback(() => {
    if (frameRef.current !== null) return
    frameRef.current = requestAnimationFrame(flush)
  }, [flush])

  const flushNow = useCallback(() => {
    if (frameRef.current !== null) cancelAnimationFrame(frameRef.current)
    flush()
  }, [flush])

  const refresh = useCallback(
    (conversationId: string) => {
      void queryClient.invalidateQueries({ queryKey: aiKeys.messages(conversationId) })
      void queryClient.invalidateQueries({ queryKey: aiKeys.conversations() })
      void queryClient.invalidateQueries({ queryKey: aiKeys.status() })
    },
    [queryClient],
  )

  const send = useCallback(
    async (input: SendInput) => {
      controllerRef.current?.abort()
      const controller = new AbortController()
      controllerRef.current = controller
      pendingRef.current = ''
      setTurn({
        conversationId: input.conversationId,
        question: input.content,
        mode: input.mode,
        documentIds: input.documentIds,
        phase: 'waiting',
        text: '',
        citations: [],
        citationsUsed: [],
        grounded: false,
        startedAt: Date.now(),
      })
      let finished = false
      try {
        for await (const ev of streamAssistantMessage(
          input.conversationId,
          { content: input.content, mode: input.mode, documentIds: input.documentIds },
          controller.signal,
        )) {
          if (controller.signal.aborted) break
          switch (ev.type) {
            case 'meta':
              setTurn(
                (t) =>
                  t && {
                    ...t,
                    mode: ev.mode,
                    grounded: ev.grounded,
                    userMessageId: ev.userMessageId,
                    assistantMessageId: ev.assistantMessageId,
                  },
              )
              break
            case 'citations':
              setTurn((t) => t && { ...t, citations: ev.items })
              break
            case 'delta':
              pendingRef.current += ev.text
              scheduleFlush()
              break
            case 'done':
              flushNow()
              finished = true
              setTurn((t) => t && { ...t, phase: 'done', citationsUsed: ev.citationsUsed })
              break
            case 'error':
              flushNow()
              finished = true
              setTurn((t) => t && { ...t, phase: 'error', errorCode: ev.code })
              break
            case 'moderated':
              pendingRef.current = ''
              finished = true
              setTurn((t) => t && { ...t, phase: 'moderated', text: ev.replacement })
              break
          }
        }
        if (!finished && !controller.signal.aborted) {
          // Luồng đóng mà không có sự kiện kết thúc ⇒ coi như mất kết nối giữa chừng.
          flushNow()
          setTurn((t) => t && { ...t, phase: 'error', errorCode: 'ai.unavailable' })
        }
      } catch (error) {
        if (controller.signal.aborted) {
          // Dừng chủ động: phase đã đặt trong `stop`.
        } else if (isApiError(error) && !error.isNetworkError) {
          setTurn(null)
          onRejectedRef.current?.(error)
          if (error.status === 503 || error.status === 429)
            void queryClient.invalidateQueries({ queryKey: aiKeys.status() })
          return
        } else {
          flushNow()
          setTurn((t) => t && { ...t, phase: 'error', errorCode: 'ai.unavailable' })
        }
      } finally {
        if (controllerRef.current === controller) controllerRef.current = null
      }
      refresh(input.conversationId)
    },
    [flushNow, queryClient, refresh, scheduleFlush],
  )

  const stop = useCallback(() => {
    const controller = controllerRef.current
    if (!controller) return
    controller.abort()
    controllerRef.current = null
    flushNow()
    setTurn((t) => t && { ...t, phase: 'stopped' })
  }, [flushNow])

  const reset = useCallback(() => {
    controllerRef.current?.abort()
    controllerRef.current = null
    pendingRef.current = ''
    setTurn(null)
  }, [])

  // Rời trang ⇒ huỷ request (server lưu phần dở với trạng thái Cancelled).
  useEffect(
    () => () => {
      controllerRef.current?.abort()
      if (frameRef.current !== null) cancelAnimationFrame(frameRef.current)
    },
    [],
  )

  return { turn, send, stop, reset, active: isActivePhase(turn?.phase) }
}
