import { describe, expect, it } from 'vitest'

import { aiStatus, document } from '@/test/fixtures/ai'

import { checkDocumentFile, parseAssistantEvent } from './api'
import { encodeWav, mixToMono } from './audio/wav'
import { pageLabel, usedIndices } from './citations'
import { parseBlocks, parseInline, prettyTimes } from './markdown'
import { failedReason, quotaState } from './rules'
import { pairTurns } from './thread'

describe('markdown tối giản', () => {
  it('tách đoạn, danh sách, khối code', () => {
    const blocks = parseBlocks('Mở đầu\ndòng 2\n\n- một\n- hai\n\n1. a\n2. b\n\n```\nx = 1\n```')
    expect(blocks.map((b) => b.kind)).toEqual(['p', 'ul', 'ol', 'code'])
    expect(blocks[0]).toEqual({ kind: 'p', lines: ['Mở đầu', 'dòng 2'] })
    expect(blocks[3]).toEqual({ kind: 'code', text: 'x = 1' })
  })

  it('inline: đậm, code, trích dẫn; HTML giữ nguyên là chữ', () => {
    expect(parseInline('**đậm** và `f(x)` [1]')).toEqual([
      { kind: 'strong', children: [{ kind: 'text', text: 'đậm' }] },
      { kind: 'text', text: ' và ' },
      { kind: 'code', text: 'f(x)' },
      { kind: 'text', text: ' ' },
      { kind: 'cite', index: 1 },
    ])
    const html = parseInline('<img src=x onerror="alert(1)">')
    expect(html).toEqual([{ kind: 'text', text: '<img src=x onerror="alert(1)">' }])
  })

  it('URL trong câu trả lời là chữ thường, không thành link (M1)', () => {
    expect(parseInline('xem https://vi.wikipedia.org/wiki/Đạo_hàm.')).toEqual([
      { kind: 'text', text: 'xem https://vi.wikipedia.org/wiki/Đạo_hàm.' },
    ])
    // `[1]`/`**` nằm trong URL không bị hiểu thành trích dẫn hay chữ đậm.
    expect(parseInline('https://lua-dao.vn/a[1]**b** [2]')).toEqual([
      { kind: 'text', text: 'https://lua-dao.vn/a[1]**b** ' },
      { kind: 'cite', index: 2 },
    ])
    expect(parseInline('javascript:alert(1)')).toEqual([
      { kind: 'text', text: 'javascript:alert(1)' },
    ])
  })

  it('Đợt 21: dấu * làm phép nhân hiện thành ×, chỉ lúc hiển thị', () => {
    expect(prettyTimes('Điều kiện: (x + y) * 2 = 30')).toBe('Điều kiện: (x + y) × 2 = 30')
    expect(prettyTimes('6 * 9 = 54, a * b, x² * 3, 2 * -3')).toBe(
      '6 × 9 = 54, a × b, x² × 3, 2 × -3',
    )
    expect(prettyTimes('2*3 và 3*x và (a+b)*(a-b)')).toBe('2×3 và 3×x và (a+b)×(a-b)')
    for (const s of [
      '* gạch đầu dòng',
      '**in đậm**',
      'a**b',
      'Lưu ý *',
      'mật khẩu a*b',
      'ghi chú (*) ở dưới',
      '5 ** 2',
    ])
      expect(prettyTimes(s)).toBe(s)
  })

  it('Đợt 21: trong câu trả lời, × chỉ ở phần chữ; đậm, mã, URL, công thức giữ nguyên', () => {
    expect(
      parseInline('**Chu vi:** (x + y) * 2 = 30, mã `a * b`, $2 * 3$, https://x.vn/1*2'),
    ).toEqual([
      { kind: 'strong', children: [{ kind: 'text', text: 'Chu vi:' }] },
      { kind: 'text', text: ' (x + y) × 2 = 30, mã ' },
      { kind: 'code', text: 'a * b' },
      { kind: 'text', text: ', ' },
      { kind: 'math', tex: '2 * 3' },
      { kind: 'text', text: ', https://x.vn/1*2' },
    ])
  })
})

describe('wav', () => {
  it('header RIFF/WAVE PCM16 16 kHz mono và dữ liệu kẹp [-1, 1]', () => {
    const buf = encodeWav(new Float32Array([0, 1, -1, 2]))
    const v = new DataView(buf)
    const ascii = (o: number) => String.fromCharCode(...new Uint8Array(buf, o, 4))
    expect(ascii(0)).toBe('RIFF')
    expect(v.getUint32(4, true)).toBe(36 + 8)
    expect(ascii(8)).toBe('WAVE')
    expect(ascii(12)).toBe('fmt ')
    expect(v.getUint16(20, true)).toBe(1) // PCM
    expect(v.getUint16(22, true)).toBe(1) // mono
    expect(v.getUint32(24, true)).toBe(16000)
    expect(v.getUint32(28, true)).toBe(32000)
    expect(v.getUint16(32, true)).toBe(2)
    expect(v.getUint16(34, true)).toBe(16)
    expect(ascii(36)).toBe('data')
    expect(v.getUint32(40, true)).toBe(8)
    expect([0, 1, 2, 3].map((i) => v.getInt16(44 + i * 2, true))).toEqual([0, 32767, -32768, 32767])
  })

  it('trộn stereo thành mono', () => {
    expect([...mixToMono([new Float32Array([1, 0]), new Float32Array([0, 0])])]).toEqual([0.5, 0])
  })
})

