export type TextSegment =
  { type: 'text'; text: string } | { type: 'link'; text: string; href: string }

const URL_RE = /https?:\/\/[^\s<>"'`]+/gi
const TRAILING = /[.,!?;:)\]}>'"]+$/

/** Chỉ nhận http/https (W13): `javascript:`, `data:`… không bao giờ thành link. */
export function safeHttpUrl(raw: string): string | null {
  try {
    const url = new URL(raw)
    return url.protocol === 'http:' || url.protocol === 'https:' ? url.href : null
  } catch {
    return null
  }
}

/**
 * Tách văn bản thuần thành đoạn chữ + link `http(s)://` để render bằng React (không HTML).
 * Dấu câu cuối link (`.`, `)`…) được trả lại phần chữ.
 */
export function linkify(text: string): TextSegment[] {
  const out: TextSegment[] = []
  let last = 0
  for (const match of text.matchAll(URL_RE)) {
    const start = match.index
    let raw = match[0]
    const trailing = TRAILING.exec(raw)?.[0] ?? ''
    if (trailing) raw = raw.slice(0, -trailing.length)
    const href = safeHttpUrl(raw)
    if (!href) continue
    if (start > last) out.push({ type: 'text', text: text.slice(last, start) })
    out.push({ type: 'link', text: raw, href })
    last = start + raw.length
  }
  if (last < text.length) out.push({ type: 'text', text: text.slice(last) })
  return out
}
