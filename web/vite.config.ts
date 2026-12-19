/// <reference types="vitest/config" />
import { existsSync } from 'node:fs'
import { join } from 'node:path'
import { fileURLToPath, URL } from 'node:url'

import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig, type Plugin } from 'vite'

import { buildPagesHeaders, isLanHostTemplate } from './build/pagesHeaders.ts'

/** Bản build production phải biết địa chỉ API (không mặc định localhost của người dùng). */
function requireApiBaseUrl(): Plugin {
  return {
    name: 'tp-require-api-base-url',
    apply: 'build',
    configResolved(config) {
      if (config.mode === 'production' && !config.env.VITE_API_BASE_URL?.trim()) {
        throw new Error(
          'VITE_API_BASE_URL is required for production builds (e.g. VITE_API_BASE_URL=https://api.example.com npm run build).',
        )
      }
    },
  }
}

/**
 * Cloudflare Pages: sinh `dist/_headers` (CSP theo origin API, header bảo mật, cache assets) và chặn
 * `404.html` ở gốc (có tệp này Pages tắt chế độ SPA mặc định: đường dẫn lạ không còn trả index.html).
 */
function cloudflarePagesHeaders(): Plugin {
  let apiBaseUrl = ''
  let googleSignIn = false
  let publicDir = ''
  return {
    name: 'tp-cloudflare-pages-headers',
    apply: 'build',
    configResolved(config) {
      apiBaseUrl = config.env.VITE_API_BASE_URL?.trim() ?? ''
      googleSignIn = Boolean(config.env.VITE_GOOGLE_CLIENT_ID?.trim())
      publicDir = config.publicDir
    },
    generateBundle(_options, bundle) {
      if (!apiBaseUrl || isLanHostTemplate(apiBaseUrl)) return
      if ('404.html' in bundle || (publicDir && existsSync(join(publicDir, '404.html'))))
        this.error('404.html would disable Cloudflare Pages SPA fallback.')
      this.emitFile({
        type: 'asset',
        fileName: '_headers',
        source: buildPagesHeaders({ apiBaseUrl, googleSignIn }),
      })
    },
  }
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss(), requireApiBaseUrl(), cloudflarePagesHeaders()],
  resolve: {
    alias: {
      '@': fileURLToPath(new URL('./src', import.meta.url)),
    },
  },
  build: {
    rolldownOptions: {
      output: {
        // React + router ít đổi giữa các bản ⇒ chunk riêng để trình duyệt cache lâu, bundle chính nhỏ.
        codeSplitting: {
          groups: [
            {
              name: 'react-vendor',
              test: /node_modules[\\/](react|react-dom|scheduler|react-router)[\\/]/,
              priority: 20,
            },
          ],
        },
      },
    },
  },
  server: {
    port: 5173,
    strictPort: true,
  },
  test: {
    environment: 'jsdom',
    include: ['src/**/*.test.{ts,tsx}', 'build/**/*.test.ts'],
    setupFiles: ['./src/test/setup.ts'],
    css: false,
    restoreMocks: true,
    testTimeout: 20000,
  },
})
