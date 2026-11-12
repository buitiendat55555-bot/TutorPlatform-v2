/**
 * Bộ đọc Server-Sent Events tự viết (phase-7 A4): `EventSource` không gửi được `POST` + header
 * `Authorization`, còn `@microsoft/fetch-event-source` đã ngừng cập nhật. Theo đặc tả HTML
 * "event stream interpretation": dòng tách bởi `\n`, `\r\n` hoặc `\r`; dòng bắt đầu `:` là comment
 * (`: ping`); dòng trống kết thúc một sự kiện; nhiều dòng `data:` nối bằng `\n`.
 */
export interface SseMessage {
  /** Tên sự kiện (`event:`), mặc định `message`. */
  event: string
  data: string
  /** `id:` của sự kiện gần nhất (rỗng nếu server không gửi). */
  id: string
}

/** Bộ tách sự kiện theo luồng chữ đã giải mã; gọi `push` cho từng mảnh, `flush` khi luồng đóng. */
export class SseParser {
  private buffer = ''
  private event = ''
  private data: string[] = []
  private lastId = ''
  /** Mảnh trước kết thúc bằng `\r`: nếu mảnh sau mở đầu bằng `\n` thì đó là cùng một `\r\n`. */
  private pendingCr = false

  push(chunk: string): SseMessage[] {
    let text = chunk
    if (this.pendingCr && text.startsWith('\n')) text = text.slice(1)
    this.pendingCr = false
    this.buffer += text

    const out: SseMessage[] = []
    let start = 0
    for (let i = 0; i < this.buffer.length; i++) {
      const ch = this.buffer[i]
      if (ch !== '\n' && ch !== '\r') continue
      const line = this.buffer.slice(start, i)
      if (ch === '\r') {
        if (i + 1 < this.buffer.length) {
          if (this.buffer[i + 1] === '\n') i++
        } else {
          this.pendingCr = true
        }
      }
      start = i + 1
      const message = this.line(line)
      if (message) out.push(message)
    }
    this.buffer = this.buffer.slice(start)
    return out
  }

  /** Luồng đóng: đặc tả bỏ sự kiện chưa có dòng trống kết thúc. */
  flush(): SseMessage[] {
    this.buffer = ''
    this.event = ''
    this.data = []
    return []
  }

  private line(line: string): SseMessage | null {
    if (line === '') {
      if (this.data.length === 0) {
        this.event = ''
        return null
      }
      const message = {
        event: this.event || 'message',
        data: this.data.join('\n'),
        id: this.lastId,
      }
      this.event = ''
      this.data = []
      return message
    }
    if (line.startsWith(':')) return null
    const colon = line.indexOf(':')
    const field = colon === -1 ? line : line.slice(0, colon)
    let value = colon === -1 ? '' : line.slice(colon + 1)
    if (value.startsWith(' ')) value = value.slice(1)
    switch (field) {
      case 'event':
        this.event = value
        break
      case 'data':
        this.data.push(value)
        break
      case 'id':
        if (!value.includes('\0')) this.lastId = value
        break
      default:
        // `retry` và trường lạ: bỏ qua (client không tự kết nối lại — một câu hỏi một luồng).
        break
    }
    return null
  }
}

/**
 * Đọc thân response `text/event-stream` thành chuỗi sự kiện. `TextDecoder` ở chế độ `stream` giữ
 * byte dở của ký tự UTF-8 bị cắt giữa hai mảnh mạng (chữ tiếng Việt 2–3 byte).
 * `signal` bị huỷ khi đang chờ `read()` ⇒ huỷ luồng ngay (read trả `done`), không phụ thuộc việc
 * fetch có tự làm `read()` reject hay không.
 */
export async function* readSse(
  body: ReadableStream<Uint8Array>,
  signal?: AbortSignal,
): AsyncGenerator<SseMessage> {
  const reader = body.getReader()
  const onAbort = () => void reader.cancel().catch(() => {})
  if (signal?.aborted) onAbort()
  else signal?.addEventListener('abort', onAbort, { once: true })
  const decoder = new TextDecoder('utf-8')
  const parser = new SseParser()
  try {
    while (true) {
      const { value, done } = await reader.read()
      if (done) {
        const tail = decoder.decode()
        if (tail) yield* parser.push(tail)
        parser.flush()
        return
      }
      yield* parser.push(decoder.decode(value, { stream: true }))
    }
  } finally {
    signal?.removeEventListener('abort', onAbort)
    // Bên gọi dừng sớm (break/abort) ⇒ `cancel` để thật sự đóng kết nối (releaseLock một mình chỉ
    // nhả khoá, luồng vẫn mở và server tiếp tục sinh). Luồng đã đóng/lỗi ⇒ cancel no-op hoặc reject,
    // nuốt lỗi để không che lỗi gốc.
    await reader.cancel().catch(() => {})
    reader.releaseLock()
  }
}
