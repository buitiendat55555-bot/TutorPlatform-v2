import { HubConnectionBuilder, LogLevel, type IRetryPolicy } from '@microsoft/signalr'

import { API_BASE_URL } from '@/api/client'

import type { HubConnectionLike, HubFactory, HubName, HubStatus } from './types'

/**
 * Quản lý kết nối SignalR dùng chung (W9, `docs/realtime-contract.md`).
 * - Kết nối **lười** theo hub, **tối đa 1 kết nối/hub/tab**; đếm tham chiếu (`acquire`/`release`) để
 *   ngắt khi không còn màn hình nào dùng (trễ 1 s để chuyển trang không ngắt-nối lại thừa).
 * - `accessTokenFactory` lấy token còn hạn (refresh chủ động nếu sắp hết) trước mỗi lần bắt tay.
 * - Tự kết nối lại theo `RETRY_DELAYS_MS`; server đóng vì token hết hạn (không cho tự nối lại) ⇒
 *   tự `start()` lại bằng token mới.
 * - Server huỷ kết nối ngay sau bắt tay hai lần liên tiếp ⇒ coi là vượt trần kết nối/người/hub,
 *   dừng thử (`limited`) để không quay vòng.
 * - Sau mỗi lần nối lại thành công ⇒ báo `onReconnected` để màn hình làm mới dữ liệu (lấp khoảng hở).
 */

export const RETRY_DELAYS_MS = [0, 2000, 5000, 10000, 30000] as const
/** Kết nối bị đóng trong khoảng này sau khi vừa nối ⇒ "rớt nhanh" (dấu hiệu bị server huỷ). */
export const QUICK_DROP_MS = 2000
const QUICK_DROPS_TO_LIMIT = 2
const RELEASE_DELAY_MS = 1000

type TokenProvider = () => Promise<string | null>

let tokenProvider: TokenProvider = async () => null

/** Lắp nguồn access token (gọi trong `initAuth`). */
export function configureRealtimeAuth(provider: TokenProvider) {
  tokenProvider = provider
}

const retryPolicy: IRetryPolicy = {
  nextRetryDelayInMilliseconds: ({ previousRetryCount }) =>
    RETRY_DELAYS_MS[previousRetryCount] ?? null,
}

const defaultFactory: HubFactory = (name, { accessTokenFactory }) =>
  new HubConnectionBuilder()
    .withUrl(`${API_BASE_URL}/hubs/${name}`, {
      accessTokenFactory,
      // API không dùng cookie (CORS không AllowCredentials).
      withCredentials: false,
    })
    .withAutomaticReconnect(retryPolicy)
    // Trạng thái kết nối đã hiện trên giao diện; không in lỗi kết nối ra console.
    .configureLogging(LogLevel.None)
    .build()

let factory: HubFactory = defaultFactory

interface Entry {
  conn: HubConnectionLike
  refs: number
  status: HubStatus
  statusListeners: Set<() => void>
  reconnectListeners: Set<() => void>
  connectedAt: number
  quickDrops: number
  restartAttempt: number
  stopping: boolean
  releaseTimer: ReturnType<typeof setTimeout> | null
  restartTimer: ReturnType<typeof setTimeout> | null
}

const entries = new Map<HubName, Entry>()
/** Người nghe trạng thái đăng ký trước khi có kết nối (vẫn cần nhận `idle` → `connecting`). */
const pendingStatusListeners = new Map<HubName, Set<() => void>>()

function setStatus(entry: Entry, status: HubStatus) {
  if (entry.status === status) return
  entry.status = status
  entry.statusListeners.forEach((l) => l())
}

function noteDrop(entry: Entry): boolean {
  const quick = entry.connectedAt > 0 && Date.now() - entry.connectedAt < QUICK_DROP_MS
  entry.connectedAt = 0
  entry.quickDrops = quick ? entry.quickDrops + 1 : 0
  if (entry.quickDrops >= QUICK_DROPS_TO_LIMIT) {
    setStatus(entry, 'limited')
    entry.stopping = true
    void entry.conn.stop().catch(() => {})
    return true
  }
  return false
}

function markConnected(entry: Entry, reconnected: boolean) {
  entry.connectedAt = Date.now()
  entry.restartAttempt = 0
  setStatus(entry, 'connected')
  if (reconnected) entry.reconnectListeners.forEach((l) => l())
}

function scheduleRestart(entry: Entry, reconnect: boolean) {
  if (entry.refs === 0 || entry.stopping) return
  const delay = RETRY_DELAYS_MS[entry.restartAttempt]
  if (delay === undefined) {
    setStatus(entry, 'disconnected')
    return
  }
  entry.restartAttempt += 1
  setStatus(
    entry,
    reconnect ? 'reconnecting' : entry.status === 'idle' ? 'connecting' : entry.status,
  )
  entry.restartTimer = setTimeout(() => {
    entry.restartTimer = null
    void startEntry(entry, reconnect)
  }, delay)
}

async function startEntry(entry: Entry, reconnect: boolean) {
  if (entry.refs === 0 || entry.stopping) return
  if (entry.conn.state !== 'Disconnected') return
  if (!reconnect) setStatus(entry, 'connecting')
  try {
    await entry.conn.start()
    if (entry.stopping || entry.refs === 0) return
    markConnected(entry, reconnect)
  } catch {
    // Bắt tay lần đầu thất bại (mạng, 401, server bận): thư viện không tự thử lại ⇒ tự lên lịch.
    scheduleRestart(entry, true)
  }
}

