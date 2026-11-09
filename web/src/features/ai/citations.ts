import { format, strings } from '@/lib/i18n/vi'

/** Trích dẫn dùng trong UI (từ sự kiện `citations` hoặc bản lưu `AiMessageCitationDto`). */
export interface CitationRef {
  index: number
  documentId: string
  chunkId: string
  title: string
  page: number | null
}

const c = strings.ai

/** DOCX không có trang cố định: "trang" là số mục ⇒ hiển thị "§n" / "Mục n" (hợp đồng §6). */
export function isSectionBased(title: string) {
  return /\.docx$/i.test(title.trim())
}

export function pageLabel(citation: CitationRef, style: 'short' | 'long'): string {
  if (citation.page === null || Number.isNaN(citation.page))
    return style === 'long' ? c.citation.noPage : ''
  const section = isSectionBased(citation.title)
  if (style === 'long')
    return format(section ? c.citation.section : c.citation.page, { page: citation.page })
  return format(section ? c.answer.section : c.answer.page, { page: citation.page })
}

/** Các chỉ số `[n]` xuất hiện trong văn bản (theo thứ tự xuất hiện, không trùng). */
export function usedIndices(text: string): number[] {
  const seen = new Set<number>()
  for (const m of text.matchAll(/\[(\d{1,2})\]/g)) seen.add(Number(m[1]))
  return [...seen]
}

export function toCitationRefs(
  items: {
    index: number | string
    documentId: string
    chunkId: string
    title: string
    page?: number | string | null
  }[],
): CitationRef[] {
  return items.map((i) => ({
    index: Number(i.index),
    documentId: i.documentId,
    chunkId: i.chunkId,
    title: i.title,
    page: i.page === null || i.page === undefined ? null : Number(i.page),
  }))
}
