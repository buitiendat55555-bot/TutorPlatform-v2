import { beforeEach, describe, expect, it, vi } from 'vitest'

const built: FakeConnection[] = []

class FakeConnection {
  state = 'Disconnected'
  handlers = new Map<string, unknown[]>()
  closeCallbacks: unknown[] = []
  start = vi.fn(async () => {
    this.state = 'Connected'
  })
  stop = vi.fn(async () => {
    this.state = 'Disconnected'
  })
  invoke = vi.fn(async (method: string) => `ok:${method}`)
  on(event: string, h: unknown) {
    this.handlers.set(event, [...(this.handlers.get(event) ?? []), h])
  }
  off(event: string, h: unknown) {
    this.handlers.set(
      event,
      (this.handlers.get(event) ?? []).filter((x) => x !== h),
    )
  }
  onreconnecting() {}
  onreconnected() {}
  onclose(cb: unknown) {
    this.closeCallbacks.push(cb)
  }
}

vi.mock('@microsoft/signalr', () => {
  class HubConnectionBuilder {
    withUrl() {
      return this
    }
    withAutomaticReconnect() {
      return this
    }
    configureLogging() {
      return this
    }
    build() {
      const conn = new FakeConnection()
      built.push(conn)
      return conn
    }
  }
  return { HubConnectionBuilder, LogLevel: { None: 6 } }
})

const { LazyHubConnection } = await import('./lazyConnection')

function create() {
  return new LazyHubConnection({
    url: 'http://api/hubs/chat',
    accessTokenFactory: async () => 'token',
    retryPolicy: { nextRetryDelayInMilliseconds: () => null },
  })
}

describe('LazyHubConnection', () => {
  beforeEach(() => {
    built.length = 0
  })

  it('chỉ dựng kết nối thật ở lần start đầu, gắn lại handler đã đăng ký trước đó', async () => {
    const conn = create()
    const handler = vi.fn()
    const onClose = vi.fn()
    conn.on('MessageReceived', handler)
    conn.onclose(onClose)
    expect(conn.state).toBe('Disconnected')
    expect(built).toHaveLength(0)

    await conn.start()

    expect(built).toHaveLength(1)
    expect(conn.state).toBe('Connected')
    expect(built[0]!.handlers.get('MessageReceived')).toEqual([handler])
    expect(built[0]!.closeCallbacks).toEqual([onClose])
    await expect(conn.invoke('SendMessage')).resolves.toBe('ok:SendMessage')

    conn.off('MessageReceived', handler)
    expect(built[0]!.handlers.get('MessageReceived')).toEqual([])
  })

  it('invoke trước khi tải thư viện ⇒ từ chối', async () => {
    await expect(create().invoke('Anything')).rejects.toThrow('hub_not_loaded')
  })

  it('stop trong lúc đang tải ⇒ không mở kết nối', async () => {
    const conn = create()
    const starting = conn.start()
    expect(conn.state).toBe('Connecting')
    await conn.stop()
    await expect(starting).rejects.toThrow('hub_stopped_before_start')
    expect(built[0]!.start).not.toHaveBeenCalled()
    expect(conn.state).toBe('Disconnected')
  })
})
