/**
 * Địa chỉ gốc API. Chỉ khi chạy dev (`vite`) mới mặc định `http://localhost:5080`; bản build
 * production thiếu `VITE_API_BASE_URL` ⇒ báo lỗi rõ thay vì âm thầm gọi localhost của người dùng.
 */
export function resolveApiBaseUrl(
  env: { VITE_API_BASE_URL?: string; DEV: boolean },
  pageHost: string | undefined = globalThis.location?.hostname,
): string {
  const configured = env.VITE_API_BASE_URL?.trim()
  // Stack demo LAN (Đợt 16): `http://{host}:5080` ⇒ API cùng máy với trang web đang mở, để điện thoại
  // quét QR vào `http://<IP LAN>:5173/khach/...` gọi được `http://<IP LAN>:5080` mà không phải build lại.
  if (configured) return configured.replace('{host}', pageHost || 'localhost').replace(/\/+$/, '')
  if (env.DEV) return 'http://localhost:5080'
  throw new Error(
    'VITE_API_BASE_URL is not set: production builds must define the API base URL (see web/.env.example).',
  )
}
