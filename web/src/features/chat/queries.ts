import {
  useInfiniteQuery,
  useMutation,
  useQuery,
  useQueryClient,
  type InfiniteData,
  type QueryClient,
} from '@tanstack/react-query'

import { api } from '@/api/client'
import type { components } from '@/api/generated/schema'

export type Conversation = components['schemas']['ConversationDto']
export type Message = components['schemas']['MessageDto']
export type ChatAttachment = components['schemas']['ChatAttachmentDto']
export type SendMessageRequest = components['schemas']['SendMessageRequest']
type MessagePage = components['schemas']['MessagePageDto']
type ConversationPage = components['schemas']['PagedResultOfConversationDto']
export type MessagePages = InfiniteData<MessagePage>

export const MESSAGE_PAGE_SIZE = 30
const CONVERSATION_PAGE_SIZE = 50

export const chatKeys = {
  all: ['conversations'] as const,
  list: () => ['conversations', 'list'] as const,
  messages: (id: string) => ['conversations', 'messages', id] as const,
}

/** Hội thoại của tôi, tin mới nhất trước (một trang 50 — đủ cho đồ án; backlog: tải thêm). */
export function useConversations() {
  return useQuery({
    queryKey: chatKeys.list(),
    queryFn: async ({ signal }) =>
      (
        await api.GET('/api/conversations', {
          params: { query: { page: 1, pageSize: CONVERSATION_PAGE_SIZE } },
          signal,
        })
      ).data!,
  })
}

/** Lịch sử tin theo con trỏ `before` (mới nhất trước); cuộn lên ⇒ `fetchNextPage`. */
export function useMessages(conversationId: string) {
  return useInfiniteQuery({
    queryKey: chatKeys.messages(conversationId),
    initialPageParam: undefined as string | undefined,
    queryFn: async ({ pageParam, signal }) =>
      (
        await api.GET('/api/conversations/{id}/messages', {
          params: {
            path: { id: conversationId },
            query: { before: pageParam, limit: MESSAGE_PAGE_SIZE },
          },
          signal,
        })
      ).data!,
    getNextPageParam: (last) => (last.hasMore && last.nextBefore ? last.nextBefore : undefined),
    enabled: conversationId.length > 0,
    // Khi đang mở, tin mới đến qua hub (không tự tải lại theo thời gian). Hub chat chỉ mở ở màn tin
    // nhắn ⇒ rời trang rồi quay lại có thể đã lỡ tin: luôn tải lại khi hội thoại được mở lại.
    staleTime: Infinity,
    refetchOnMount: 'always',
  })
}

const sortKey = (m: Message) => Date.parse(m.sentAt) || 0

/**
 * Tin theo thứ tự thời gian tăng dần, bỏ trùng theo `id`. Tin đến qua hub có thể có `sentAt` cũ hơn
 * tin đã có (hợp đồng §1: commit muộn) nên luôn sắp lại theo `(sentAt, id)`.
 */
export function flattenMessages(data: MessagePages | undefined): Message[] {
  if (!data) return []
  const byId = new Map<string, Message>()
  for (const page of data.pages) for (const m of page.items) byId.set(m.id, m)
  return [...byId.values()].sort((a, b) => sortKey(a) - sortKey(b) || a.id.localeCompare(b.id))
}

/**
 * Chèn một tin (từ hub hoặc kết quả gửi) vào cache lịch sử, bỏ trùng theo `id`. Chưa có cache ⇒
 * không làm gì (lần mở hội thoại sau sẽ tải từ REST).
 */
export function insertMessage(queryClient: QueryClient, message: Message) {
  queryClient.setQueryData<MessagePages>(chatKeys.messages(message.conversationId), (data) => {
    if (!data || data.pages.length === 0) return data
    if (data.pages.some((p) => p.items.some((m) => m.id === message.id))) return data
    const [first, ...rest] = data.pages
    return { ...data, pages: [{ ...first!, items: [message, ...first!.items] }, ...rest] }
  })
}

