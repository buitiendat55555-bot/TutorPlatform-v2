import { useEffect, useRef, type ReactNode } from 'react'

import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { strings } from '@/lib/i18n/vi'

import type { AiMode } from '../api'
import { toCitationRefs, type CitationRef } from '../citations'
import { flattenAiMessages, useAiMessages } from '../queries'
import { liveState, pairTurns, STATE_OF } from '../thread'
import type { LiveTurn } from '../useAssistantStream'
import { AnswerBlock } from './AnswerBlock'

const t = strings.ai.assistant

function Question({ text }: { text: string }) {
  if (!text) return null
  return (
    <h3 className="max-w-[70ch] border-l-2 border-primary pl-3 font-sans text-base font-semibold tracking-normal break-words whitespace-pre-wrap text-foreground">
      {text}
    </h3>
  )
}

function ThreadSkeleton() {
  return (
    <div role="status" className="flex flex-col gap-8">
      <span className="sr-only">{strings.common.states.loading}</span>
      {[0, 1].map((i) => (
        <div key={i} className="flex flex-col gap-3">
          <Skeleton className="h-5 w-72 max-w-full" />
          <Skeleton className="h-32 w-full max-w-[70ch] rounded-card" />
        </div>
      ))}
    </div>
  )
}

export interface AssistantThreadProps {
  conversationId: string | null
  live: LiveTurn | null
  activeCitation: CitationRef | null
  onOpenCitation: (c: CitationRef, trigger: HTMLButtonElement) => void
  onRetry: (question: string, mode: AiMode) => void
  onFollowUp: () => void
  onFlashcard?: (question: string) => void
  empty: ReactNode
}

/**
 * Danh sách đề mục + khối trả lời (`role="log"`); khối đang stream `aria-busy`, chỉ thông báo
 * "Đã trả lời" một lần qua vùng `aria-live` (không đọc từng token).
 */
export function AssistantThread({
  conversationId,
  live,
  activeCitation,
  onOpenCitation,
  onRetry,
  onFollowUp,
  onFlashcard,
  empty,
}: AssistantThreadProps) {
  const messages = useAiMessages(conversationId ?? '')
  const endRef = useRef<HTMLDivElement>(null)
  const all = flattenAiMessages(messages.data)

  // Bản lưu của lượt đang hiển thị trực tiếp: ẩn để không trùng (theo id từ `meta`).
  const hidden = new Set([live?.userMessageId, live?.assistantMessageId].filter(Boolean))
  let persisted = all.filter((m) => !hidden.has(m.id))
  if (live && !live.userMessageId) {
    // Dừng trước khi có `meta`: bỏ tin user trùng câu hỏi ở cuối (nếu server đã lưu).
    const lastUser = [...persisted].reverse().find((m) => m.role === 'User')
    if (lastUser && lastUser.content === live.question)
      persisted = persisted.filter((m) => {
        if (m.id === lastUser.id) return false
        return !(
          m.role === 'Assistant' && Date.parse(m.createdAt) >= Date.parse(lastUser.createdAt)
        )
      })
  }
  const turns = pairTurns(persisted)
  const liveText = live?.text.length ?? 0

  useEffect(() => {
    endRef.current?.scrollIntoView({ block: 'end' })
  }, [turns.length, liveText, live?.phase])

  if (conversationId && messages.isPending) return <ThreadSkeleton />
  if (conversationId && messages.isError)
    return (
      <ErrorState error={messages.error} title={t.threadError} onRetry={() => messages.refetch()} />
    )

  const finishedLive = live && live.phase === 'done'

  return (
    <div className="flex flex-col gap-8">
      {messages.hasNextPage && (
        <Button
          variant="secondary"
          size="sm"
          className="self-start"
          onClick={() => void messages.fetchNextPage()}
          disabled={messages.isFetchingNextPage}
        >
          {t.loadOlder}
        </Button>
      )}
      {turns.length === 0 && !live ? (
        empty
      ) : (
        <div role="log" aria-label={t.threadLabel} className="flex flex-col gap-8">
          {turns.map((turn) => (
            <section key={turn.key} className="flex flex-col gap-3">
              <Question text={turn.question} />
              {turn.answer && (
                <AnswerBlock
                  mode={turn.answer.mode}
                  text={turn.answer.content}
                  state={STATE_OF[turn.answer.status]}
                  citations={toCitationRefs(turn.answer.citations)}
                  createdAt={turn.answer.createdAt}
                  activeCitation={activeCitation}
                  onOpenCitation={onOpenCitation}
                  onRetry={
                    turn.question ? () => onRetry(turn.question, turn.answer!.mode) : undefined
                  }
                  onFollowUp={onFollowUp}
                  onFlashcard={
                    turn.question && onFlashcard ? () => onFlashcard(turn.question) : undefined
                  }
                />
              )}
            </section>
          ))}
          {live && (
            <section className="flex flex-col gap-3">
              <Question text={live.question} />
              <AnswerBlock
                mode={live.mode}
                text={live.text}
                state={liveState(live)}
                citations={live.citations}
                createdAt={new Date(live.startedAt).toISOString()}
                usesDocuments={live.citations.length > 0 || !!live.documentIds?.length}
                activeCitation={activeCitation}
                onOpenCitation={onOpenCitation}
                onRetry={() => onRetry(live.question, live.mode)}
                onFollowUp={onFollowUp}
                onFlashcard={onFlashcard ? () => onFlashcard(live.question) : undefined}
              />
            </section>
          )}
        </div>
      )}
      <p aria-live="polite" className="sr-only">
        {finishedLive ? t.answered : ''}
      </p>
      <div ref={endRef} />
    </div>
  )
}
