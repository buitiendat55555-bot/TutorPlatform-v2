/**
 * URL an toàn cho nội dung blog (do admin nhập, lưu nguyên văn):
 * - `href`: chỉ `http:`, `https:`, `mailto:` tuyệt đối;
 * - `src` (ảnh): chỉ `https:`.
 * Còn lại (javascript:, data:, vbscript:, đường dẫn tương đối, `//host`) ⇒ `undefined` (bỏ thuộc tính).
 */
export function safeUrl(url: string, key: string): string | undefined {
  let parsed: URL
  try {
    parsed = new URL(url.trim())
  } catch {
    return undefined
  }
  if (key === 'src') return parsed.protocol === 'https:' ? parsed.href : undefined
  if (key === 'href')
    return ['http:', 'https:', 'mailto:'].includes(parsed.protocol) ? parsed.href : undefined
  return undefined
}
