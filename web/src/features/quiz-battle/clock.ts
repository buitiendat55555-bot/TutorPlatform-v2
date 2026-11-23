/**
 * Đồng hồ trận đấu: server điều khiển mọi mốc (`deadline`, `firstQuestionAt`) theo giờ server, nên
 * client không tin đồng hồ máy tuyệt đối mà ước lượng **độ lệch** `serverNow − clientNow`.
 *
 * Mỗi lần nhận một mốc giờ server kèm thời điểm gửi/nhận của client (`JoinMatch` → `serverTime`,
 * `SubmitAnswer` → `receivedAt`), coi mốc server rơi vào giữa chuyến đi-về (NTP đơn giản):
 * `offset = serverTime − (sentAt + receivedAt) / 2`. Mẫu có chuyến đi-về ngắn hơn chính xác hơn
 * nên được ưu tiên; mẫu cũ hết giá trị sau `SAMPLE_TTL_MS` (máy có thể chỉnh giờ giữa chừng).
 */
export interface ClockSample {
  offsetMs: number
  rttMs: number
  takenAt: number
}

const SAMPLE_TTL_MS = 60_000

export function clockSample(serverTime: string, sentAt: number, receivedAt: number): ClockSample {
  const server = Date.parse(serverTime)
  const rtt = Math.max(0, receivedAt - sentAt)
  return { offsetMs: server - (sentAt + rtt / 2), rttMs: rtt, takenAt: receivedAt }
}

/** Giữ mẫu tốt hơn: mẫu mới khi mẫu cũ đã quá hạn hoặc mẫu mới có RTT không tệ hơn. */
export function betterSample(current: ClockSample | null, next: ClockSample): ClockSample {
  if (!current) return next
  if (next.takenAt - current.takenAt > SAMPLE_TTL_MS) return next
  return next.rttMs <= current.rttMs ? next : current
}

/** Mili giây còn lại tới mốc server `target`, theo giờ client đã hiệu chỉnh; không âm. */
export function msUntil(target: string, clientNow: number, offsetMs: number): number {
  return Math.max(0, Date.parse(target) - (clientNow + offsetMs))
}

/** Số giây hiển thị (làm tròn lên: còn 0,2 s vẫn hiện "1"). */
export function secondsLeft(ms: number): number {
  return Math.ceil(ms / 1000)
}
