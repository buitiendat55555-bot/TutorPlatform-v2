import { API_BASE_URL } from '@/api/client'

/**
 * Chỉ chuyển trình duyệt tới URL thanh toán khi là `https:` (cổng VNPay) hoặc cùng origin với API
 * (cổng giả lập `Simulated` chạy trên chính API, có thể là `http://localhost` khi dev) — W11.
 */
export function isSafePaymentUrl(raw: string, apiBase: string = API_BASE_URL): boolean {
  let url: URL
  try {
    url = new URL(raw)
  } catch {
    return false
  }
  if (url.username || url.password) return false
  if (url.protocol === 'https:') return true
  try {
    return url.origin === new URL(apiBase).origin
  } catch {
    return false
  }
}
