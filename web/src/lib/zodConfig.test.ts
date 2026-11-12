import { z } from 'zod'
import { expect, it } from 'vitest'

import '@/lib/zodConfig'

it('tắt JIT của zod (CSP không có unsafe-eval)', () => {
  expect(z.config().jitless).toBe(true)
})
