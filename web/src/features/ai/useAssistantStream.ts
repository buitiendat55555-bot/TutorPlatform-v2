import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState } from 'react'

import { isApiError } from '@/api/problem'

import { streamAssistantMessage, type AiMode, type StreamCitation } from './api'
import { aiKeys, flattenAiMessages, type AiMessagePages } from './queries'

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
 * Sau Dừng/huỷ, server cần một nhịp để nhận ra kết nối đóng và lưu phần dở (Cancelled). Làm mới lịch
 * sử theo các mốc này cho tới khi thấy tin assistant của lượt vừa dừng (review T7).
 */
export const STOP_REFRESH_DELAYS_MS = [300, 700, 1500] as const
/** 409 `ai.generation_in_progress` ngay sau Dừng: server chưa kịp nhả khoá ⇒ thử lại một lần (C2). */
export const IN_PROGRESS_RETRY_MS = 500

const isGenerationInProgress = (error: unknown) =>
  isApiError(error) && error.status === 409 && error.code === 'ai.generation_in_progress'

/** Chờ `ms`, kết thúc sớm (không ném) khi `signal` bị huỷ. */
function wait(ms: number, signal?: AbortSignal) {
  return new Promise<void>((resolve) => {
    if (signal?.aborted) return resolve()
    const timer = setTimeout(done, ms)
    function done() {
      clearTimeout(timer)
      signal?.removeEventListener('abort', done)
      resolve()
    }
    signal?.addEventListener('abort', done, { once: true })
  })
}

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
  const mountedRef = useRef(true)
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
    async (conversationId: string) => {
      void queryClient.invalidateQueries({ queryKey: aiKeys.conversations() })
      void queryClient.invalidateQueries({ queryKey: aiKeys.status() })
      const queryKey = aiKeys.messages(conversationId)
      // Lần tải lịch sử ĐẦU TIÊN còn dở thì `invalidateQueries` dùng lại nó (chưa có dữ liệu để
      // thay) ⇒ cache giữ bản đọc trước khi có câu hỏi và coi là mới. Huỷ nó rồi mới tải lại.
      await queryClient.cancelQueries({ queryKey })
      await queryClient.invalidateQueries({ queryKey })
    },
    [queryClient],
  )

  /** Lượt bị dừng: làm mới trễ, lặp tới khi lịch sử có tin assistant đã lưu (hoặc hết mốc). */
  const refreshAfterStop = useCallback(
    async (conversationId: string, assistantMessageId: string | undefined) => {
      for (const delay of STOP_REFRESH_DELAYS_MS) {
        await wait(delay)
        if (!mountedRef.current) return
        await refresh(conversationId)
        if (!assistantMessageId) return
        const data = queryClient.getQueryData<AiMessagePages>(aiKeys.messages(conversationId))
        // Không còn ai xem hội thoại (không có cache) ⇒ đánh dấu cũ là đủ, lần mở sau tự tải.
        if (!data) return
        if (flattenAiMessages(data).some((m) => m.id === assistantMessageId)) return
      }
    },
    [queryClient, refresh],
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
      let assistantMessageId: string | undefined
      const consume = async () => {
        for await (const ev of streamAssistantMessage(
          input.conversationId,
          { content: input.content, mode: input.mode, documentIds: input.documentIds },
          controller.signal,
        )) {
          if (controller.signal.aborted) break
          switch (ev.type) {
            case 'meta':
              assistantMessageId = ev.assistantMessageId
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
      }
      try {
        try {
          await consume()
        } catch (error) {
          // 409 xảy ra trước khi mở luồng (chưa có sự kiện nào) nên thử lại an toàn.
          if (controller.signal.aborted || !isGenerationInProgress(error)) throw error
          await wait(IN_PROGRESS_RETRY_MS, controller.signal)
          if (!controller.signal.aborted) await consume()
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
      // Dừng/huỷ: không chờ chuỗi làm mới trễ (nút Gửi mở lại ngay).
      if (controller.signal.aborted) void refreshAfterStop(input.conversationId, assistantMessageId)
      else void refresh(input.conversationId)
    },
    [flushNow, queryClient, refresh, refreshAfterStop, scheduleFlush],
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
  useEffect(() => {
    mountedRef.current = true
    return () => {
      mountedRef.current = false
      controllerRef.current?.abort()
      if (frameRef.current !== null) cancelAnimationFrame(frameRef.current)
    }
  }, [])

  return { turn, send, stop, reset, active: isActivePhase(turn?.phase) }
}
