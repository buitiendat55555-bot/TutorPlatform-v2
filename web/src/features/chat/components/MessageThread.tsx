import { ArrowLeftIcon, CalendarPlusIcon, UserIcon } from '@phosphor-icons/react'
import { useQueryClient } from '@tanstack/react-query'
import { Fragment, useCallback, useEffect, useLayoutEffect, useMemo, useRef, useState } from 'react'
import { Link } from 'react-router'

import type { Role } from '@/app/navigation'
import { Avatar } from '@/components/Avatar'
import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatLongDate, toVnDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'
import { getRealtimeErrorMessage, hubManager } from '@/lib/realtime'
import type { ChatRealtime } from '../useChatRealtime'

import {
  clearUnread,
  flattenMessages,
  markReadRest,
  sendMessageRest,
  uploadAttachment,
  useMessages,
  type Conversation,
  type Message,
  type SendMessageRequest,
} from '../queries'
import { visiblePendingOf, type Pending } from '../pending'
import { createTypingNotifier } from '../typing'

import { Composer } from './Composer'
import { ConnectionBanner } from './ConnectionBanner'
import { MessageBubble, type BubbleMessage } from './MessageBubble'
import { TypingIndicator } from './TypingIndicator'

const t = strings.chat
const GROUP_GAP_MS = 5 * 60_000
const NEAR_BOTTOM_PX = 120
const MARK_READ_DELAY_MS = 400

function newClientId(): string {
  return typeof crypto !== 'undefined' && 'randomUUID' in crypto
    ? crypto.randomUUID()
    : `c-${Date.now()}-${Math.random().toString(36).slice(2)}`
}

const dayKey = (iso: string) => {
  const p = toVnDate(iso)
  return `${p.year}-${p.month}-${p.day}`
}

/** Vạch ngày như dòng kẻ trong sổ: hai đường mảnh, ngày ở giữa. */
function DaySeparator({ iso }: { iso: string }) {
  return (
    <div className="flex items-center gap-3 py-3">
      <span aria-hidden="true" className="h-px flex-1 bg-border" />
      <p className="text-xs font-medium text-muted-foreground">
        <time dateTime={iso}>{formatLongDate(iso)}</time>
      </p>
      <span aria-hidden="true" className="h-px flex-1 bg-border" />
    </div>
  )
}

function ThreadSkeleton() {
  return (
    <div role="status" className="flex flex-1 flex-col justify-end gap-4 p-4">
      <span className="sr-only">{strings.common.states.loading}</span>
      <Skeleton className="h-12 w-2/3 rounded-card sm:w-80" />
      <Skeleton className="h-16 w-3/4 self-end rounded-card sm:w-96" />
      <Skeleton className="h-10 w-1/2 rounded-card sm:w-64" />
      <Skeleton className="h-12 w-2/3 self-end rounded-card sm:w-72" />
    </div>
  )
}

interface MessageThreadProps {
  conversation: Conversation
  myId: string
  myRole: Role | null
  realtime: ChatRealtime
}

/**
 * Một hội thoại (thiết kế §4.14): lịch sử cuộn lên tải thêm (`before`), tin chờ gửi (`clientMessageId`)
 * thay bằng bản server khi tới (không trùng khi nhận lại `MessageReceived`), đánh dấu đã đọc khi xem,
 * "đang nhập…" có throttle. Gửi qua hub khi đã kết nối, ngược lại qua REST.
 */
