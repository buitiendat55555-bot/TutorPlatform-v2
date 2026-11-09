import {
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
  type InfiniteData,
} from '@tanstack/react-query'

import { api } from '@/api/client'

import type {
  AiMessage,
  AiMessagePage,
  Difficulty,
  LearningDocument,
  StudyItem,
  StudyItemKind,
} from './api'

export const aiKeys = {
  all: ['ai'] as const,
  status: () => ['ai', 'status'] as const,
  conversations: () => ['ai', 'conversations'] as const,
  messages: (id: string) => ['ai', 'messages', id] as const,
  documents: (bookingId?: string) => ['ai', 'documents', bookingId ?? 'all'] as const,
  documentsAll: () => ['ai', 'documents'] as const,
  chunk: (documentId: string, chunkId: string) => ['ai', 'chunk', documentId, chunkId] as const,
  studyItems: (params: { kind?: StudyItemKind; bookingId?: string } = {}) =>
    ['ai', 'study-items', params.kind ?? 'all', params.bookingId ?? 'all'] as const,
  studyItemsAll: () => ['ai', 'study-items'] as const,
  studyItem: (id: string) => ['ai', 'study-item', id] as const,
}

/** Khả dụng + hạn mức (backend cache 10 s). Làm mới mỗi 30 s để banner "tạm nghỉ" tự tắt. */
export function useAiStatus() {
  return useQuery({
    queryKey: aiKeys.status(),
    queryFn: async ({ signal }) => (await api.GET('/api/ai/status', { signal })).data!,
    refetchInterval: 30_000,
    staleTime: 10_000,
  })
}

const CONVERSATION_PAGE_SIZE = 50

export function useAiConversations() {
  return useQuery({
    queryKey: aiKeys.conversations(),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/ai/conversations', {
          params: { query: { page: 1, pageSize: CONVERSATION_PAGE_SIZE } },
          signal,
        })
      ).data!,
  })
}

export const AI_MESSAGE_PAGE = 30
export type AiMessagePages = InfiniteData<AiMessagePage>

/** Lịch sử theo con trỏ, mới nhất trước; `flattenAiMessages` sắp lại cũ → mới. */
export function useAiMessages(conversationId: string) {
  return useInfiniteQuery({
    queryKey: aiKeys.messages(conversationId),
    initialPageParam: undefined as string | undefined,
    queryFn: async ({ pageParam, signal }) =>
      (
        await api.GET('/api/ai/conversations/{id}/messages', {
          params: {
            path: { id: conversationId },
            query: { before: pageParam, limit: AI_MESSAGE_PAGE },
          },
          signal,
        })
      ).data!,
    getNextPageParam: (last) => last.nextBefore ?? undefined,
    enabled: conversationId.length > 0,
  })
}

export function flattenAiMessages(data: AiMessagePages | undefined): AiMessage[] {
  if (!data) return []
  const byId = new Map<string, AiMessage>()
  for (const page of data.pages) for (const m of page.items) byId.set(m.id, m)
  return [...byId.values()].sort(
    (a, b) => Date.parse(a.createdAt) - Date.parse(b.createdAt) || a.id.localeCompare(b.id),
  )
}

export function useRenameConversation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, title }: { id: string; title: string }) =>
      (await api.PATCH('/api/ai/conversations/{id}', { params: { path: { id } }, body: { title } }))
        .data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: aiKeys.conversations() }),
  })
}

export function useDeleteConversation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.DELETE('/api/ai/conversations/{id}', { params: { path: { id } } })
      return id
    },
    onSuccess: (id) => {
      queryClient.removeQueries({ queryKey: aiKeys.messages(id) })
      return queryClient.invalidateQueries({ queryKey: aiKeys.conversations() })
    },
  })
}

// ---------- Tài liệu ----------

const isProcessing = (d: LearningDocument) => d.status === 'Pending' || d.status === 'Processing'

/**
 * Tài liệu đọc được (của tôi + của buổi tôi tham gia). Thông báo `DocumentProcessed/Failed` làm mới
 * cache (W9); thêm thăm dò 5 s khi còn tài liệu đang xử lý phòng khi hub thông báo rớt.
 */
export function useDocuments(bookingId?: string) {
  return useQuery({
    queryKey: aiKeys.documents(bookingId),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/ai/documents', {
          params: { query: { bookingId, page: 1, pageSize: 100 } },
          signal,
        })
      ).data!,
    refetchInterval: (query) => (query.state.data?.items.some(isProcessing) ? 5_000 : false),
  })
}

export function useUploadDocument() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (input: { file: File; title?: string; bookingId?: string }) => {
      const form = new FormData()
      form.append('file', input.file)
      if (input.title) form.append('title', input.title)
      if (input.bookingId) form.append('bookingId', input.bookingId)
      const { data } = await api.POST('/api/ai/documents', {
        body: form as unknown as { file?: string },
      })
      return data!
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: aiKeys.documentsAll() }),
  })
}

