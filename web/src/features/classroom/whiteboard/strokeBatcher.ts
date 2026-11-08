/**
 * Server giới hạn vẽ/undo ≤ 60 sự kiện/giây mỗi người (`Classroom:DrawEventsPerSecond`). Client tự
 * giữ dưới ngưỡng (50) bằng hàng đợi cửa sổ trượt 1 giây — sự kiện thừa được hoãn, không bỏ.
 */
export const CLIENT_DRAW_EVENTS_PER_SECOND = 50

export interface RateLimitedQueue<T> {
  push(item: T): void
  /** Số mục còn chờ gửi. */
  readonly size: number
  dispose(): void
}

export function createRateLimitedQueue<T>(
  send: (item: T) => void,
  maxPerSecond = CLIENT_DRAW_EVENTS_PER_SECOND,
  now: () => number = () => Date.now(),
): RateLimitedQueue<T> {
  const queue: T[] = []
  const sentAt: number[] = []
  let timer: ReturnType<typeof setTimeout> | null = null

  function drain() {
    timer = null
    const t = now()
    while (sentAt.length > 0 && t - sentAt[0]! >= 1000) sentAt.shift()
    while (queue.length > 0 && sentAt.length < maxPerSecond) {
      sentAt.push(t)
      send(queue.shift()!)
    }
    if (queue.length > 0) timer = setTimeout(drain, Math.max(1, 1000 - (t - sentAt[0]!)))
  }

  return {
    push(item) {
      queue.push(item)
      if (!timer) drain()
    },
    get size() {
      return queue.length
    },
    dispose() {
      if (timer) clearTimeout(timer)
      timer = null
      queue.length = 0
    },
  }
}

/**
 * Gộp điểm con trỏ theo `requestAnimationFrame` (≤ 1 lần vẽ/khung hình ~60/giây) thay vì vẽ mỗi
 * sự kiện `pointermove` (chuột 1000 Hz bắn hàng trăm sự kiện/giây).
 */
export function createPointBatcher(
  onFrame: (points: [number, number][]) => void,
  raf: (cb: () => void) => number = (cb) => requestAnimationFrame(cb),
  caf: (id: number) => void = (id) => cancelAnimationFrame(id),
) {
  let pending: [number, number][] = []
  let frame: number | null = null

  function flush() {
    frame = null
    if (pending.length === 0) return
    const batch = pending
    pending = []
    onFrame(batch)
  }

  return {
    add(point: [number, number]) {
      pending.push(point)
      if (frame === null) frame = raf(flush)
    },
    /** Đẩy ngay phần còn lại (khi nhấc bút). */
    flush() {
      if (frame !== null) caf(frame)
      flush()
    },
    dispose() {
      if (frame !== null) caf(frame)
      frame = null
      pending = []
    },
  }
}
