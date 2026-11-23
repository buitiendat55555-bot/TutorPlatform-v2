/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** Địa chỉ gốc API, vd. `https://api.example.com`. Chỉ khi dev mới mặc định `http://localhost:5080`; build production bắt buộc. */
  readonly VITE_API_BASE_URL?: string
  /** OAuth Client ID của Google; để trống thì ẩn nút "Tiếp tục với Google". */
  readonly VITE_GOOGLE_CLIENT_ID?: string
  /** `true` ⇒ refresh token qua cookie HttpOnly (server phải bật `Auth:RefreshCookie:Enabled`). Mặc định tắt. */
  readonly VITE_REFRESH_COOKIE?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
