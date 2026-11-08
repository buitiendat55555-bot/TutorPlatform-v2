/**
 * Chỉ chấp nhận `next` là đường dẫn nội bộ (W8 — chống open redirect): bắt đầu bằng `/`, không
 * phải `//` hay `/\` (trình duyệt hiểu thành URL khác domain), không chứa ký tự điều khiển.
 */
export function safeNext(next: string | null | undefined): string | null {
  if (!next || !next.startsWith('/')) return null
  if (next.startsWith('//') || next.startsWith('/\\')) return null
  // eslint-disable-next-line no-control-regex -- chủ đích chặn ký tự điều khiển
  if (/[\u0000-\u001f\u007f\\]/.test(next)) return null
  return next
}

/** `/dang-nhap?next=<đường dẫn hiện tại>` */
export function loginPath(next?: string): string {
  const target = safeNext(next)
  return target ? `/dang-nhap?next=${encodeURIComponent(target)}` : '/dang-nhap'
}
