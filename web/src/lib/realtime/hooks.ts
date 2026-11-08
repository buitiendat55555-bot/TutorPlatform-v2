import { useEffect, useRef, useSyncExternalStore } from 'react'

import { hubManager } from './hubManager'
import type { HubName, HubStatus } from './types'

/** Giữ kết nối tới hub khi component còn gắn (đếm tham chiếu). `enabled=false` ⇒ không mở. */
export function useHub(name: HubName, enabled = true): HubStatus {
  useEffect(() => {
    if (!enabled) return
    return hubManager.acquire(name)
  }, [name, enabled])
  return useHubStatus(name)
}

/** Trạng thái kết nối hub (dải "Đang kết nối lại…"). */
export function useHubStatus(name: HubName): HubStatus {
  return useSyncExternalStore(
    (onChange) => hubManager.subscribeStatus(name, onChange),
    () => hubManager.getStatus(name),
    () => 'idle' as const,
  )
}

/** Nghe một sự kiện server đẩy; handler mới nhất luôn được gọi (không đăng ký lại mỗi render). */
export function useHubEvent<A extends unknown[]>(
  name: HubName,
  event: string,
  handler: (...args: A) => void,
) {
  const ref = useRef(handler)
  useEffect(() => {
    ref.current = handler
  })
  useEffect(() => hubManager.on<A>(name, event, (...args) => ref.current(...args)), [name, event])
}

/** Gọi khi kết nối hub được lập lại sau khi rớt. */
export function useHubReconnected(name: HubName, handler: () => void) {
  const ref = useRef(handler)
  useEffect(() => {
    ref.current = handler
  })
  useEffect(() => hubManager.onReconnected(name, () => ref.current()), [name])
}
