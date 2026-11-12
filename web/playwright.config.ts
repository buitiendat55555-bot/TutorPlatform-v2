import { existsSync } from 'node:fs'
import { fileURLToPath } from 'node:url'

import { defineConfig, devices, type PlaywrightTestConfig } from '@playwright/test'

/**
 * E2E Playwright (W14): chạy trên backend thật + Vite dev server ở cổng RIÊNG (mặc định 5180/5174)
 * để không đụng dev server đang mở, với CSDL riêng `tutorplatform_e2e` và cổng thanh toán giả lập.
 * Bí mật lấy từ biến `E2E_*` (cục bộ: `web/.env.e2e`, đã gitignore; CI: sinh ngẫu nhiên).
 */
const envFile = fileURLToPath(new URL('./.env.e2e', import.meta.url))
if (existsSync(envFile)) process.loadEnvFile(envFile)

function required(name: string): string {
  const value = process.env[name]
  if (!value) {
    throw new Error(
      `Thiếu biến môi trường ${name} — sao chép web/.env.e2e.example thành web/.env.e2e`,
    )
  }
  return value
}

const isCI = !!process.env.CI
const apiPort = process.env.E2E_API_PORT ?? '5180'
const webPort = process.env.E2E_WEB_PORT ?? '5174'
export const apiUrl = `http://localhost:${apiPort}`
export const webUrl = `http://localhost:${webPort}`

// fixtures.ts đọc lại các giá trị này từ process.env (worker kế thừa env của tiến trình chính).
process.env.E2E_API_URL = apiUrl
process.env.E2E_WEB_URL = webUrl

type WebServer = Extract<PlaywrightTestConfig['webServer'], { command: string }>

/** Backend thật cho E2E (dùng chung với playwright.pages.config.ts). */
export const apiServer: WebServer = {
  name: 'API',
  command: 'dotnet run --project ../backend/src/TutorPlatform.Api --no-launch-profile',
  url: `${apiUrl}/health`,
  timeout: 180_000,
  reuseExistingServer: !isCI,
  stdout: 'ignore',
  stderr: 'pipe',
  env: {
    ASPNETCORE_ENVIRONMENT: 'Development',
    ASPNETCORE_URLS: apiUrl,
    // Không có giá trị mặc định (tránh mật khẩu mẫu trong mã): bắt buộc E2E_DB_CONNECTION.
    ConnectionStrings__Default: required('E2E_DB_CONNECTION'),
    Database__MigrateOnStartup: 'true',
    Seed__Demo: 'true',
    Seed__DemoPassword: required('E2E_DEMO_PASSWORD'),
    Seed__AdminPassword: required('E2E_ADMIN_PASSWORD'),
    Jwt__SigningKey: required('E2E_JWT_SIGNING_KEY'),
    Payments__Provider: 'Simulated',
    Payments__Simulator__BaseUrl: apiUrl,
    App__WebBaseUrl: webUrl,
    Cors__AllowedOrigins__0: webUrl,
    // Mỗi test đăng nhập thẳng qua API (/api/auth/login, 10/phút/IP) ⇒ nới ngân sách auth.
    // /api/auth/refresh có policy riêng (RateLimiting:Refresh, 60/phút/IP) nên không cần nới.
    RateLimiting__Auth__PermitLimit: '1000',
    RateLimiting__BookingCreate__PermitLimit: '1000',
    RateLimiting__PaymentCreate__PermitLimit: '1000',
    // Job nền (nhắc lịch, hết hạn giữ chỗ, giải ngân) chạy theo giờ thật ⇒ tắt cho kết quả ổn định.
    Reminders__Enabled: 'false',
    // Trợ giảng AI giả lập (GĐ7): không cần Ollama; tài liệu được embedding giả nên vẫn qua
    // worker tới Ready, quiz/flashcard trả JSON mẫu hợp lệ.
    AI__Provider: 'Fake',
    AI__WarmupOnStartup: 'false',
  },
}

export default defineConfig({
  testDir: './e2e',
  // Kiểm CSP/_headers chạy trên bản build qua máy chủ mô phỏng Pages (playwright.pages.config.ts).
  testIgnore: '**/*.pages.spec.ts',
  fullyParallel: false,
  // Dùng chung dữ liệu seed (lịch rảnh, giới hạn lịch chờ) ⇒ chạy tuần tự.
  workers: 1,
  forbidOnly: isCI,
  retries: isCI ? 1 : 0,
  timeout: 60_000,
  expect: { timeout: 10_000 },
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: webUrl,
    locale: 'vi-VN',
    timezoneId: 'Asia/Ho_Chi_Minh',
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    apiServer,
    {
      name: 'Web',
      command: `npm run dev -- --port ${webPort}`,
      url: webUrl,
      timeout: 60_000,
      reuseExistingServer: !isCI,
      env: { VITE_API_BASE_URL: apiUrl },
    },
  ],
})
