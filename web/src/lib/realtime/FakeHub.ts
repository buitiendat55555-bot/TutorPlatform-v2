import type { HubConnectionLike, HubFactory, HubName } from './types'

type Handler = (...args: never[]) => void
type InvokeImpl = (method: string, ...args: unknown[]) => unknown

/**
 * `HubConnection` giả cho test (W9): ghi lại lời gọi `invoke`, cho test đẩy sự kiện server
 * (`emit`) và giả lập rớt/nối lại/đóng kết nối. Mặc định `start()` thành công ngay.
 */
export class FakeHub implements HubConnectionLike {
  state = 'Disconnected'
  readonly invocations: { method: string; args: unknown[] }[] = []
  startCount = 0
  startImpl: () => Promise<void> = async () => {}
  invokeImpl: InvokeImpl = () => undefined
  private handlers = new Map<string, Set<Handler>>()
  private reconnecting: ((e?: Error) => void)[] = []
  private reconnected: ((id?: string) => void)[] = []
  private closed: ((e?: Error) => void)[] = []

  readonly name: HubName

  constructor(name: HubName) {
    this.name = name
  }

  async start() {
    this.startCount += 1
    this.state = 'Connecting'
    try {
      await this.startImpl()
      this.state = 'Connected'
    } catch (error) {
      this.state = 'Disconnected'
      throw error
    }
  }

  async stop() {
    const was = this.state
    this.state = 'Disconnected'
    if (was !== 'Disconnected') this.closed.forEach((cb) => cb())
  }

  on(event: string, handler: Handler) {
    const set = this.handlers.get(event) ?? new Set()
    set.add(handler)
    this.handlers.set(event, set)
  }

  off(event: string, handler: Handler) {
    this.handlers.get(event)?.delete(handler)
  }

  async invoke<T>(method: string, ...args: unknown[]): Promise<T> {
    this.invocations.push({ method, args })
    return (await this.invokeImpl(method, ...args)) as T
  }

  onreconnecting(cb: (e?: Error) => void) {
    this.reconnecting.push(cb)
  }
  onreconnected(cb: (id?: string) => void) {
    this.reconnected.push(cb)
  }
  onclose(cb: (e?: Error) => void) {
    this.closed.push(cb)
  }

  // ---- Điều khiển từ test ----

  /** Server đẩy sự kiện tới client. */
  emit(event: string, ...args: unknown[]) {
    this.handlers.get(event)?.forEach((h) => (h as (...a: unknown[]) => void)(...args))
  }

  listenerCount(event: string) {
    return this.handlers.get(event)?.size ?? 0
  }

  calls(method: string) {
    return this.invocations.filter((i) => i.method === method)
  }

  simulateReconnecting(error = new Error('WebSocket closed')) {
    this.state = 'Reconnecting'
    this.reconnecting.forEach((cb) => cb(error))
  }

  simulateReconnected() {
    this.state = 'Connected'
    this.reconnected.forEach((cb) => cb('conn-2'))
  }

  simulateClose(error?: Error) {
    this.state = 'Disconnected'
    this.closed.forEach((cb) => cb(error))
  }
}

/** Kho FakeHub theo tên cho test: `fakeHubs.get('chat')` sau khi màn hình đã mở hub. */
export const fakeHubs = new Map<HubName, FakeHub>()

export const fakeHubFactory: HubFactory = (name) => {
  const hub = new FakeHub(name)
  fakeHubs.set(name, hub)
  return hub
}

/** Lấy FakeHub đã tạo (ném lỗi rõ nếu màn hình chưa mở hub). */
export function fakeHub(name: HubName): FakeHub {
  const hub = fakeHubs.get(name)
  if (!hub) throw new Error(`Chưa có kết nối giả cho hub ${name}`)
  return hub
}

/** Lỗi phương thức hub như thư viện SignalR ném ra. */
export function hubException(code: string): Error {
  return new Error(`An unexpected error occurred invoking 'X' on the server. HubException: ${code}`)
}