describe('sự kiện SSE', () => {
  it('đọc meta, citations, delta, done, error, moderated; sự kiện lạ bỏ qua', () => {
    expect(
      parseAssistantEvent('meta', '{"mode":"Hint","grounded":true,"assistantMessageId":"a"}'),
    ).toMatchObject({
      type: 'meta',
      mode: 'Hint',
      grounded: true,
      assistantMessageId: 'a',
    })
    expect(
      parseAssistantEvent(
        'citations',
        '{"items":[{"index":1,"documentId":"d","chunkId":"c","title":"t.pdf","page":3,"snippet":"s"}]}',
      ),
    ).toEqual({
      type: 'citations',
      items: [{ index: 1, documentId: 'd', chunkId: 'c', title: 't.pdf', page: 3, snippet: 's' }],
    })
    expect(parseAssistantEvent('delta', '{"text":"x"}')).toEqual({ type: 'delta', text: 'x' })
    expect(parseAssistantEvent('done', '{"finishReason":"stop","citationsUsed":[1]}')).toEqual({
      type: 'done',
      finishReason: 'stop',
      citationsUsed: [1],
    })
    expect(parseAssistantEvent('error', '{"code":"ai.timeout"}')).toEqual({
      type: 'error',
      code: 'ai.timeout',
    })
    expect(parseAssistantEvent('moderated', '{"replacement":"r"}')).toEqual({
      type: 'moderated',
      replacement: 'r',
    })
    expect(parseAssistantEvent('lạ', '{}')).toBeNull()
    expect(parseAssistantEvent('delta', 'không phải json')).toBeNull()
  })
})

describe('quy tắc', () => {
  it('hạn mức: còn, sắp hết (≤ 10%), hết lượt hoặc hết token', () => {
    expect(quotaState(aiStatus())).toMatchObject({
      remaining: 72,
      limit: 80,
      low: false,
      exhausted: false,
    })
    expect(quotaState(aiStatus({}, { chatRemaining: 8 }))).toMatchObject({
      low: true,
      exhausted: false,
    })
    expect(quotaState(aiStatus({}, { chatRemaining: 0 })).exhausted).toBe(true)
    expect(quotaState(aiStatus({}, { outputTokensRemaining: 0 })).exhausted).toBe(true)
  })

  it('tài liệu lỗi có câu dễ hiểu theo mã', () => {
    expect(failedReason(document({ status: 'Failed', errorCode: 'ai.document_no_text' }))).toMatch(
      /ảnh chụp/,
    )
    expect(failedReason(document({ status: 'Failed', errorCode: 'lạ' }))).toBe(
      'Không xử lý được tài liệu này.',
    )
  })

  it('kiểm tệp ở client: đuôi và cỡ', () => {
    expect(checkDocumentFile(new File(['x'], 'a.pdf'))).toBeNull()
    expect(checkDocumentFile(new File(['x'], 'a.exe'))).toBe('invalidType')
    const big = new File([new Uint8Array(10 * 1024 * 1024 + 1)], 'b.docx')
    expect(checkDocumentFile(big)).toBe('tooLarge')
  })

  it('trích dẫn: nhãn trang/mục và chỉ số được dùng', () => {
    const base = { index: 1, documentId: 'd', chunkId: 'c', page: 3 }
    expect(pageLabel({ ...base, title: 'a.pdf' }, 'short')).toBe('tr. 3')
    expect(pageLabel({ ...base, title: 'b.docx' }, 'long')).toBe('Mục 3')
    expect(pageLabel({ ...base, page: null, title: 'ghi chú' }, 'long')).toBe('Ghi chú')
    expect(usedIndices('a [2] b [1] c [2]')).toEqual([2, 1])
  })

  it('ghép tin user + assistant thành lượt', () => {
    const msg = (id: string, role: 'User' | 'Assistant') => ({
      id,
      role,
      mode: 'Hint' as const,
      content: id,
      status: 'Completed' as const,
      citations: [],
      promptVersion: null,
      model: null,
      ttftMs: null,
      createdAt: '2026-11-11T00:00:00Z',
    })
    const turns = pairTurns([msg('q1', 'User'), msg('a1', 'Assistant'), msg('q2', 'User')])
    expect(turns.map((t) => [t.question, t.answer?.id])).toEqual([
      ['q1', 'a1'],
      ['q2', undefined],
    ])
  })
})
