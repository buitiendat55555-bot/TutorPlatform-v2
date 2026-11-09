/**
 * Markdown tối giản cho câu trả lời của trợ giảng (phase-7 A24): đoạn, danh sách `-`/`*`/`1.`,
 * **đậm**, `code`, khối ``` cuộn ngang, link `http(s)` đã kiểm, `[n]` thành nút trích dẫn.
 * Dựng thẳng React element — KHÔNG `dangerouslySetInnerHTML`, không thư viện HTML: mọi ký tự
 * (`<img onerror=…>`) đều hiện thành chữ. Công thức hiện nguyên văn (KaTeX là backlog).
 */

export type Block =
  | { kind: 'p'; lines: string[] }
  | { kind: 'ul'; items: string[] }
  | { kind: 'ol'; items: string[]; start: number }
  | { kind: 'code'; text: string }

const UL = /^\s*[-*•]\s+(.*)$/
const OL = /^\s*(\d{1,3})[.)]\s+(.*)$/
const FENCE = /^\s*```/

export function parseBlocks(source: string): Block[] {
  const lines = source.replace(/\r\n?/g, '\n').split('\n')
  const blocks: Block[] = []
  let i = 0
  while (i < lines.length) {
    const line = lines[i]!
    if (FENCE.test(line)) {
      const body: string[] = []
      i++
      while (i < lines.length && !FENCE.test(lines[i]!)) body.push(lines[i++]!)
      i++ // bỏ dòng ``` đóng (hoặc hết chuỗi khi đang stream dở)
      blocks.push({ kind: 'code', text: body.join('\n') })
      continue
    }
    if (line.trim() === '') {
      i++
      continue
    }
    if (UL.test(line)) {
      const items: string[] = []
      while (i < lines.length && UL.test(lines[i]!)) items.push(UL.exec(lines[i++]!)![1]!)
      blocks.push({ kind: 'ul', items })
      continue
    }
    if (OL.test(line)) {
      const start = Number(OL.exec(line)![1])
      const items: string[] = []
      while (i < lines.length && OL.test(lines[i]!)) items.push(OL.exec(lines[i++]!)![2]!)
      blocks.push({ kind: 'ol', items, start })
      continue
    }
    const para: string[] = []
    while (
      i < lines.length &&
      lines[i]!.trim() !== '' &&
      !FENCE.test(lines[i]!) &&
      !UL.test(lines[i]!) &&
      !OL.test(lines[i]!)
    )
      para.push(lines[i++]!)
    blocks.push({ kind: 'p', lines: para })
  }
  return blocks
}

export type Inline =
  | { kind: 'text'; text: string }
  | { kind: 'strong'; children: Inline[] }
  | { kind: 'code'; text: string }
  | { kind: 'cite'; index: number }
  | { kind: 'link'; href: string }

const TOKEN = /(`[^`\n]+`)|(\*\*[^*\n]+?\*\*)|(\[(\d{1,2})\])|(https?:\/\/[^\s<>()[\]"']+)/g

/** Chỉ nhận URL http/https hợp lệ (không `javascript:`, không ký tự điều khiển). */
export function safeHref(raw: string): string | null {
  const trimmed = raw.replace(/[.,;:!?]+$/, '')
  try {
    const url = new URL(trimmed)
    return url.protocol === 'http:' || url.protocol === 'https:' ? url.href : null
  } catch {
    return null
  }
}

export function parseInline(text: string): Inline[] {
  const out: Inline[] = []
  let last = 0
  for (const m of text.matchAll(TOKEN)) {
    const at = m.index
    if (at > last) out.push({ kind: 'text', text: text.slice(last, at) })
    if (m[1]) out.push({ kind: 'code', text: m[1].slice(1, -1) })
    else if (m[2]) out.push({ kind: 'strong', children: parseInline(m[2].slice(2, -2)) })
    else if (m[3]) out.push({ kind: 'cite', index: Number(m[4]) })
    else if (m[5]) {
      const href = safeHref(m[5])
      if (href) {
        const raw = m[5].replace(/[.,;:!?]+$/, '')
        out.push({ kind: 'link', href })
        if (raw.length < m[5].length) out.push({ kind: 'text', text: m[5].slice(raw.length) })
      } else out.push({ kind: 'text', text: m[5] })
    }
    last = at + m[0].length
  }
  if (last < text.length) out.push({ kind: 'text', text: text.slice(last) })
  return out
}
