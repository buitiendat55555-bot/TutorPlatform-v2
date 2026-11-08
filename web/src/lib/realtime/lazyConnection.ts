import type { HubConnection, IRetryPolicy } from '@microsoft/signalr'

import type { HubConnectionLike } from './types'

type Handler = (...args: never[]) => void
/** Dạng handler mà `HubConnection.on/off` nhận (tham số do server đẩy, không kiểm kiểu lúc chạy). */
type SignalRHandler = (...args: unknown[]) => void

export interface LazyHubOptions {
  url: string
  accessTokenFactory: () => Promise<string>
  retryPolicy: IRetryPolicy
}

/**
 * `HubConnection` tải thư viện `@microsoft/signalr` **lười** ở lần `start()` đầu tiên, để thư viện
 * (~45 kB gzip) nằm ở chunk riêng thay vì bundle chính (trang công khai không cần realtime).
 * Handler/callback đăng ký trước khi tải được ghi lại và gắn vào kết nối thật khi dựng xong.
 */
export class LazyHubConnection implements HubConnectionLike {
  private real: HubConnection | null = null
  private loading: Promise<HubConnection> | null = null
  private starting = false
  private stopRequested = false
  private readonly handlers = new Map<string, Set<SignalRHandler>>()
  private readonly reconnecting: ((error?: Error) => void)[] = []
  private readonly reconnected: ((connectionId?: string) => void)[] = []
  private readonly closed: ((error?: Error) => void)[] = []
  private readonly options: LazyHubOptions

  constructor(options: LazyHubOptions) {
    this.options = options
  }

  get state(): string {
    if (this.real) return this.real.state
    return this.starting ? 'Connecting' : 'Disconnected'
  }

  private ensure(): Promise<HubConnection> {
    this.loading ??= import('@microsoft/signalr').then(({ HubConnectionBuilder, LogLevel }) => {
      const conn = new HubConnectionBuilder()
        .withUrl(this.options.url, {
          accessTokenFactory: this.options.accessTokenFactory,
          // API không dùng cookie (CORS không AllowCredentials).
          withCredentials: false,
        })
        .withAutomaticReconnect(this.options.retryPolicy)
        // Trạng thái kết nối đã hiện trên giao diện; không in lỗi kết nối ra console.
        .configureLogging(LogLevel.None)
        .build()
      for (const [event, set] of this.handlers) for (const h of set) conn.on(event, h)
      this.reconnecting.forEach((cb) => conn.onreconnecting(cb))
      this.reconnected.forEach((cb) => conn.onreconnected(cb))
      this.closed.forEach((cb) => conn.onclose(cb))
      this.real = conn
      return conn
    })
    return this.loading
  }

  async start(): Promise<void> {
    if (this.real) return this.real.start()
    this.starting = true
    this.stopRequested = false
    try {
      const conn = await this.ensure()
      // `stop()` gọi trong lúc đang tải thư viện ⇒ không mở kết nối nữa.
      if (this.stopRequested) throw new Error('hub_stopped_before_start')
      await conn.start()
    } finally {
      this.starting = false
    }
  }

  async stop(): Promise<void> {
    if (this.real) return this.real.stop()
    this.stopRequested = true
  }

  on(event: string, h: Handler): void {
    const handler = h as SignalRHandler
    let set = this.handlers.get(event)
    if (!set) this.handlers.set(event, (set = new Set()))
    set.add(handler)
    this.real?.on(event, handler)
  }

  off(event: string, h: Handler): void {
    const handler = h as SignalRHandler
    this.handlers.get(event)?.delete(handler)
    this.real?.off(event, handler)
  }

  invoke<T = unknown>(method: string, ...args: unknown[]): Promise<T> {
    if (!this.real) return Promise.reject(new Error('hub_not_loaded'))
    return this.real.invoke<T>(method, ...args)
  }

  onreconnecting(callback: (error?: Error) => void): void {
    this.reconnecting.push(callback)
    this.real?.onreconnecting(callback)
  }

  onreconnected(callback: (connectionId?: string) => void): void {
    this.reconnected.push(callback)
    this.real?.onreconnected(callback)
  }

  onclose(callback: (error?: Error) => void): void {
    this.closed.push(callback)
    this.real?.onclose(callback)
  }
}
