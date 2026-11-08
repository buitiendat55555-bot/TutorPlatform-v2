/** Khớp `Chat:TypingIntervalSeconds` của server: tối đa 1 sự kiện "đang gõ" mỗi 2 giây. */
export const TYPING_INTERVAL_MS = 2000
/** Ngừng gõ quá lâu ⇒ gửi "ngừng gõ". */
export const TYPING_IDLE_MS = 3000

/**
 * Throttle sự kiện gõ phím (hợp đồng §1 `Typing`): "đang gõ" tối đa 1 lần/2 giây; ngừng gõ 3 giây
 * hoặc gửi tin/rời ô nhập ⇒ "ngừng gõ" ngay (server luôn cho qua "ngừng gõ" sau "đang gõ").
 */
export function createTypingNotifier(send: (isTyping: boolean) => void) {
  let lastSentAt = -Infinity
  let typing = false
  let idleTimer: ReturnType<typeof setTimeout> | null = null

  function stop() {
    if (idleTimer) clearTimeout(idleTimer)
    idleTimer = null
    if (!typing) return
    typing = false
    lastSentAt = -Infinity
    send(false)
  }

  return {
    /** Gọi mỗi lần nội dung ô nhập đổi. */
    input() {
      const now = Date.now()
      if (!typing || now - lastSentAt >= TYPING_INTERVAL_MS) {
        typing = true
        lastSentAt = now
        send(true)
      }
      if (idleTimer) clearTimeout(idleTimer)
      idleTimer = setTimeout(stop, TYPING_IDLE_MS)
    },
    stop,
    dispose() {
      if (idleTimer) clearTimeout(idleTimer)
      idleTimer = null
    },
  }
}
