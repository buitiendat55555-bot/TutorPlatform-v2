/**
 * Markdown tối giản cho câu trả lời của trợ giảng (phase-7 A24): đoạn, danh sách `-`/`*`/`1.`,
 * **đậm**, `code`, khối ``` cuộn ngang, `[n]` thành nút trích dẫn. URL trong câu trả lời
 * hiện thành CHỮ THƯỜNG, không bấm được (review M1): model có thể bịa hoặc bị tài liệu chèn link lừa đảo
 * (prompt injection); URL vẫn được nhận diện để `[n]`/`**` bên trong nó không bị hiểu nhầm.
 * Dựng thẳng React element, không thư viện HTML: mọi ký tự (`<img onerror=…>`) đều hiện thành chữ.
 * Công thức (Đợt 3, prompt `system-tutor` v3) nhận giống app: `$…$`, `\(…\)` trong câu; `$$…$$`, `\[…\]` một dòng
 * hoặc nhiều dòng. Chỉ chuỗi công thức đi qua KaTeX (`trust: false`, xem `MathTex.tsx`); dấu chưa đóng (đang
 * stream) giữ nguyên là chữ.
 */

export type Block =
  | { kind: 'p'; lines: string[] }
  | { kind: 'ul'; items: string[] }
  | { kind: 'ol'; items: string[]; start: number }
  | { kind: 'code'; text: string }
  | { kind: 'math'; tex: string }

const UL = /^\s*[-*•]\s+(.*)$/
const OL = /^\s*(\d{1,3})[.)]\s+(.*)$/
const FENCE = /^\s*```/
/** Một dòng là công thức khối: `$$…$$` hoặc `\[…\]`. */
const MATH_LINE = /^\s*(?:\$\$(.+)\$\$|\\\[(.+)\\\])\s*$/
/** Dòng mở/đóng công thức khối nhiều dòng. */
const isMathFence = (line: string) => ['$$', '\\[', '\\]'].includes(line.trim())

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
    const single = MATH_LINE.exec(line)
    if (single) {
      blocks.push({ kind: 'math', tex: (single[1] ?? single[2]!).trim() })
      i++
      continue
    }
    // `\]` đứng một mình khi không có khối đang mở: coi là chữ thường.
    if (isMathFence(line) && line.trim() !== '\\]') {
      const body: string[] = []
      let j = i + 1
      while (j < lines.length && !isMathFence(lines[j]!)) body.push(lines[j++]!)
      if (j < lines.length) {
        blocks.push({ kind: 'math', tex: body.join('\n').trim() })
        i = j + 1
      } else {
        // Chưa đóng (đang stream): hiện như chữ, chờ dấu đóng.
        if (body.length > 0) blocks.push({ kind: 'p', lines: body })
        i = lines.length
      }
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
      !MATH_LINE.test(lines[i]!) &&
      !isMathFence(lines[i]!) &&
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
  | { kind: 'math'; tex: string }

/**
 * Nhóm 5 bắt URL chỉ để giữ nguyên nó thành chữ (không link, không tách `[n]` bên trong). Nhóm 6 `\(…\)`, nhóm 7
 * `$…$`: không mở bằng khoảng trắng, không đóng sau khoảng trắng, không có chữ số ngay sau `$` đóng (tránh "$5 và $10").
 */
const TOKEN =
  /(`[^`\n]+`)|(\*\*[^*\n]+?\*\*)|(\[(\d{1,2})\])|((?:https?|ftp|javascript|data):[^\s<>"']+)|\\\((.+?)\\\)|(?<![\\$])\$(?![\s$])([^$\n]+?)(?<!\s)\$(?!\d)/gi

export function parseInline(text: string): Inline[] {
  const out: Inline[] = []
  let last = 0
  for (const m of text.matchAll(TOKEN)) {
    const at = m.index
    if (at > last) pushText(out, prettyTimes(text.slice(last, at)))
    if (m[1]) out.push({ kind: 'code', text: m[1].slice(1, -1) })
    else if (m[2]) out.push({ kind: 'strong', children: parseInline(m[2].slice(2, -2)) })
    else if (m[3]) out.push({ kind: 'cite', index: Number(m[4]) })
    else if (m[5]) pushText(out, m[5])
    else out.push({ kind: 'math', tex: (m[6] ?? m[7]!).trim() })
    last = at + m[0].length
  }
  if (last < text.length) pushText(out, prettyTimes(text.slice(last)))
  return out
}

/**
 * Đợt 21: phép nhân viết kiểu lập trình (`(x + y) * 2`) hiện thành `×`, giống app (`prettyMath`). Chỉ đổi lúc hiển
 * thị, câu trả lời gốc giữ nguyên. Có cách hai bên: vế trái chữ/số/ngoặc đóng/số mũ, vế phải chữ/số/ngoặc mở/dấu
 * trừ/căn. Viết liền chỉ khi vế trái là số hoặc ngoặc đóng (`2*3`, `(a+b)*(a-b)`). `**`, `*` đầu dòng, URL, mã và
 * công thức LaTeX giữ nguyên (URL/mã/công thức không đi qua hàm này).
 */
const TIMES_SPACED = /([\p{L}\d)\]⁰¹²³⁴⁵⁶⁷⁸⁹₀₁₂₃₄₅₆₇₈₉]) +\*(?!\*) +(?=[\p{L}\d([√\-−])/gu
const TIMES_TIGHT = /([\d)\]⁰¹²³⁴⁵⁶⁷⁸⁹])(?<!\*)\*(?!\*)(?=[\p{L}\d([√])/gu

export function prettyTimes(text: string): string {
  if (!text.includes('*')) return text
  return text.replace(TIMES_SPACED, '$1 × ').replace(TIMES_TIGHT, '$1×')
}

/** Gộp chữ liền kề (URL nằm giữa câu ⇒ một node chữ duy nhất). */
function pushText(out: Inline[], text: string) {
  const prev = out[out.length - 1]
  if (prev?.kind === 'text') prev.text += text
  else out.push({ kind: 'text', text })
}
