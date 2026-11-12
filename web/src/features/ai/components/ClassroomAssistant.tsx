import { XIcon } from '@phosphor-icons/react'
import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState, type RefObject } from 'react'

import { getErrorMessage } from '@/api/problem'
import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from '@/components/ui/sheet'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuthState } from '@/features/auth'
import { strings } from '@/lib/i18n/vi'

import { createConversation, type AiMode } from '../api'
import type { CitationRef } from '../citations'
import { aiKeys, useAiConversations, useAiStatus, useDocuments } from '../queries'
import { useAssistantStream } from '../useAssistantStream'
import { AiUnavailableBanner, LocalBadge } from './AiStatusParts'
import { AssistantThread } from './AssistantThread'
import { CitationPanel } from './Citations'
import { Composer } from './Composer'

const t = strings.ai.classroom

/**
 * Thân ngăn trợ giảng của phòng học (thiết kế §2.9): hội thoại RIÊNG của người dùng gắn `bookingId`
 * (dùng lại hội thoại gần nhất của buổi, chưa có thì tạo khi gửi câu đầu). Hỏi qua REST/SSE, không đi
 * qua hub phòng học nên đối phương không thấy. Unmount (đóng ngăn, rời phòng) ⇒ huỷ luồng đang chạy.
 */
function AssistantBody({ bookingId }: { bookingId: string }) {
  const queryClient = useQueryClient()
  const { activeRole } = useAuthState()
  const status = useAiStatus()
  const conversations = useAiConversations()
  const documents = useDocuments(bookingId)
  const [created, setCreated] = useState<string | null>(null)
  const [mode, setMode] = useState<AiMode>(activeRole === 'Tutor' ? 'Explain' : 'Hint')
  const [draft, setDraft] = useState('')
  const [selectedDocs, setSelectedDocs] = useState<string[]>([])
  const [composerError, setComposerError] = useState<string | null>(null)
  const [creating, setCreating] = useState(false)
  const [citation, setCitation] = useState<{ ref: CitationRef; trigger: HTMLElement } | null>(null)
  const inputRef = useRef<HTMLTextAreaElement>(null)
  const lastQuestion = useRef('')

  const stream = useAssistantStream({
    onRejected: (error) => {
      setComposerError(getErrorMessage(error))
      setDraft((d) => d || lastQuestion.current)
    },
  })

  const existing = conversations.data?.items.find((c) => c.bookingId === bookingId)?.id ?? null
  const conversationId = created ?? existing

  useEffect(() => {
    inputRef.current?.focus()
  }, [])

  const send = useCallback(
    async (content: string, sendMode: AiMode) => {
      const text = content.trim()
      if (!text) return
      setComposerError(null)
      lastQuestion.current = text
      let id = conversationId
      if (!id) {
        setCreating(true)
        try {
          id = (await createConversation({ bookingId })).id
          setCreated(id)
          void queryClient.invalidateQueries({ queryKey: aiKeys.conversations() })
        } catch (error) {
          setComposerError(getErrorMessage(error))
          return
        } finally {
          setCreating(false)
        }
      }
      setDraft('')
      await stream.send({
        conversationId: id,
        content: text,
        mode: sendMode,
        documentIds: selectedDocs.length ? selectedDocs : undefined,
      })
    },
    [bookingId, conversationId, queryClient, selectedDocs, stream],
  )

  const followUp = useCallback(() => {
    setDraft((d) => d || strings.ai.answer.followUpPrefix)
    requestAnimationFrame(() => inputRef.current?.focus())
  }, [])

  const empty = (
    <div className="flex flex-col gap-1 rounded-card border border-dashed border-border p-4">
      <p className="text-sm font-semibold text-foreground">{t.emptyTitle}</p>
      <p className="text-sm text-muted-foreground">{t.emptyBody}</p>
    </div>
  )

  return (
    <>
      <AiUnavailableBanner
        status={status.data}
        onRecheck={() => void status.refetch()}
        checking={status.isFetching}
        className="mx-4"
      />
      <div className="min-h-0 flex-1 overflow-y-auto px-4 py-4">
        {conversations.isPending ? (
          <div role="status" className="flex flex-col gap-3">
            <span className="sr-only">{strings.common.states.loading}</span>
            <Skeleton className="h-5 w-3/4" />
            <Skeleton className="h-24 w-full rounded-card" />
          </div>
        ) : conversations.isError && !created ? (
          <ErrorState
            error={conversations.error}
            title={t.loadError}
            className="sm:flex-col"
            onRetry={() => conversations.refetch()}
          />
        ) : (
          <AssistantThread
            conversationId={conversationId}
            live={stream.turn && stream.turn.conversationId === conversationId ? stream.turn : null}
            activeCitation={citation?.ref ?? null}
            onOpenCitation={(ref, trigger) =>
              setCitation((c) =>
                c && c.ref.chunkId === ref.chunkId && c.ref.index === ref.index
                  ? null
                  : { ref, trigger },
              )
            }
            onRetry={(q, m) => void send(q, m)}
            onFollowUp={followUp}
            empty={empty}
          />
        )}
      </div>
      <div className="border-t border-border px-3 pt-3 pb-[max(0.75rem,env(safe-area-inset-bottom))]">
        <Composer
          value={draft}
          onChange={setDraft}
          mode={mode}
          onModeChange={setMode}
          onSend={() => void send(draft, mode)}
          onStop={stream.stop}
          active={stream.active || creating}
          status={status.data}
          documents={documents.data?.items}
          selectedDocuments={selectedDocs}
          onSelectDocuments={setSelectedDocs}
          error={composerError}
          compact
          narrow
          inputRef={inputRef}
        />
      </div>
      <CitationPanel
        asSheet
        citation={citation?.ref ?? null}
        onClose={() => setCitation(null)}
        returnFocus={citation?.trigger}
      />
    </>
  )
}

