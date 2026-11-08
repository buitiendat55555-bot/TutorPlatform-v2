import '@testing-library/jest-dom/vitest'
import { cleanup, configure } from '@testing-library/react'
import { toast } from 'sonner'
import { afterAll, afterEach, beforeAll } from 'vitest'

import { resetAuthForTests } from '@/features/auth/refresh'
import { fakeHubFactory, fakeHubs } from '@/lib/realtime/FakeHub'
import { hubManager } from '@/lib/realtime/hubManager'
import { server } from '@/test/msw'

// jsdom thiếu vài API mà Radix UI và bố cục responsive dùng.
if (!window.matchMedia) {
  window.matchMedia = (query: string) =>
    ({
      matches: false,
      media: query,
      onchange: null,
      addEventListener: () => {},
      removeEventListener: () => {},
      addListener: () => {},
      removeListener: () => {},
      dispatchEvent: () => false,
    }) as MediaQueryList
}
if (!globalThis.ResizeObserver) {
  globalThis.ResizeObserver = class {
    observe() {}
    unobserve() {}
    disconnect() {}
  }
}
if (!Element.prototype.hasPointerCapture) {
  Element.prototype.hasPointerCapture = () => false
  Element.prototype.releasePointerCapture = () => {}
  Element.prototype.setPointerCapture = () => {}
}
if (!Element.prototype.scrollIntoView) {
  Element.prototype.scrollIntoView = () => {}
}

// Lần đầu nạp route lười (import động + transform) chậm khi nhiều tệp test chạy song song:
// nới thời gian chờ mặc định của findBy/waitFor từ 1 s lên 3 s để không chập chờn.
configure({ asyncUtilTimeout: 8000 })

beforeAll(() => {
  server.listen({ onUnhandledFrame: 'error' })
  // Không mở WebSocket thật trong test: mọi hub là FakeHub (W9).
  hubManager.setFactory(fakeHubFactory)
})

afterEach(() => {
  cleanup()
  // Sonner giữ toast trong store toàn cục: xoá để không lọt sang test sau.
  toast.dismiss()
  server.resetHandlers()
  resetAuthForTests()
  hubManager.reset()
  fakeHubs.clear()
  localStorage.clear()
  document.documentElement.removeAttribute('data-theme')
})

afterAll(() => {
  server.close()
})
