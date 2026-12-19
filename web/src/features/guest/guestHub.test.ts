import { describe, expect, it, vi } from 'vitest'

const withUrl = vi.fn()

vi.mock('@microsoft/signalr', () => {
  class HubConnectionBuilder {
    withUrl(...args: unknown[]) {
      withUrl(...args)
      return this
    }
    withAutomaticReconnect() {
      return this
    }
    configureLogging() {
      return this
    }
    build() {
      return {
        state: 'Connected',
        start: async () => {},
        stop: async () => {},
        invoke: async () => null,
        on() {},
        off() {},
        onreconnecting() {},
        onreconnected() {},
        onclose() {},
      }
    }
  }
  return { HubConnectionBuilder, LogLevel: { Warning: 3 } }
})

const { createGuestHub } = await import('./api')

describe('hub khách', () => {
  it('không gửi cookie (withCredentials: false) để CORS không chặn negotiate', async () => {
    await createGuestHub('tok 1').start()
    expect(withUrl).toHaveBeenCalledTimes(1)
    const [url, options] = withUrl.mock.calls[0] as [string, { withCredentials?: boolean }]
    expect(url).toContain('/hubs/classroom-guest?guest=tok%201')
    expect(options.withCredentials).toBe(false)
  })
})
