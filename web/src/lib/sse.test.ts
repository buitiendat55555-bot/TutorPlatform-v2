import { describe, expect, it, vi } from 'vitest'

import { readSse, SseParser, type SseMessage } from './sse'

function streamOf(chunks: (string | Uint8Array)[]): ReadableStream<Uint8Array> {
  const encoder = new TextEncoder()
  return new ReadableStream({
    start(controller) {
      for (const c of chunks) controller.enqueue(typeof c === 'string' ? encoder.encode(c) : c)
      controller.close()
    },
  })
}

async function collect(body: ReadableStream<Uint8Array>): Promise<SseMessage[]> {
  const out: SseMessage[] = []
  for await (const m of readSse(body)) out.push(m)
  return out
}

describe('SseParser', () => {
  it('tách sự kiện có id, event, data', () => {
    const p = new SseParser()
    const out = p.push(
      'id: 1\nevent: meta\ndata: {"a":1}\n\nid: 2\nevent: delta\ndata: {"text":"x"}\n\n',
    )
    expect(out).toEqual([
      { id: '1', event: 'meta', data: '{"a":1}' },
      { id: '2', event: 'delta', data: '{"text":"x"}' },
    ])
  })

  it('một sự kiện cắt qua nhiều mảnh mạng', () => {
    const p = new SseParser()
    expect(p.push('event: del')).toEqual([])
    expect(p.push('ta\ndata: {"te')).toEqual([])
    expect(p.push('xt":"ab"}\n')).toEqual([])
    expect(p.push('\n')).toEqual([{ id: '', event: 'delta', data: '{"text":"ab"}' }])
  })

  it('chấp nhận \\r\\n và \\r, kể cả \\r\\n bị cắt giữa hai mảnh', () => {
    const p = new SseParser()
    const a = p.push('event: a\r\ndata: 1\r\n\r\nevent: b\rdata: 2\r')
    expect(a).toEqual([{ id: '', event: 'a', data: '1' }])
    const b = p.push('\n\r\n')
    expect(b).toEqual([{ id: '', event: 'b', data: '2' }])
  })

  it('bỏ comment `: ping` và trường lạ; data nhiều dòng nối bằng \\n', () => {
    const p = new SseParser()
    const out = p.push(': ping\n\nretry: 10\nfoo: bar\ndata: dòng 1\ndata: dòng 2\n\n')
    expect(out).toEqual([{ id: '', event: 'message', data: 'dòng 1\ndòng 2' }])
  })

  it('bỏ sự kiện dở khi luồng đóng không có dòng trống', () => {
    const p = new SseParser()
    expect(p.push('event: done\ndata: {}')).toEqual([])
    expect(p.flush()).toEqual([])
  })
})

describe('readSse', () => {
  it('giữ ký tự UTF-8 bị cắt giữa hai mảnh byte', async () => {
    const bytes = new TextEncoder().encode('event: delta\ndata: {"text":"Đạo hàm"}\n\n')
    // Cắt ngay giữa ký tự "Đ" (2 byte) và "ạ" (3 byte).
    const at = bytes.indexOf(0xc4) + 1
    const out = await collect(
      streamOf([bytes.slice(0, at), bytes.slice(at, at + 2), bytes.slice(at + 2)]),
    )
    expect(out).toHaveLength(1)
    expect(JSON.parse(out[0]!.data)).toEqual({ text: 'Đạo hàm' })
  })

  it('đọc nhiều sự kiện và comment xen kẽ', async () => {
    const out = await collect(
      streamOf([
        ': ping\n\n',
        'id: 1\nevent: meta\ndata: {}\n',
        '\n: ping\n\nid: 2\nevent: done\ndata: {}\n\n',
      ]),
    )
    expect(out.map((m) => m.event)).toEqual(['meta', 'done'])
    expect(out[1]!.id).toBe('2')
  })

  it('bên gọi dừng sớm ⇒ huỷ luồng nguồn (đóng kết nối), không chỉ nhả khoá (T8)', async () => {
    const cancel = vi.fn()
    const encoder = new TextEncoder()
    const body = new ReadableStream<Uint8Array>({
      start(controller) {
        controller.enqueue(encoder.encode('event: delta\ndata: {}\n\n'))
        // Không close: server vẫn đang sinh.
      },
      cancel,
    })
    for await (const m of readSse(body)) {
      expect(m.event).toBe('delta')
      break
    }
    expect(cancel).toHaveBeenCalledOnce()
    expect(body.locked).toBe(false)
  })

  it('signal bị huỷ khi đang chờ read() ⇒ huỷ luồng và kết thúc vòng lặp (T8)', async () => {
    const cancel = vi.fn()
    const body = new ReadableStream<Uint8Array>({ cancel })
    const controller = new AbortController()
    const reading = (async () => {
      const out: SseMessage[] = []
      for await (const m of readSse(body, controller.signal)) out.push(m)
      return out
    })()
    controller.abort()
    await expect(reading).resolves.toEqual([])
    expect(cancel).toHaveBeenCalled()
  })

  it('luồng đọc lỗi ⇒ giữ lỗi gốc dù cancel cũng lỗi', async () => {
    const body = new ReadableStream<Uint8Array>({
      pull() {
        throw new Error('mạng đứt')
      },
    })
    await expect(collect(body)).rejects.toThrow('mạng đứt')
  })
})
