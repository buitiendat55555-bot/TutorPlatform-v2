import { ArrowLeftIcon, DotsThreeIcon, PlusIcon } from '@phosphor-icons/react'
import { useQueryClient } from '@tanstack/react-query'
import { useCallback, useEffect, useRef, useState } from 'react'
import { Link, useLocation, useNavigate, useParams, useSearchParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuthState } from '@/features/auth'
import { useBooking } from '@/features/booking/queries'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { createConversation, type AiMode } from '../api'
import type { CitationRef } from '../citations'
import { AiUnavailableBanner, LocalBadge } from '../components/AiStatusParts'
import { AssistantThread } from '../components/AssistantThread'
import { CitationPanel } from '../components/Citations'
import { Composer } from '../components/Composer'
import { ConfirmDelete } from '../components/ConfirmDelete'
import { ConversationList } from '../components/ConversationList'
import { NotebookIllustration } from '../components/Illustrations'
import {
  aiKeys,
  useAiConversations,
  useAiStatus,
  useDeleteConversation,
  useDocuments,
  useRenameConversation,
} from '../queries'
import { useAssistantStream } from '../useAssistantStream'

const t = strings.ai.assistant

function ListSkeleton() {
  return (
    <div role="status" className="flex flex-col gap-3 px-4 py-2">
      <span className="sr-only">{strings.common.states.loading}</span>
      {[0, 1, 2, 3, 4, 5].map((i) => (
        <div key={i} className="flex flex-col gap-1.5">
          <Skeleton className="h-4 w-4/5" />
          <Skeleton className="h-3 w-1/3" />
        </div>
      ))}
    </div>
  )
}

function BookingChip({ bookingId }: { bookingId: string }) {
  const booking = useBooking(bookingId)
  if (!booking.data) return null
  return (
    <Link
      to={`/bookings/${bookingId}?tab=tro-giang`}
      className="inline-flex min-h-7 items-center rounded-control border border-border px-2 text-xs text-muted-foreground hover:border-primary hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
    >
      {format(t.bookingChip, {
        subject: `${booking.data.subjectName} ${booking.data.gradeLevelName}`,
      })}
    </Link>
  )
}

function RenameDialog({
  open,
  onOpenChange,
  id,
  current,
}: {
  open: boolean
  onOpenChange: (open: boolean) => void
  id: string
  current: string
}) {
  const rename = useRenameConversation()
  const [title, setTitle] = useState(current)
  const valid = title.trim().length >= 1 && title.trim().length <= 120
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent>
        <form
          className="flex flex-col gap-5"
          onSubmit={(e) => {
            e.preventDefault()
            if (!valid) return
            rename.mutate(
              { id, title: title.trim() },
              {
                onSuccess: () => onOpenChange(false),
                onError: (err) => toast.error(getErrorMessage(err)),
              },
            )
          }}
        >
          <DialogHeader>
            <DialogTitle>{t.renameTitle}</DialogTitle>
            <DialogDescription className="sr-only">{t.renameTitle}</DialogDescription>
          </DialogHeader>
          <div className="flex flex-col gap-2">
            <Label htmlFor="ai-rename">{t.renameLabel}</Label>
            <Input
              id="ai-rename"
              value={title}
              maxLength={120}
              onChange={(e) => setTitle(e.target.value)}
              autoFocus
            />
          </div>
          <DialogFooter showCloseButton>
            <Button type="submit" disabled={!valid || rename.isPending}>
              {strings.common.actions.save}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}

/**
 * Trợ giảng `/tro-giang(/:conversationId)` (thiết kế §2.1). ≥ 768px: danh sách 300px + thread (+
 * panel nguồn 320px ở ≥ 1024px). < 768px: hai màn tách như tin nhắn. Hội thoại mới tạo khi gửi câu
 * đầu (`?buoi=` gắn buổi học); luồng trả lời sống ở trang nên không mất khi URL đổi sang id mới.
 */
