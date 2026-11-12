import { z } from 'zod'

/**
 * CSP production không có 'unsafe-eval' (web/build/pagesHeaders.ts). Zod 4 mặc định thử
 * `new Function` để JIT schema object ⇒ trình duyệt báo vi phạm `script-src`. Tắt JIT trước khi
 * parse bất kỳ schema nào (import đầu tiên trong main.tsx).
 */
z.config({ jitless: true })
