import { QueryClient } from '@tanstack/react-query'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'

import { message } from '@/test/fixtures/chat'

import { validateAttachment } from './attachments'
import { linkify, safeHttpUrl } from './linkify'
import { chatKeys, flattenMessages, insertMessage, type MessagePages } from './queries'
import { createTypingNotifier, TYPING_IDLE_MS, TYPING_INTERVAL_MS } from './typing'

describe('linkify', () => {
  it('chỉ nhận http/https, trả dấu câu cuối về phần chữ', () => {
    expect(linkify('Xem https://vidu.vn/de-thi.pdf.')).toEqual([
      { type: 'text', text: 'Xem ' },
      { type: 'link', text: 'https://vidu.vn/de-thi.pdf', href: 'https://vidu.vn/de-thi.pdf' },
      { type: 'text', text: '.' },
    ])
    expect(linkify('javascript:alert(1) và data:text/html,x')).toEqual([
      { type: 'text', text: 'javascript:alert(1) và data:text/html,x' },
    ])
    expect(safeHttpUrl('javascript:alert(1)')).toBeNull()
    expect(safeHttpUrl('http://a.vn')).toBe('http://a.vn/')
  })
})

describe('typing throttle', () => {
  beforeEach(() => vi.useFakeTimers())
  afterEach(() => vi.useRealTimers())

  it('"đang gõ" tối đa 1 lần/2 giây; ngừng 3 giây ⇒ "ngừng gõ"', () => {
    const sent: boolean[] = []
    const n = createTypingNotifier((v) => sent.push(v))
    for (let i = 0; i < 10; i++) {
      n.input()
      vi.advanceTimersByTime(150)
    }
    expect(sent).toEqual([true])
    vi.advanceTimersByTime(TYPING_INTERVAL_MS)
    n.input()
    expect(sent).toEqual([true, true])
    vi.advanceTimersByTime(TYPING_IDLE_MS)
    expect(sent).toEqual([true, true, false])
  })

  it('gửi tin ⇒ "ngừng gõ" ngay; chưa gõ thì không gửi gì', () => {
    const sent: boolean[] = []
    const n = createTypingNotifier((v) => sent.push(v))
    n.stop()
    expect(sent).toEqual([])
    n.input()
    n.stop()
    expect(sent).toEqual([true, false])
    n.input()
    expect(sent).toEqual([true, false, true])
  })
})

describe('cache tin nhắn', () => {
  function pages(...items: ReturnType<typeof message>[][]): MessagePages {
    return {
      pages: items.map((i) => ({ items: i, hasMore: false, nextBefore: null })),
      pageParams: items.map(() => undefined),
    }
  }

  it('sắp theo sentAt tăng dần và bỏ trùng id', () => {
    const data = pages(
      [message({ id: 'b', sentAt: '2026-11-11T12:05:00Z' }), message({ id: 'a' })],
      [message({ id: 'a' })],
    )
    expect(flattenMessages(data).map((m) => m.id)).toEqual(['a', 'b'])
  })

  it('chèn tin qua hub theo sentAt (kể cả commit muộn), không chèn trùng', () => {
    const qc = new QueryClient()
    const key = chatKeys.messages(message().conversationId)
    qc.setQueryData(key, pages([message({ id: 'new', sentAt: '2026-11-11T12:10:00Z' }), message()]))
    insertMessage(qc, message({ id: 'late', sentAt: '2026-11-11T12:05:00Z' }))
    insertMessage(qc, message({ id: 'late', sentAt: '2026-11-11T12:05:00Z' }))
    expect(flattenMessages(qc.getQueryData(key)).map((m) => m.id)).toEqual(['m1', 'late', 'new'])
  })
})

describe('đính kèm', () => {
  it('chặn loại tệp lạ và tệp > 10 MB phía client', () => {
    expect(validateAttachment(new File(['x'], 'a.exe'))).toMatch(/Chỉ gửi được/)
    const big = new File(['x'], 'a.pdf')
    Object.defineProperty(big, 'size', { value: 11 * 1024 * 1024 })
    expect(validateAttachment(big)).toBe('Tệp vượt quá 10 MB.')
    expect(validateAttachment(new File(['x'], 'anh.PNG'))).toBeNull()
  })
})
