import { defineConfig } from '@playwright/test'

import base, { apiServer, apiUrl, webUrl } from './playwright.config.ts'

/**
 * Kiểm CSP và header Cloudflare Pages (GĐ8 Task 6): build production với `VITE_API_BASE_URL` trỏ API
 * E2E ⇒ `dist/_headers` sinh lúc build ⇒ `scripts/pages-preview.mjs` phục vụ dist và áp đúng các
 * header đó ở cùng cổng web E2E (CORS và return URL thanh toán của API đã trỏ cổng này).
 * Chạy: `npm run e2e:pages` (không chạy song song với `npm run e2e` vì dùng chung cổng web).
 */
const port = new URL(webUrl).port

export default defineConfig({
  ...base,
  testIgnore: undefined,
  testMatch: '**/*.pages.spec.ts',
  webServer: [
    apiServer,
    {
      name: 'Pages preview',
      command: `npx vite build && node scripts/pages-preview.mjs --port ${port}`,
      url: webUrl,
      timeout: 180_000,
      // Luôn build + phục vụ bản mới: một dev server còn chạy ở cổng này sẽ không có header.
      reuseExistingServer: false,
      env: { VITE_API_BASE_URL: apiUrl },
    },
  ],
})
