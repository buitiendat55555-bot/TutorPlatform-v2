import { useEffect, useState, useSyncExternalStore } from 'react'

/** `true` khi media query khớp (vd. `(min-width: 768px)`), cập nhật khi đổi cỡ cửa sổ. */
export function useMediaQuery(query: string): boolean {
  return useSyncExternalStore(
    (onChange) => {
      const mql = window.matchMedia(query)
      mql.addEventListener('change', onChange)
      return () => mql.removeEventListener('change', onChange)
    },
    () => window.matchMedia(query).matches,
    () => false,
  )
}

/** Thời điểm hiện tại, tự cập nhật mỗi `intervalMs` (đồng hồ đếm ngược). */
export function useNow(intervalMs = 1000): number {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const id = window.setInterval(() => setNow(Date.now()), intervalMs)
    return () => window.clearInterval(id)
  }, [intervalMs])
  return now
}
