import { API_BASE_URL } from '@/api/client'

/** Máy chủ cổng VNPay được phép chuyển tới (sandbox + production). */
export const PAYMENT_GATEWAY_HOSTS: readonly string[] = ['sandbox.vnpayment.vn', 'pay.vnpay.vn']

/**
 * Chỉ chuyển trình duyệt tới URL thanh toán khi là `https:` tới đúng máy chủ cổng VNPay (danh
 * sách trên, cổng mặc định), hoặc cùng origin với API (cổng giả lập `Simulated` chạy trên chính
 * API, có thể là `http://localhost` khi dev) — W11. URL có thông tin đăng nhập luôn bị chặn.
 */
export function isSafePaymentUrl(raw: string, apiBase: string = API_BASE_URL): boolean {
  let url: URL
  try {
    url = new URL(raw)
  } catch {
    return false
  }
  if (url.username || url.password) return false
  if (url.protocol === 'https:' && url.port === '' && PAYMENT_GATEWAY_HOSTS.includes(url.hostname))
    return true
  try {
    return url.origin === new URL(apiBase).origin
  } catch {
    return false
  }
}