function createEntry(name: HubName): Entry {
  const conn = factory(name, {
    accessTokenFactory: async () => (await tokenProvider()) ?? '',
  })
  const entry: Entry = {
    conn,
    refs: 0,
    status: 'idle',
    statusListeners: pendingStatusListeners.get(name) ?? new Set(),
    reconnectListeners: new Set(),
    connectedAt: 0,
    quickDrops: 0,
    restartAttempt: 0,
    stopping: false,
    releaseTimer: null,
    restartTimer: null,
  }
  pendingStatusListeners.delete(name)

  conn.onreconnecting(() => {
    if (noteDrop(entry)) return
    setStatus(entry, 'reconnecting')
  })
  conn.onreconnected(() => markConnected(entry, true))
  conn.onclose(() => {
    if (entry.status === 'limited') return
    if (entry.stopping || entry.refs === 0) {
      setStatus(entry, 'idle')
      return
    }
    if (noteDrop(entry)) return
    // Hết lượt tự nối lại, hoặc server đóng vì token hết hạn ⇒ tự khởi động lại bằng token mới.
    scheduleRestart(entry, true)
  })
  entries.set(name, entry)
  return entry
}

function getEntry(name: HubName): Entry {
  return entries.get(name) ?? createEntry(name)
}

export class HubNotConnectedError extends Error {
  readonly hub: HubName

  constructor(hub: HubName) {
    super(`hub_not_connected:${hub}`)
    this.hub = hub
    this.name = 'HubNotConnectedError'
  }
}

export const hubManager = {
  /** Dùng hub (mở kết nối nếu chưa có). Trả hàm nhả; hết người dùng ⇒ ngắt sau 1 s. */
  acquire(name: HubName): () => void {
    const entry = getEntry(name)
    entry.refs += 1
    if (entry.releaseTimer) {
      clearTimeout(entry.releaseTimer)
      entry.releaseTimer = null
    }
    if (entry.refs === 1 && entry.status !== 'limited') {
      entry.stopping = false
      entry.quickDrops = 0
      entry.restartAttempt = 0
      if (entry.conn.state === 'Disconnected') void startEntry(entry, false)
    }
    let released = false
    return () => {
      if (released) return
      released = true
      entry.refs = Math.max(0, entry.refs - 1)
      if (entry.refs > 0) return
      entry.releaseTimer = setTimeout(() => {
        entry.releaseTimer = null
        if (entry.refs > 0) return
        entry.stopping = true
        if (entry.restartTimer) clearTimeout(entry.restartTimer)
        entry.restartTimer = null
        void entry.conn.stop().catch(() => {})
        setStatus(entry, 'idle')
      }, RELEASE_DELAY_MS)
    }
  },

  /** Nghe sự kiện server đẩy. Handler giữ qua các lần nối lại. */
  on<A extends unknown[]>(name: HubName, event: string, handler: (...args: A) => void) {
    const conn = getEntry(name).conn
    const h = handler as unknown as (...args: never[]) => void
    conn.on(event, h)
    return () => conn.off(event, h)
  },

  /** Gọi phương thức hub; chưa kết nối ⇒ `HubNotConnectedError` (màn hình chọn REST thay thế). */
  async invoke<T = unknown>(name: HubName, method: string, ...args: unknown[]): Promise<T> {
    const entry = entries.get(name)
    if (!entry || entry.conn.state !== 'Connected') throw new HubNotConnectedError(name)
    return entry.conn.invoke<T>(method, ...args)
  },

  isConnected(name: HubName): boolean {
    return entries.get(name)?.conn.state === 'Connected'
  },

  getStatus(name: HubName): HubStatus {
    return entries.get(name)?.status ?? 'idle'
  },

  subscribeStatus(name: HubName, listener: () => void): () => void {
    const entry = entries.get(name)
    const set =
      entry?.statusListeners ??
      pendingStatusListeners.get(name) ??
      pendingStatusListeners.set(name, new Set()).get(name)!
    set.add(listener)
    return () => {
      ;(entries.get(name)?.statusListeners ?? set).delete(listener)
      set.delete(listener)
    }
  },

  /** Báo khi kết nối được lập lại sau khi rớt (để invalidate cache, lấp khoảng hở). */
  onReconnected(name: HubName, listener: () => void): () => void {
    const entry = getEntry(name)
    entry.reconnectListeners.add(listener)
    return () => entry.reconnectListeners.delete(listener)
  },

  /** Thử kết nối lại thủ công (sau `disconnected`/`limited`, vd. người dùng đã đóng bớt tab). */
  retry(name: HubName) {
    const entry = entries.get(name)
    if (!entry || entry.refs === 0) return
    entry.stopping = false
    entry.quickDrops = 0
    entry.restartAttempt = 0
    setStatus(entry, 'connecting')
    void startEntry(entry, false)
  },

  /** Đăng xuất: ngắt mọi hub và bỏ kết nối (phiên sau tạo kết nối mới). */
  stopAll() {
    for (const [name, entry] of entries) {
      entry.stopping = true
      if (entry.releaseTimer) clearTimeout(entry.releaseTimer)
      if (entry.restartTimer) clearTimeout(entry.restartTimer)
      void entry.conn.stop().catch(() => {})
      setStatus(entry, 'idle')
      // Giữ người nghe trạng thái cho kết nối của phiên sau.
      pendingStatusListeners.set(name, entry.statusListeners)
    }
    entries.clear()
  },

  /** Chỉ dùng trong test. */
  setFactory(next: HubFactory | null) {
    factory = next ?? defaultFactory
  },

  /** Chỉ dùng trong test: bỏ mọi kết nối, không chờ. */
  reset() {
    for (const entry of entries.values()) {
      if (entry.releaseTimer) clearTimeout(entry.releaseTimer)
      if (entry.restartTimer) clearTimeout(entry.restartTimer)
    }
    entries.clear()
    pendingStatusListeners.clear()
  },
}