export function MessageThread({ conversation, myId, myRole, realtime }: MessageThreadProps) {
  const queryClient = useQueryClient()
  const id = conversation.id
  const counterpart = conversation.counterpart
  const messages = useMessages(id)
  const [pending, setPending] = useState<Pending[]>([])
  const scrollRef = useRef<HTMLDivElement>(null)
  const prependAnchor = useRef<number | null>(null)
  const stickToBottom = useRef(true)
  const lastMarked = useRef<string | null>(null)
  const { receive } = realtime

  const confirmed = useMemo(() => flattenMessages(messages.data), [messages.data])
  const confirmedClientIds = useMemo(
    () => new Set(confirmed.map((m) => m.clientMessageId).filter(Boolean)),
    [confirmed],
  )
  const visiblePending = useMemo(
    () => visiblePendingOf(pending, confirmed, confirmedClientIds, myId),
    [pending, confirmed, confirmedClientIds, myId],
  )

  // ---- Đang gõ (throttle theo hợp đồng) ----
  const typing = useMemo(
    () =>
      createTypingNotifier((isTyping) => {
        if (!hubManager.isConnected('chat')) return
        hubManager.invoke('chat', 'Typing', id, isTyping).catch(() => {})
      }),
    [id],
  )
  useEffect(() => () => typing.dispose(), [typing])

  // ---- Gửi ----
  const deliver = useCallback(
    async (p: Pending) => {
      const update = (patch: Partial<Pending>) =>
        setPending((list) =>
          list.map((x) => (x.clientMessageId === p.clientMessageId ? { ...x, ...patch } : x)),
        )
      try {
        let attachmentId = p.attachmentId
        if (p.file && !attachmentId) {
          update({ status: 'uploading', error: undefined })
          attachmentId = (await uploadAttachment(id, p.file)).id
          update({ attachmentId })
        }
        update({ status: 'sending', error: undefined })
        const body: SendMessageRequest = {
          type: p.type,
          content: p.content,
          attachmentId,
          clientMessageId: p.clientMessageId,
        }
        const message = hubManager.isConnected('chat')
          ? await hubManager.invoke<Message>('chat', 'SendMessage', id, body)
          : await sendMessageRest(id, body)
        stickToBottom.current = true
        receive(message)
        setPending((list) => list.filter((x) => x.clientMessageId !== p.clientMessageId))
      } catch (error) {
        update({ status: 'failed', error: getRealtimeErrorMessage(error) })
      }
    },
    [id, receive],
  )

  function send({ text, file }: { text: string; file: File | null }) {
    const type = file ? (file.type.startsWith('image/') ? 'Image' : 'File') : 'Text'
    const p: Pending = {
      clientMessageId: newClientId(),
      type,
      content: text || null,
      file,
      attachmentId: null,
      sentAt: new Date().toISOString(),
      status: file ? 'uploading' : 'sending',
    }
    stickToBottom.current = true
    setPending((list) => [...list, p])
    void deliver(p)
  }

  // ---- Đánh dấu đã đọc khi đang xem ----
  const latest = confirmed.at(-1)
  const latestIncomingId = latest && latest.senderId !== myId ? latest.id : null
  useEffect(() => {
    if (!latestIncomingId || lastMarked.current === latestIncomingId) return
    const timer = setTimeout(() => {
      if (document.visibilityState === 'hidden') return
      lastMarked.current = latestIncomingId
      clearUnread(queryClient, id)
      const call = hubManager.isConnected('chat')
        ? hubManager.invoke('chat', 'MarkRead', id, latestIncomingId)
        : markReadRest(id, latestIncomingId)
      call.catch(() => {
        // Vượt 20 lần/10 giây hoặc mất mạng: lần xem sau đánh dấu lại.
        lastMarked.current = null
      })
    }, MARK_READ_DELAY_MS)
    return () => clearTimeout(timer)
  }, [id, latestIncomingId, queryClient])

  // ---- Cuộn ----
  const itemCount = confirmed.length + visiblePending.length
  useLayoutEffect(() => {
    const el = scrollRef.current
    if (!el) return
    if (prependAnchor.current !== null) {
      el.scrollTop = el.scrollHeight - prependAnchor.current
      prependAnchor.current = null
      return
    }
    if (stickToBottom.current) el.scrollTop = el.scrollHeight
  }, [itemCount, messages.isPending])

  const loadOlder = useCallback(() => {
    const el = scrollRef.current
    if (!messages.hasNextPage || messages.isFetchingNextPage) return
    if (el) prependAnchor.current = el.scrollHeight - el.scrollTop
    void messages.fetchNextPage()
  }, [messages])

  function onScroll() {
    const el = scrollRef.current
    if (!el) return
    stickToBottom.current = el.scrollHeight - el.scrollTop - el.clientHeight < NEAR_BOTTOM_PX
    if (el.scrollTop < 80) loadOlder()
  }

  // ---- Dựng danh sách hiển thị ----
  const bubbles: BubbleMessage[] = [
    ...confirmed.map((m): BubbleMessage => ({
      key: m.id,
      mine: m.senderId === myId,
      content: m.content,
      attachment: m.attachment,
      sentAt: m.sentAt,
      status: 'sent',
    })),
    ...visiblePending.map((p): BubbleMessage => ({
      key: p.clientMessageId,
      mine: true,
      content: p.content,
      attachment: null,
      pendingFileName: p.file?.name,
      sentAt: p.sentAt,
      status: p.status,
      error: p.error,
    })),
  ]
  const peerReadAt = realtime.peerReadAt[id]
  const lastSeenMine = peerReadAt
    ? [...bubbles]
        .reverse()
        .find(
          (b) => b.mine && b.status === 'sent' && Date.parse(b.sentAt) <= Date.parse(peerReadAt),
        )?.key
    : undefined

  const canBook = myRole === 'Student' && counterpart.tutorProfileId
  const roleLabel = t.roles[counterpart.role] ?? counterpart.role

  return (
    <section
      aria-label={counterpart.fullName}
      className="flex h-full min-h-0 flex-col bg-background"
    >
      <header className="flex min-h-16 items-center gap-3 border-b border-border bg-surface px-2 py-2 sm:px-4">
        <Button asChild variant="ghost" size="icon" className="md:hidden">
          <Link to="/tin-nhan" aria-label={t.back}>
            <ArrowLeftIcon aria-hidden="true" />
          </Link>
        </Button>
        <Avatar id={counterpart.id} size="sm" />
        <div className="min-w-0 flex-1">
          <h2 className="truncate font-sans text-base font-semibold tracking-normal text-foreground">
            {counterpart.fullName}
          </h2>
          <p className="truncate text-sm text-muted-foreground">{roleLabel}</p>
        </div>
        {counterpart.tutorProfileId && (
          <div className="flex shrink-0 items-center gap-1 sm:gap-2">
            <Button asChild variant="ghost" size="sm" className="max-sm:size-11 max-sm:px-0">
              <Link to={`/gia-su/${counterpart.tutorProfileId}`}>
                <UserIcon aria-hidden="true" />
                <span className="max-sm:sr-only">{t.viewProfile}</span>
              </Link>
            </Button>
            {canBook && (
              <Button asChild variant="secondary" size="sm" className="max-sm:size-11 max-sm:px-0">
                <Link to={`/dat-lich/${counterpart.tutorProfileId}`}>
                  <CalendarPlusIcon aria-hidden="true" />
                  <span className="max-sm:sr-only">{t.book}</span>
                </Link>
              </Button>
            )}
          </div>
        )}
      </header>

      <div
        ref={scrollRef}
        onScroll={onScroll}
        className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-3 py-4 sm:px-6"
      >
        {messages.isPending ? (
          <ThreadSkeleton />
        ) : messages.isError ? (
          <ErrorState
            error={messages.error}
            title={t.threadErrorTitle}
            onRetry={() => messages.refetch()}
          />
        ) : (
          <div
            role="log"
            aria-live="polite"
            aria-label={format(t.logLabel, { name: counterpart.fullName })}
            className="flex flex-col gap-2"
          >
            <div className="flex justify-center pb-2">
              {messages.hasNextPage ? (
                <Button
                  variant="ghost"
                  size="sm"
                  disabled={messages.isFetchingNextPage}
                  onClick={loadOlder}
                >
                  {messages.isFetchingNextPage ? t.loadingOlder : t.loadOlder}
                </Button>
              ) : (
                bubbles.length > 0 && (
                  <span className="rounded-full border border-dashed border-border px-3 py-1 text-xs text-muted-foreground">
                    {t.beginning}
                  </span>
                )
              )}
            </div>
            {bubbles.length === 0 && (
              <p className="py-12 text-center text-sm text-muted-foreground">{t.threadEmpty}</p>
            )}
            {bubbles.map((b, i) => {
              const prev = bubbles[i - 1]
              const next = bubbles[i + 1]
              const newDay = !prev || dayKey(prev.sentAt) !== dayKey(b.sentAt)
              const groupEnds =
                !next ||
                next.mine !== b.mine ||
                Date.parse(next.sentAt) - Date.parse(b.sentAt) > GROUP_GAP_MS ||
                dayKey(next.sentAt) !== dayKey(b.sentAt)
              const original = pending.find((p) => p.clientMessageId === b.key)
              return (
                <Fragment key={b.key}>
                  {newDay && (
                    <DaySeparator iso={b.sentAt} />
                  )}
                  <div className={cn(!groupEnds && '-mb-1')}>
                    <MessageBubble
                      message={b}
                      conversationId={id}
                      showTime={groupEnds}
                      seen={b.key === lastSeenMine}
                      onRetry={original ? () => void deliver(original) : undefined}
                    />
                  </div>
                </Fragment>
              )
            })}
          </div>
        )}
      </div>

      <TypingIndicator name={counterpart.fullName} active={realtime.typing[id] === true} />
      <ConnectionBanner status={realtime.status} />
      <Composer
        counterpartName={counterpart.fullName}
        onSend={send}
        onTyping={() => typing.input()}
        onStopTyping={() => typing.stop()}
      />
    </section>
  )
}
