import { api, API_BASE_URL, apiFetch } from '@/api/client'
import type { components } from '@/api/generated/schema'
import { readSse } from '@/lib/sse'

type S = components['schemas']

export type AiMode = S['AiMode']
export type AiStatus = S['AiStatusDto']
export type AiConversation = S['AiConversationDto']
export type AiMessage = S['AiMessageDto']
export type AiMessagePage = S['AiMessagePageDto']
export type AiMessageCitation = S['AiMessageCitationDto']
export type LearningDocument = S['LearningDocumentDto']
export type DocumentChunk = S['DocumentChunkDto']
export type StudyItem = S['StudyItemDto']
export type StudyItemSummary = S['StudyItemSummaryDto']
export type StudyItemKind = S['StudyItemKind']
export type QuizAttempt = S['QuizAttemptDto']
export type QuizQuestion = S['QuizQuestionViewDto']
export type Flashcard = S['FlashcardDto']
export type Summary = S['SummaryDto']
export type StudyPlan = S['StudyPlanDto']
export type TutorRecommendations = S['TutorRecommendationsDto']
export type TutorNeedFilters = S['TutorNeedFiltersDto']
export type Difficulty = 'Easy' | 'Medium' | 'Hard'

export const AI_MODES: readonly AiMode[] = ['Hint', 'Explain', 'Answer']

/** Trích dẫn trong sự kiện `citations` (hợp đồng §3.2) — có thêm `snippet` so với bản lưu. */
export interface StreamCitation {
  index: number
  documentId: string
  chunkId: string
  title: string
  page: number | null
  snippet?: string
}

/** Sự kiện luồng trả lời đã đọc thành kiểu (thứ tự: meta → citations → delta… → kết thúc). */
export type AssistantEvent =
  | {
      type: 'meta'
      conversationId?: string
      userMessageId?: string
      assistantMessageId?: string
      mode: AiMode
      grounded: boolean
    }
  | { type: 'citations'; items: StreamCitation[] }
  | { type: 'delta'; text: string }
  | { type: 'done'; finishReason: string; citationsUsed: number[] }
  | { type: 'error'; code: string }
  | { type: 'moderated'; replacement: string }

export interface SendAssistantBody {
  content: string
  mode: AiMode
  documentIds?: string[]
}

function toCitation(raw: Record<string, unknown>): StreamCitation {
  const page = raw.page
  return {
    index: Number(raw.index),
    documentId: String(raw.documentId ?? ''),
    chunkId: String(raw.chunkId ?? ''),
    title: String(raw.title ?? ''),
    page: page === null || page === undefined ? null : Number(page),
    snippet: typeof raw.snippet === 'string' ? raw.snippet : undefined,
  }
}

/** Đổi một sự kiện SSE thô thành `AssistantEvent`; sự kiện lạ ⇒ `null` (bỏ qua, tương thích tiến). */
export function parseAssistantEvent(event: string, data: string): AssistantEvent | null {
  let json: Record<string, unknown>
  try {
    json = JSON.parse(data) as Record<string, unknown>
  } catch {
    return null
  }
  switch (event) {
    case 'meta':
      return {
        type: 'meta',
        conversationId: json.conversationId as string | undefined,
        userMessageId: json.userMessageId as string | undefined,
        assistantMessageId: json.assistantMessageId as string | undefined,
        mode: (json.mode as AiMode) ?? 'Hint',
        grounded: Boolean(json.grounded),
      }
    case 'citations':
      return {
        type: 'citations',
        items: Array.isArray(json.items)
          ? (json.items as Record<string, unknown>[]).map(toCitation)
          : [],
      }
    case 'delta':
      return { type: 'delta', text: typeof json.text === 'string' ? json.text : '' }
    case 'done':
      return {
        type: 'done',
        finishReason: String(json.finishReason ?? 'stop'),
        citationsUsed: Array.isArray(json.citationsUsed) ? json.citationsUsed.map(Number) : [],
      }
    case 'error':
      return { type: 'error', code: String(json.code ?? 'ai.internal') }
    case 'moderated':
      return { type: 'moderated', replacement: String(json.replacement ?? '') }
    default:
      return null
  }
}

/**
 * Gửi câu hỏi và đọc luồng SSE (phase-7 A4). Đi qua `apiFetch` nên tự gắn Bearer, refresh khi 401
 * và ném `ApiError` (ProblemDetails) cho lỗi trước khi mở luồng (400/404/409/429/503).
 */
export async function* streamAssistantMessage(
  conversationId: string,
  body: SendAssistantBody,
  signal: AbortSignal,
): AsyncGenerator<AssistantEvent> {
  const request = new Request(
    `${API_BASE_URL}/api/ai/conversations/${encodeURIComponent(conversationId)}/messages`,
    {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', Accept: 'text/event-stream' },
      body: JSON.stringify(body),
      signal,
    },
  )
  const response = await apiFetch(request)
  if (!response.body) return
  for await (const message of readSse(response.body, signal)) {
    const event = parseAssistantEvent(message.event, message.data)
    if (event) yield event
  }
}

export async function createConversation(body: {
  title?: string | null
  bookingId?: string | null
  subjectId?: string | null
}): Promise<AiConversation> {
  const { data } = await api.POST('/api/ai/conversations', {
    body: {
      title: body.title ?? null,
      bookingId: body.bookingId ?? null,
      subjectId: body.subjectId ?? null,
    },
  })
  return data!
}

export async function transcribeAudio(wav: Blob): Promise<{ text: string; durationMs: number }> {
  const form = new FormData()
  form.append('file', new File([wav], 'cau-hoi.wav', { type: 'audio/wav' }))
  const { data } = await api.POST('/api/ai/transcriptions', {
    // openapi-fetch gửi nguyên FormData (trình duyệt tự đặt boundary multipart).
    body: form as unknown as { file?: string },
  })
  return { text: data!.text, durationMs: Number(data!.durationMs) }
}

/** Đuôi tệp nhận được (hợp đồng §6) — server kiểm lại bằng magic bytes. */
export const DOCUMENT_EXTENSIONS = ['.pdf', '.docx', '.md', '.txt'] as const
export const DOCUMENT_MAX_BYTES = 10 * 1024 * 1024

export type DocumentFileProblem = 'invalidType' | 'tooLarge' | null

export function checkDocumentFile(file: File): DocumentFileProblem {
  const name = file.name.toLowerCase()
  if (!DOCUMENT_EXTENSIONS.some((ext) => name.endsWith(ext))) return 'invalidType'
  if (file.size > DOCUMENT_MAX_BYTES) return 'tooLarge'
  return null
}

/** Tải tệp gốc (cần Bearer nên không dùng link thẳng): fetch qua `apiFetch` ⇒ Blob ⇒ tải về. */
export async function downloadDocument(documentId: string, fileName: string) {
  const response = await apiFetch(
    new Request(`${API_BASE_URL}/api/ai/documents/${encodeURIComponent(documentId)}/file`),
  )
  const url = URL.createObjectURL(await response.blob())
  const a = document.createElement('a')
  a.href = url
  a.download = fileName
  document.body.appendChild(a)
  a.click()
  a.remove()
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