export function useCreateNote() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (input: { title: string; text: string; bookingId?: string }) =>
      (
        await api.POST('/api/ai/documents/notes', {
          body: { title: input.title, text: input.text, bookingId: input.bookingId ?? null },
        })
      ).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: aiKeys.documentsAll() }),
  })
}

export function useDeleteDocument() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.DELETE('/api/ai/documents/{id}', { params: { path: { id } } })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: aiKeys.documentsAll() }),
  })
}

export function useDocumentChunk(documentId: string, chunkId: string) {
  return useQuery({
    queryKey: aiKeys.chunk(documentId, chunkId),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/ai/documents/{id}/chunks/{chunkId}', {
          params: { path: { id: documentId, chunkId } },
          signal,
        })
      ).data!,
    enabled: documentId.length > 0 && chunkId.length > 0,
    staleTime: Infinity,
  })
}

// ---------- Ôn tập ----------

export function useStudyItems(params: { kind?: StudyItemKind; bookingId?: string } = {}) {
  return useQuery({
    queryKey: aiKeys.studyItems(params),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/ai/study-items', {
          params: {
            query: { kind: params.kind, bookingId: params.bookingId, page: 1, pageSize: 50 },
          },
          signal,
        })
      ).data!,
  })
}

export function useStudyItem(id: string) {
  return useQuery({
    queryKey: aiKeys.studyItem(id),
    queryFn: async ({ signal }) =>
      (await api.GET('/api/ai/study-items/{id}', { params: { path: { id } }, signal })).data!,
    enabled: id.length > 0,
  })
}

function useStudyMutation<TInput>(run: (input: TInput, signal: AbortSignal) => Promise<StudyItem>) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ input, signal }: { input: TInput; signal: AbortSignal }) => run(input, signal),
    onSuccess: (item) => {
      queryClient.setQueryData(aiKeys.studyItem(item.id), item)
      void queryClient.invalidateQueries({ queryKey: aiKeys.studyItemsAll() })
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: aiKeys.status() }),
  })
}

export interface GenerateInput {
  documentIds?: string[]
  bookingId?: string
  topic?: string
  count: number
  difficulty?: Difficulty
}

export function useGenerateQuiz() {
  return useStudyMutation<GenerateInput>(async (input, signal) => {
    const { data } = await api.POST('/api/ai/quizzes', {
      body: {
        documentIds: input.documentIds?.length ? input.documentIds : null,
        bookingId: input.bookingId ?? null,
        topic: input.topic || null,
        count: input.count,
        difficulty: input.difficulty ?? 'Medium',
      },
      signal,
    })
    return data!
  })
}

export function useGenerateFlashcards() {
  return useStudyMutation<GenerateInput>(async (input, signal) => {
    const { data } = await api.POST('/api/ai/flashcards', {
      body: {
        documentIds: input.documentIds?.length ? input.documentIds : null,
        bookingId: input.bookingId ?? null,
        topic: input.topic || null,
        count: input.count,
      },
      signal,
    })
    return data!
  })
}

export function useSummarizeSession() {
  return useStudyMutation<{ bookingId: string; sessionId?: string }>(async (input, signal) => {
    const { data } = await api.POST('/api/ai/summaries', {
      body: { bookingId: input.bookingId, sessionId: input.sessionId ?? null },
      signal,
    })
    return data!
  })
}

export function useCreateStudyPlan() {
  return useStudyMutation<{
    goal: string
    weeks: number
    hoursPerWeek: number
    subjectId?: string
  }>(async (input, signal) => {
    const { data } = await api.POST('/api/ai/study-plans', {
      body: {
        goal: input.goal,
        weeks: input.weeks,
        hoursPerWeek: input.hoursPerWeek,
        subjectId: input.subjectId ?? null,
      },
      signal,
    })
    return data!
  })
}

export function useDeleteStudyItem() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (id: string) => {
      await api.DELETE('/api/ai/study-items/{id}', { params: { path: { id } } })
      return id
    },
    onSuccess: (id) => {
      queryClient.removeQueries({ queryKey: aiKeys.studyItem(id) })
      return queryClient.invalidateQueries({ queryKey: aiKeys.studyItemsAll() })
    },
  })
}

export function useShareStudyItem() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async ({ id, shared }: { id: string; shared: boolean }) =>
      (
        await api.POST('/api/ai/study-items/{id}/share', {
          params: { path: { id } },
          body: { shared },
        })
      ).data!,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: aiKeys.all }),
  })
}

export function useSubmitQuizAttempt(studyItemId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (answers: number[]) =>
      (
        await api.POST('/api/ai/study-items/{id}/quiz-attempts', {
          params: { path: { id: studyItemId } },
          body: { answers },
        })
      ).data!,
    // Quiz được chia sẻ: sau lần nộp đầu server mới trả `correctIndex` ⇒ tải lại chi tiết.
    onSuccess: () => queryClient.invalidateQueries({ queryKey: aiKeys.studyItem(studyItemId) }),
  })
}

export function useRecommendTutors() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (need: string) =>
      (await api.POST('/api/ai/tutor-recommendations', { body: { need } })).data!,
    onSettled: () => queryClient.invalidateQueries({ queryKey: aiKeys.status() }),
  })
}