function Intro() {
  return (
    <>
      <LocalBadge />
      <p className="text-xs text-muted-foreground">{t.private}</p>
    </>
  )
}

export interface ClassroomAssistantProps {
  bookingId: string
  open: boolean
  onOpenChange: (open: boolean) => void
  /** ≥ 1024px: ngăn phải nằm trong bố cục (không che bảng trắng); hẹp hơn: bottom sheet. */
  docked: boolean
  /** Nút mở để trả focus khi đóng ngăn dạng docked. */
  returnFocus?: RefObject<HTMLElement | null>
  id?: string
}

/** Ngăn trợ giảng trong phòng học: ngăn phải 360px (docked) hoặc bottom sheet 75% (màn hẹp; 60% như
 * thiết kế §2.9 không còn chỗ cho câu trả lời khi ô nhập mở). */
export function ClassroomAssistant({
  bookingId,
  open,
  onOpenChange,
  docked,
  returnFocus,
  id,
}: ClassroomAssistantProps) {
  if (docked) {
    if (!open) return null
    const close = () => {
      onOpenChange(false)
      returnFocus?.current?.focus()
    }
    return (
      <aside
        id={id}
        aria-labelledby="classroom-ai-title"
        onKeyDown={(e) => {
          // Esc trong popover/sheet con (portal, vẫn nổi bọt qua cây React) hoặc đã được xử lý
          // (huỷ ghi âm) thì không đóng cả ngăn.
          if (e.key !== 'Escape' || e.defaultPrevented) return
          if (!e.currentTarget.contains(e.target as Node)) return
          close()
        }}
        className="flex max-h-[calc(100dvh-5.5rem)] min-h-[32rem] flex-col overflow-hidden rounded-card border border-border bg-surface lg:sticky lg:top-[4.5rem]"
      >
        <header className="flex items-start gap-2 border-b border-border px-4 py-3">
          <div className="flex min-w-0 flex-1 flex-col gap-1">
            <h2
              id="classroom-ai-title"
              className="font-serif text-lg font-semibold tracking-tight text-foreground"
            >
              {t.title}
            </h2>
            <Intro />
          </div>
          <Button variant="ghost" size="icon-sm" aria-label={t.close} onClick={close}>
            <XIcon aria-hidden="true" />
          </Button>
        </header>
        <AssistantBody bookingId={bookingId} />
      </aside>
    )
  }

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent
        id={id}
        side="bottom"
        className="h-[min(75dvh,44rem)] min-h-[26rem] gap-0 rounded-t-card p-0"
      >
        <SheetHeader className="gap-1 border-b border-border px-4 pt-4 pr-14 pb-3">
          <SheetTitle className="text-lg">{t.title}</SheetTitle>
          <SheetDescription asChild>
            <div className="flex flex-col gap-1">
              <Intro />
            </div>
          </SheetDescription>
        </SheetHeader>
        <AssistantBody bookingId={bookingId} />
      </SheetContent>
    </Sheet>
  )
}
