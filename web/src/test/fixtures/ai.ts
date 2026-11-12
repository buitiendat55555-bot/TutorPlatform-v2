import { http, HttpResponse } from 'msw'

import type { components } from '@/api/generated/schema'
import { apiUrl, server } from '@/test/msw'

type S = components['schemas']

export const CONV_ID = '77777777-7777-4777-8777-777777777777'
export const DOC_ID = '88888888-8888-4888-8888-888888888888'
export const CHUNK_ID = '99999999-9999-4999-8999-999999999999'

export function aiStatus(
  overrides: Partial<S['AiStatusDto']> = {},
  quota: Partial<S['AiQuotaDto']> = {},
): S['AiStatusDto'] {
  return {
    available: true,
    enabled: true,
    chat: true,
    embeddings: true,
    speech: true,
    model: 'qwen2.5:7b-instruct',
    local: true,
    quota: {
      chatLimit: 80,
      chatRemaining: 72,
      generateLimit: 20,
      generateRemaining: 20,
      transcribeLimit: 40,
      transcribeRemaining: 40,
      outputTokenLimit: 60000,
      outputTokensRemaining: 58000,
      resetsAt: '2026-11-11T17:00:00Z',
      ...quota,
    },
    ...overrides,
  }
}

export function conversation(
  overrides: Partial<S['AiConversationDto']> = {},
): S['AiConversationDto'] {
  return {
    id: CONV_ID,
    title: 'Đạo hàm cơ bản',
    subjectId: null,
    bookingId: null,
    messageCount: 0,
    createdAt: new Date().toISOString(),
    lastMessageAt: new Date().toISOString(),
    ...overrides,
  }
}

export function document(
  overrides: Partial<S['LearningDocumentDto']> = {},
): S['LearningDocumentDto'] {
  return {
    id: DOC_ID,
    title: 'dao-ham-co-ban.pdf',
    kind: 'Pdf',
    status: 'Ready',
    errorCode: null,
    fileName: 'dao-ham-co-ban.pdf',
    sizeBytes: 120_000,
    pageCount: 8,
    chunkCount: 14,
    bookingId: null,
    isMine: true,
    canDelete: true,
    createdAt: '2026-11-10T10:00:00Z',
    processedAt: '2026-11-10T10:01:00Z',
    ...overrides,
  }
}

const paged = <T>(items: T[]) => ({
  items,
  page: 1,
  pageSize: 50,
  totalCount: items.length,
  totalPages: 1,
})

/** Handler mặc định cho trang trợ giảng: trạng thái, danh sách hội thoại, tin nhắn, tài liệu. */
export function mockAiBasics(
  options: {
    status?: S['AiStatusDto']
    conversations?: S['AiConversationDto'][]
    messages?: S['AiMessageDto'][]
    documents?: S['LearningDocumentDto'][]
  } = {},
) {
  server.use(
    http.get(apiUrl('/api/ai/status'), () => HttpResponse.json(options.status ?? aiStatus())),
    http.get(apiUrl('/api/ai/conversations'), () =>
      HttpResponse.json(paged(options.conversations ?? [conversation()])),
    ),
    http.get(apiUrl('/api/ai/conversations/:id/messages'), () =>
      HttpResponse.json({ items: options.messages ?? [], nextBefore: null }),
    ),
    http.get(apiUrl('/api/ai/documents'), () =>
      HttpResponse.json(paged(options.documents ?? [document()])),
    ),
  )
}

/** Luồng SSE điều khiển được từ test: `send(event, data)`, `close()`; biết khi client huỷ. */
export function controlledSse() {
  const encoder = new TextEncoder()
  let controller!: ReadableStreamDefaultController<Uint8Array>
  let id = 0
  const state = { cancelled: false }
  const stream = new ReadableStream<Uint8Array>({
    start(c) {
      controller = c
    },
    cancel() {
      state.cancelled = true
    },
  })
  return {
    stream,
    state,
    send(event: string, data: unknown) {
      id += 1
      controller.enqueue(
        encoder.encode(`id: ${id}\nevent: ${event}\ndata: ${JSON.stringify(data)}\n\n`),
      )
    },
    raw(text: string) {
      controller.enqueue(encoder.encode(text))
    },
    close() {
      controller.close()
    },
    response() {
      return new HttpResponse(stream, {
        headers: { 'Content-Type': 'text/event-stream; charset=utf-8' },
      })
    },
  }
}