/**
 * Cập nhật danh sách hội thoại khi có tin mới: tin cuối, mốc thời gian, đưa lên đầu, tăng số chưa
 * đọc (nếu là tin của đối phương và hội thoại đang không mở). Hội thoại chưa có trong danh sách ⇒
 * `false` (bên gọi làm mới danh sách).
 */
export function applyMessageToList(
  queryClient: QueryClient,
  message: Message,
  options: { myId: string; openConversationId: string | null },
): boolean {
  let found = false
  queryClient.setQueryData<ConversationPage>(chatKeys.list(), (data) => {
    if (!data) return data
    const current = data.items.find((c) => c.id === message.conversationId)
    if (!current) return data
    found = true
    const lastAt = current.lastMessageAt ? Date.parse(current.lastMessageAt) : 0
    const newer = Date.parse(message.sentAt) >= lastAt
    const incoming = message.senderId !== options.myId
    const isOpen = options.openConversationId === message.conversationId
    const updated: Conversation = {
      ...current,
      lastMessage: newer
        ? {
            id: message.id,
            senderId: message.senderId,
            type: message.type,
            preview: message.content ? message.content.slice(0, 100) : null,
            sentAt: message.sentAt,
          }
        : current.lastMessage,
      lastMessageAt: newer ? message.sentAt : current.lastMessageAt,
      unreadCount: incoming && !isOpen ? Number(current.unreadCount) + 1 : current.unreadCount,
    }
    const others = data.items.filter((c) => c.id !== message.conversationId)
    return {
      ...data,
      items: newer
        ? [updated, ...others]
        : data.items.map((c) => (c.id === updated.id ? updated : c)),
    }
  })
  return found
}

export function clearUnread(queryClient: QueryClient, conversationId: string) {
  queryClient.setQueryData<ConversationPage>(chatKeys.list(), (data) =>
    data
      ? {
          ...data,
          items: data.items.map((c) => (c.id === conversationId ? { ...c, unreadCount: 0 } : c)),
        }
      : data,
  )
}

/** Mở hội thoại (idempotent): học viên gửi `tutorId` (id hồ sơ), gia sư gửi `studentId` (id tài khoản). */
export function useStartConversation() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (target: { tutorId?: string; studentId?: string }) =>
      (
        await api.POST('/api/conversations', {
          body: { tutorId: target.tutorId ?? null, studentId: target.studentId ?? null },
        })
      ).data!,
    onSuccess: (conversation) => {
      // Hội thoại mới chưa có trong danh sách ⇒ chèn ngay để màn chat mở được không cần chờ tải lại.
      queryClient.setQueryData<ConversationPage>(chatKeys.list(), (data) =>
        data && !data.items.some((c) => c.id === conversation.id)
          ? { ...data, items: [conversation, ...data.items] }
          : data,
      )
      void queryClient.invalidateQueries({ queryKey: chatKeys.list() })
    },
  })
}

/** Tải tệp đính kèm lên trước khi gửi tin Image/File. */
export async function uploadAttachment(
  conversationId: string,
  file: File,
): Promise<ChatAttachment> {
  const form = new FormData()
  form.append('file', file)
  const { data } = await api.POST('/api/conversations/{id}/attachments', {
    params: { path: { id: conversationId } },
    // openapi-fetch gửi nguyên FormData (trình duyệt tự đặt boundary multipart).
    body: form as unknown as { file?: string },
  })
  return data!
}

/** Gửi tin qua REST (dự phòng khi hub chat chưa kết nối). */
export async function sendMessageRest(
  conversationId: string,
  body: SendMessageRequest,
): Promise<Message> {
  const { data } = await api.POST('/api/conversations/{id}/messages', {
    params: { path: { id: conversationId } },
    body,
  })
  return data!
}

export async function markReadRest(conversationId: string, upToMessageId: string | null) {
  await api.POST('/api/conversations/{id}/read', {
    params: { path: { id: conversationId } },
    body: { upToMessageId },
  })
}

export async function fetchAttachmentBlob(conversationId: string, attachmentId: string) {
  const { data } = await api.GET('/api/conversations/{id}/attachments/{attachmentId}', {
    params: { path: { id: conversationId, attachmentId } },
    parseAs: 'blob',
  })
  return data as Blob
}
