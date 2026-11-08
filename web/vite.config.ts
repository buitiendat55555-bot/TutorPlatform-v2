/// <reference types="vitest/config" />
import { fileURLToPath, URL } from 'node:url'

import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig, type Plugin } from 'vite'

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

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss(), requireApiBaseUrl()],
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
    include: ['src/**/*.test.{ts,tsx}'],
    setupFiles: ['./src/test/setup.ts'],
    css: false,
    restoreMocks: true,
    testTimeout: 20000,
  },
})
