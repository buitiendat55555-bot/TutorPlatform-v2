import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { strings } from '@/lib/i18n/vi'

import { getRealtimeErrorMessage, hubErrorCode } from './errors'
import { fakeHub, fakeHubFactory, hubException } from './FakeHub'
import {
  configureRealtimeAuth,
  hubManager,
  HubNotConnectedError,
  QUICK_DROP_MS,
} from './hubManager'
import type { HubFactory } from './types'
import type { FakeHub } from './FakeHub'

async function flush() {
  await vi.advanceTimersByTimeAsync(0)
}

describe('hubManager', () => {
  beforeEach(() => {
    vi.useFakeTimers()
  })
  afterEach(() => {
    vi.useRealTimers()
  })

  it('một kết nối mỗi hub dù nhiều nơi dùng; hết người dùng thì ngắt sau 1 giây', async () => {
    const releaseA = hubManager.acquire('chat')
    const releaseB = hubManager.acquire('chat')
    await flush()
    const hub = fakeHub('chat')
    expect(hub.startCount).toBe(1)
    expect(hubManager.getStatus('chat')).toBe('connected')

    releaseA()
    releaseB()
    await vi.advanceTimersByTimeAsync(999)
    expect(hub.state).toBe('Connected')
    await vi.advanceTimersByTimeAsync(1)
    expect(hub.state).toBe('Disconnected')
    expect(hubManager.getStatus('chat')).toBe('idle')
  })

  it('nhả rồi dùng lại ngay (chuyển trang) không ngắt kết nối', async () => {
    const release = hubManager.acquire('notifications')
    await flush()
    release()
    const again = hubManager.acquire('notifications')
    await vi.advanceTimersByTimeAsync(2000)
    expect(fakeHub('notifications').state).toBe('Connected')
    expect(fakeHub('notifications').startCount).toBe(1)
    again()
  })

  it('lấy access token từ nguồn đã cấu hình khi bắt tay', async () => {
    const seen: string[] = []
    const factory: HubFactory = (name, opts) => {
      const hub = fakeHubFactory(name, opts) as FakeHub
      hub.startImpl = async () => {
        seen.push(await opts.accessTokenFactory())
      }
      return hub
    }
    hubManager.setFactory(factory)
    configureRealtimeAuth(async () => 'token-moi')
    const release = hubManager.acquire('classroom')
    await flush()
    expect(seen).toEqual(['token-moi'])
    release()
    hubManager.setFactory(fakeHubFactory)
    configureRealtimeAuth(async () => null)
  })

  it('rớt ⇒ reconnecting; nối lại ⇒ connected và báo onReconnected', async () => {
    const release = hubManager.acquire('chat')
    await vi.advanceTimersByTimeAsync(QUICK_DROP_MS + 10)
    const onReconnected = vi.fn()
    const off = hubManager.onReconnected('chat', onReconnected)
    const hub = fakeHub('chat')

    hub.simulateReconnecting()
    expect(hubManager.getStatus('chat')).toBe('reconnecting')
    hub.simulateReconnected()
    expect(hubManager.getStatus('chat')).toBe('connected')
    expect(onReconnected).toHaveBeenCalledTimes(1)
    off()
    release()
  })

  it('server đóng (token hết hạn) ⇒ tự khởi động lại và báo onReconnected', async () => {
    const release = hubManager.acquire('notifications')
    await vi.advanceTimersByTimeAsync(QUICK_DROP_MS + 10)
    const onReconnected = vi.fn()
    hubManager.onReconnected('notifications', onReconnected)
    const hub = fakeHub('notifications')

    hub.simulateClose()
    expect(hubManager.getStatus('notifications')).toBe('reconnecting')
    await flush()
    expect(hub.startCount).toBe(2)
    expect(hubManager.getStatus('notifications')).toBe('connected')
    expect(onReconnected).toHaveBeenCalledTimes(1)
    release()
  })

  it('bị huỷ ngay sau bắt tay hai lần liên tiếp ⇒ limited, không thử lại nữa', async () => {
    const release = hubManager.acquire('chat')
    await flush()
    const hub = fakeHub('chat')

    hub.simulateReconnecting()
    hub.simulateReconnected()
    hub.simulateReconnecting()
    expect(hubManager.getStatus('chat')).toBe('limited')
    expect(hub.state).toBe('Disconnected')
    await vi.advanceTimersByTimeAsync(60_000)
    expect(hub.startCount).toBe(1)

    // Người dùng đóng bớt tab rồi bấm "Kết nối lại".
    hubManager.retry('chat')
    await flush()
    expect(hubManager.getStatus('chat')).toBe('connected')
    release()
  })

  it('bắt tay lần đầu lỗi ⇒ thử lại theo lịch, hết lượt ⇒ disconnected', async () => {
    const factory: HubFactory = (name, opts) => {
      const hub = fakeHubFactory(name, opts) as FakeHub
      hub.startImpl = async () => {
        throw new Error('Failed to fetch')
      }
      return hub
    }
    hubManager.setFactory(factory)
    const release = hubManager.acquire('chat')
    await flush()
    expect(hubManager.getStatus('chat')).toBe('reconnecting')
    await vi.advanceTimersByTimeAsync(60_000)
    expect(fakeHub('chat').startCount).toBe(6)
    expect(hubManager.getStatus('chat')).toBe('disconnected')
    release()
    hubManager.setFactory(fakeHubFactory)
  })

  it('invoke khi chưa kết nối ⇒ HubNotConnectedError', async () => {
    await expect(hubManager.invoke('chat', 'SendMessage')).rejects.toBeInstanceOf(
      HubNotConnectedError,
    )
  })

  it('stopAll (đăng xuất) ngắt mọi hub', async () => {
    hubManager.acquire('chat')
    hubManager.acquire('notifications')
    await flush()
    const chat = fakeHub('chat')
    hubManager.stopAll()
    expect(chat.state).toBe('Disconnected')
    expect(hubManager.getStatus('chat')).toBe('idle')
  })
})

describe('lỗi hub', () => {
  it('đọc mã từ HubException', () => {
    expect(hubErrorCode(hubException('chat.rate_limited'))).toBe('chat.rate_limited')
    expect(hubErrorCode(new Error('khác'))).toBeUndefined()
  })

  it('đổi mã sang câu tiếng Việt qua resource', () => {
    expect(getRealtimeErrorMessage(hubException('classroom.too_many_connections'))).toBe(
      strings.errors.codes['classroom.too_many_connections'],
    )
    expect(getRealtimeErrorMessage(hubException('validation_failed'))).toBe(
      strings.errors.realtime.codes.validation_failed,
    )
    expect(getRealtimeErrorMessage(new HubNotConnectedError('chat'))).toBe(
      strings.errors.realtime.notConnected,
    )
    expect(getRealtimeErrorMessage(hubException('ma.la'))).toBe(strings.errors.generic)
  })
})