export function AssistantPage() {
  const { conversationId = null } = useParams()
  const [searchParams] = useSearchParams()
  const { pathname } = useLocation()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { activeRole } = useAuthState()
  const status = useAiStatus()
  const conversations = useAiConversations()
  const documents = useDocuments()
  const remove = useDeleteConversation()

  const defaultMode: AiMode = activeRole === 'Tutor' ? 'Explain' : 'Hint'
  const [mode, setMode] = useState<AiMode>(defaultMode)
  const [draft, setDraft] = useState('')
  const [selectedDocs, setSelectedDocs] = useState<string[]>([])
  const [composerError, setComposerError] = useState<string | null>(null)
  const [citationState, setCitationState] = useState<{
    ref: CitationRef
    trigger: HTMLElement
    conversationId: string | null
  } | null>(null)
  const [renameOpen, setRenameOpen] = useState(false)
  const [deleteOpen, setDeleteOpen] = useState(false)
  const [creating, setCreating] = useState(false)
  const inputRef = useRef<HTMLTextAreaElement>(null)
  const lastQuestion = useRef('')

  const stream = useAssistantStream({
    onRejected: (error) => {
      setComposerError(getErrorMessage(error))
      setDraft((d) => d || lastQuestion.current)
    },
  })
  const { turn, reset } = stream
  // Panel nguồn thuộc về một hội thoại: đổi hội thoại ⇒ tự đóng (suy ra, không cần effect).
  const citation = citationState?.conversationId === conversationId ? citationState : null
  const setCitation = (c: { ref: CitationRef; trigger: HTMLElement } | null) =>
    setCitationState(c && { ...c, conversationId })

  const bookingParam = searchParams.get('buoi')
  const isNew = !conversationId
  const showThreadOnMobile = !!conversationId || pathname === '/tro-giang/moi' || !!bookingParam
  const items = conversations.data?.items ?? []
  const open = conversationId ? items.find((c) => c.id === conversationId) : undefined
  const notFound =
    !!conversationId && conversations.isSuccess && !open && turn?.conversationId !== conversationId

  // Đổi sang hội thoại khác ⇒ bỏ lượt trực tiếp của hội thoại cũ (huỷ nếu đang chạy).
  useEffect(() => {
    if (turn && turn.conversationId !== conversationId) reset()
    // eslint-disable-next-line react-hooks/exhaustive-deps -- chỉ chạy khi URL đổi hội thoại
  }, [conversationId])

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
          const created = await createConversation({ bookingId: bookingParam })
          id = created.id
          void queryClient.invalidateQueries({ queryKey: aiKeys.conversations() })
        } catch (error) {
          setComposerError(getErrorMessage(error))
          return
        } finally {
          setCreating(false)
        }
      }
      setDraft('')
      const sending = stream.send({
        conversationId: id,
        content: text,
        mode: sendMode,
        documentIds: selectedDocs.length ? selectedDocs : undefined,
      })
      if (id !== conversationId) void navigate(`/tro-giang/${id}`, { replace: isNew })
      await sending
    },
    [bookingParam, conversationId, isNew, navigate, queryClient, selectedDocs, stream],
  )

  const openCitation = useCallback(
    (ref: CitationRef, trigger: HTMLButtonElement) => {
      setCitationState((c) =>
        c &&
        c.conversationId === conversationId &&
        c.ref.chunkId === ref.chunkId &&
        c.ref.index === ref.index
          ? null
          : { ref, trigger, conversationId },
      )
    },
    [conversationId],
  )

  const followUp = useCallback(() => {
    setDraft((d) => d || strings.ai.answer.followUpPrefix)
    requestAnimationFrame(() => inputRef.current?.focus())
  }, [])

  const empty = (
    <EmptyState
      illustration={<NotebookIllustration />}
      title={t.emptyTitle}
      description={t.emptyBody}
      className="border-0 bg-transparent"
      action={
        <div className="flex flex-col items-center gap-4">
          <Button asChild variant="secondary">
            <Link to="/tro-giang/tai-lieu">{t.uploadDocs}</Link>
          </Button>
          <ul className="flex max-w-xl flex-wrap justify-center gap-2">
            {t.suggestions.map((s) => (
              <li key={s}>
                <button
                  type="button"
                  onClick={() => {
                    setDraft(s)
                    inputRef.current?.focus()
                  }}
                  className="rounded-control border border-border px-3 py-2 text-left text-sm text-foreground hover:border-primary focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
                >
                  {s}
                </button>
              </li>
            ))}
          </ul>
        </div>
      }
    />
  )

  const title = open?.title || (isNew ? t.newConversation : t.untitled)

  return (
    <div
      className={cn(
        'grid min-h-0 grid-cols-[minmax(0,1fr)] md:h-[calc(100dvh-3.5rem)] md:grid-cols-[300px_minmax(0,1fr)]',
        showThreadOnMobile
          ? 'h-[calc(100dvh-3.5rem)]'
          : 'h-[calc(100dvh-7.5rem-env(safe-area-inset-bottom))]',
      )}
    >
      <aside
        className={cn(
          'min-h-0 flex-col gap-4 border-r border-border bg-surface md:flex',
          showThreadOnMobile ? 'hidden' : 'flex',
        )}
      >
        <div className="flex flex-col gap-3 px-4 pt-5">
          <h1 className="text-2xl font-semibold text-foreground md:text-3xl">{t.title}</h1>
          <LocalBadge />
          <Button asChild variant="secondary" className="justify-start">
            <Link to="/tro-giang/moi">
              <PlusIcon aria-hidden="true" />
              {t.newConversation}
            </Link>
          </Button>
        </div>
        {conversations.isPending ? (
          <ListSkeleton />
        ) : conversations.isError ? (
          <div className="px-4">
            <ErrorState
              error={conversations.error}
              title={t.listError}
              className="sm:flex-col"
              onRetry={() => conversations.refetch()}
            />
          </div>
        ) : items.length === 0 ? (
          <p className="px-4 text-sm text-muted-foreground">{t.listEmpty}</p>
        ) : (
          <ConversationList conversations={items} />
        )}
        <nav className="flex flex-col gap-1 border-t border-border px-4 py-3 text-sm">
          <Link className="py-1.5 text-primary hover:underline" to="/tro-giang/tai-lieu">
            {t.links.documents} →
          </Link>
          <Link className="py-1.5 text-primary hover:underline" to="/tro-giang/on-tap">
            {t.links.study} →
          </Link>
          {activeRole === 'Student' && (
            <Link className="py-1.5 text-primary hover:underline" to="/tro-giang/ke-hoach">
              {t.links.plan} →
            </Link>
          )}
        </nav>
      </aside>

      <div className={cn('min-h-0 min-w-0 md:flex', showThreadOnMobile ? 'flex' : 'hidden')}>
        <section aria-label={title} className="flex min-h-0 min-w-0 flex-1 flex-col">
          <header className="flex min-h-14 items-center gap-2 border-b border-border px-4 py-2 md:px-6">
            <Button asChild variant="ghost" size="icon-sm" className="md:hidden">
              <Link to="/tro-giang" aria-label={t.back}>
                <ArrowLeftIcon aria-hidden="true" />
              </Link>
            </Button>
            <div className="flex min-w-0 flex-1 flex-col gap-1 md:flex-row md:items-center md:gap-3">
              <h2 className="truncate font-serif text-lg font-semibold text-foreground">{title}</h2>
              {/* < 768px cột trái bị ẩn khi mở hội thoại ⇒ nhãn "chạy trên máy" phải có ngay ở đây */}
              <LocalBadge className="md:hidden" />
              {(open?.bookingId ?? bookingParam) && (
                <BookingChip bookingId={(open?.bookingId ?? bookingParam)!} />
              )}
            </div>
            {open && (
              <DropdownMenu>
                <DropdownMenuTrigger asChild>
                  <Button variant="ghost" size="icon-sm" aria-label={t.menu}>
                    <DotsThreeIcon weight="bold" aria-hidden="true" />
                  </Button>
                </DropdownMenuTrigger>
                <DropdownMenuContent align="end">
                  <DropdownMenuItem onSelect={() => setRenameOpen(true)}>
                    {t.rename}
                  </DropdownMenuItem>
                  <DropdownMenuItem className="text-danger" onSelect={() => setDeleteOpen(true)}>
                    {t.delete}
                  </DropdownMenuItem>
                </DropdownMenuContent>
              </DropdownMenu>
            )}
          </header>

          <AiUnavailableBanner
            status={status.data}
            onRecheck={() => void status.refetch()}
            checking={status.isFetching}
            className="mx-4 mt-3 md:mx-6"
          />

          <div className="min-h-0 flex-1 overflow-y-auto px-4 py-6 md:px-6">
            {notFound ? (
              <EmptyState
                title={t.notFound}
                action={
                  <Button asChild variant="secondary">
                    <Link to="/tro-giang">{t.back}</Link>
                  </Button>
                }
              />
            ) : (
              <AssistantThread
                key={conversationId ?? 'new'}
                conversationId={conversationId}
                live={turn && turn.conversationId === conversationId ? turn : null}
                activeCitation={citation?.ref ?? null}
                onOpenCitation={openCitation}
                onRetry={(q, m) => void send(q, m)}
                onFollowUp={followUp}
                onFlashcard={(q) =>
                  void navigate(
                    `/tro-giang/on-tap?tao=flashcard&chu-de=${encodeURIComponent(q.slice(0, 200))}`,
                  )
                }
                empty={empty}
              />
            )}
          </div>

          {!notFound && (
            <div className="border-t border-border bg-background px-4 pt-3 pb-[max(0.75rem,env(safe-area-inset-bottom))] md:px-6">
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
                inputRef={inputRef}
              />
            </div>
          )}
        </section>

        <CitationPanel
          citation={citation?.ref ?? null}
          onClose={() => setCitation(null)}
          returnFocus={citation?.trigger}
        />
      </div>

      {open && (
        <>
          <RenameDialog
            key={`${open.id}-${renameOpen}`}
            open={renameOpen}
            onOpenChange={setRenameOpen}
            id={open.id}
            current={open.title}
          />
          <ConfirmDelete
            open={deleteOpen}
            onOpenChange={setDeleteOpen}
            title={t.deleteTitle}
            body={t.deleteBody}
            confirmLabel={t.delete}
            pending={remove.isPending}
            onConfirm={() =>
              remove.mutate(open.id, {
                onSuccess: () => {
                  setDeleteOpen(false)
                  toast(t.deleted)
                  void navigate('/tro-giang')
                },
                onError: (err) => toast.error(getErrorMessage(err)),
              })
            }
          />
        </>
      )}
    </div>
  )
}
