import { API_BASE_URL } from '@/api/client'
import { networkError, toApiError } from '@/api/problem'
import type { HubConnectionLike } from '@/lib/realtime/types'

import type { GuestJoined, GuestPresenter } from './types'

export const GUEST_HUB_PATH = '/hubs/classroom-guest'

/** Đường dẫn khách quét: cùng gốc với trang trình chiếu (bản LAN mở web theo IP máy demo). */
export function guestJoinUrl(origin: string, code: string) {
  return `${origin.replace(/\/$/, '')}/khach/${code}`
}

/** Mã vào lớp: đúng 6 chữ số. */
export const isGuestCode = (code: string) => /^\d{6}$/.test(code)

/** Tên hiển thị như backend: gộp khoảng trắng, 1–40 ký tự, không ký tự điều khiển/định dạng. */
export function normalizeGuestName(name: string): string | null {
  const collapsed = name.trim().split(/\s+/).filter(Boolean).join(' ')
  if (collapsed.length === 0 || collapsed.length > 40) return null
  // eslint-disable-next-line no-control-regex -- chặn đúng ký tự điều khiển như backend
  if (/[\u0000-\u001f\u007f-\u009f\u200b-\u200f\u202a-\u202e\u2060-\u2064\ufeff]/.test(collapsed))
    return null
  return collapsed
}

/** `POST /api/classroom/guest/join` (không đăng nhập; không gửi cookie hay token nào). */
export async function joinAsGuest(code: string, name: string): Promise<GuestJoined> {
  let response: Response
  try {
    response = await fetch(`${API_BASE_URL}/api/classroom/guest/join`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'omit',
      body: JSON.stringify({ code, name }),
    })
  } catch (cause) {
    throw networkError(cause)
  }
  if (!response.ok) throw await toApiError(response)
  return (await response.json()) as GuestJoined
}

/**
 * `POST /api/classroom/guest/present`: đổi mã + khoá máy chiếu lấy vé (chỉ xem, không tính vào số khách). Đợt 19: khoá
 * chỉ có trong link màn trình chiếu trên thẻ mời của gia sư (sau `#k=`), mã QR công khai không đủ.
 */
export async function presentGuest(code: string, key: string): Promise<GuestPresenter> {
  let response: Response
  try {
    response = await fetch(`${API_BASE_URL}/api/classroom/guest/present`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      credentials: 'omit',
      body: JSON.stringify({ code, key }),
    })
  } catch (cause) {
    throw networkError(cause)
  }
  if (!response.ok) throw await toApiError(response)
  return (await response.json()) as GuestPresenter
}

/** Khoá máy chiếu trong phần `#k=…` của địa chỉ (8 ký tự, như backend); không có/sai dạng ⇒ `''`. */
export function presenterKeyFromHash(hash: string): string {
  const key = (new URLSearchParams(hash.replace(/^#/, '')).get('k') ?? '').trim().toUpperCase()
  return /^[A-HJKMNP-Z2-9]{8}$/.test(key) ? key : ''
}

/** Câu hỏi như backend: gộp khoảng trắng, 3–200 ký tự. */
export function normalizeQuestion(text: string): string | null {
  const collapsed = text.trim().split(/\s+/).filter(Boolean).join(' ')
  if (collapsed.length < 3 || collapsed.length > 200) return null
  // eslint-disable-next-line no-control-regex -- chặn đúng ký tự điều khiển như backend
  if (/[\u0000-\u001f\u007f-\u009f\u200b-\u200f\u202a-\u202e\u2060-\u2064\ufeff]/.test(collapsed))
    return null
  return collapsed
}

/**
 * Phiên khách lưu trong localStorage tới khi lời mời hết hạn (Đợt 18): quét lại mã QR, mở tab mới hay đóng rồi mở lại
 * trình duyệt đều dùng lại token cũ, không gọi `guest/join` lần nữa — trước đây (sessionStorage) mỗi lần như vậy chiếm
 * thêm một chỗ khách, lớp báo "đủ khách" dù ít người xem.
 */
const storageKey = (code: string) => `tp.guest.${code}`

export function loadGuestSession(code: string): GuestJoined | null {
  try {
    const raw = localStorage.getItem(storageKey(code))
    if (!raw) return null
    const parsed = JSON.parse(raw) as GuestJoined
    if (Date.parse(parsed.expiresAt) > Date.now()) return parsed
    localStorage.removeItem(storageKey(code))
    return null
  } catch {
    return null
  }
}

export function saveGuestSession(code: string, joined: GuestJoined) {
  try {
    localStorage.setItem(storageKey(code), JSON.stringify(joined))
  } catch {
    // Trình duyệt chặn lưu trữ ⇒ chỉ mất khả năng tải lại trang.
  }
}

export function clearGuestSession(code: string) {
  try {
    localStorage.removeItem(storageKey(code))
  } catch {
    // bỏ qua
  }
}

export type GuestHubFactory = (url: string) => HubConnectionLike

/** Mặc định: `@microsoft/signalr` tải lười, tự nối lại. Test thay bằng `FakeHub`. */
const defaultFactory: GuestHubFactory = (url) => {
  let real: HubConnectionLike | null = null
  const pending: ((c: HubConnectionLike) => void)[] = []
  const load = import('@microsoft/signalr').then(({ HubConnectionBuilder, LogLevel }) => {
    real = new HubConnectionBuilder()
      // Khách xác thực bằng token trên URL, không dùng cookie. API không bật AllowCredentials
      // nên để mặc định (true) thì trình duyệt chặn negotiate vì CORS (lỗi thật Đợt 16, tìm ra Đợt 17).
      .withUrl(url, { withCredentials: false })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
      .configureLogging(LogLevel.Warning)
      .build() as unknown as HubConnectionLike
    pending.forEach((cb) => cb(real!))
    return real
  })
  const later = (cb: (c: HubConnectionLike) => void) => (real ? cb(real) : pending.push(cb))
  return {
    get state() {
      return real?.state ?? 'Disconnected'
    },
    start: async () => (await load).start(),
    stop: async () => (await load).stop(),
    invoke: async <T>(method: string, ...args: unknown[]) =>
      (await load).invoke<T>(method, ...args),
    on: (event, handler) => later((c) => c.on(event, handler)),
    off: (event, handler) => later((c) => c.off(event, handler)),
    onreconnecting: (cb) => later((c) => c.onreconnecting(cb)),
    onreconnected: (cb) => later((c) => c.onreconnected(cb)),
    onclose: (cb) => later((c) => c.onclose(cb)),
  }
}

let factory: GuestHubFactory = defaultFactory

/** Chỉ cho test. */
export function setGuestHubFactory(next: GuestHubFactory | null) {
  factory = next ?? defaultFactory
}

export function createGuestHub(token: string): HubConnectionLike {
  return factory(`${API_BASE_URL}${GUEST_HUB_PATH}?guest=${encodeURIComponent(token)}`)
}
