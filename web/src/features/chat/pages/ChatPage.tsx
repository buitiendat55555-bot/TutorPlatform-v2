import { Link, useParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { NotesExchangeIllustration } from '@/components/Illustrations'
import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { useAuthState } from '@/features/auth'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { ConversationList } from '../components/ConversationList'
import { MessageThread } from '../components/MessageThread'
import { useConversations } from '../queries'
import { useChatRealtime } from '../useChatRealtime'

const t = strings.chat

function ListSkeleton() {
  return (
    <div role="status" className="flex flex-col gap-4 px-4 py-2">
      <span className="sr-only">{strings.common.states.loading}</span>
      {[0, 1, 2, 3].map((i) => (
        <div key={i} className="flex items-center gap-3">
          <Skeleton className="size-10 rounded-avatar" />
          <div className="flex flex-1 flex-col gap-2">
            <Skeleton className="h-4 w-2/3" />
            <Skeleton className="h-3 w-full" />
          </div>
        </div>
      ))}
    </div>
  )
}

/**
 * Tin nhắn `/tin-nhan(/:conversationId)` (thiết kế §4.14). Desktop: danh sách 360px + hội thoại.
 * < 768px: hai màn tách — danh sách toàn màn; mở hội thoại ⇒ màn thread có nút ← (ẩn thanh dưới).
 * Hub chat chỉ mở khi ở màn này.
 */
export function ChatPage() {
  const { conversationId = null } = useParams()
  const { user, activeRole } = useAuthState()
  const myId = user?.id ?? ''
  const conversations = useConversations()
  const realtime = useChatRealtime(myId, conversationId)
  const items = conversations.data?.items ?? []
  const open = conversationId ? items.find((c) => c.id === conversationId) : undefined

  const emptyBody = activeRole === 'Tutor' ? t.emptyBodyTutor : t.emptyBodyStudent

  return (
    <div
      className={cn(
        'grid min-h-0 grid-cols-[minmax(0,1fr)] md:h-[calc(100dvh-3.5rem)] md:grid-cols-[320px_minmax(0,1fr)] lg:grid-cols-[360px_minmax(0,1fr)]',
        conversationId
          ? 'h-[calc(100dvh-3.5rem)]'
          : 'h-[calc(100dvh-7.5rem-env(safe-area-inset-bottom))]',
      )}
    >
      <aside
        className={cn(
          'min-h-0 flex-col border-r border-border bg-surface md:flex',
          conversationId ? 'hidden' : 'flex',
        )}
      >
        <h1 className="px-4 pt-5 pb-3 text-2xl font-extrabold text-foreground">{t.title}</h1>
        {conversations.isPending ? (
          <ListSkeleton />
        ) : conversations.isError ? (
          <div className="px-4">
            <ErrorState
              error={conversations.error}
              title={t.errorTitle}
              onRetry={() => conversations.refetch()}
            />
          </div>
        ) : items.length === 0 ? (
          <div className="px-4">
            <EmptyState
              title={t.emptyTitle}
              description={emptyBody}
              action={
                activeRole === 'Student' ? (
                  <Button asChild variant="secondary">
                    <Link to="/tim-gia-su">{t.findTutor}</Link>
                  </Button>
                ) : undefined
              }
              className="border-0 bg-transparent px-2"
            />
          </div>
        ) : (
          <ConversationList conversations={items} myId={myId} />
        )}
      </aside>

      <div className={cn('min-h-0 md:block', conversationId ? 'block' : 'hidden')}>
        {open ? (
          <MessageThread
            key={open.id}
            conversation={open}
            myId={myId}
            myRole={activeRole}
            realtime={realtime}
          />
        ) : conversationId && conversations.isPending ? (
          <div className="p-6">
            <Skeleton className="h-10 w-64" />
          </div>
        ) : conversationId && conversations.isSuccess ? (
          <div className="p-6">
            <EmptyState
              title={strings.errors.codes['chat.conversation_not_found'] ?? t.errorTitle}
              action={
                <Button asChild variant="secondary">
                  <Link to="/tin-nhan">{t.back}</Link>
                </Button>
              }
            />
          </div>
        ) : (
          <div className="hidden h-full flex-col items-center justify-center gap-5 px-12 text-center md:flex">
            <NotesExchangeIllustration />
            <div className="flex flex-col gap-2">
              <h2 className="text-2xl font-extrabold">{t.pickTitle}</h2>
              <p className="max-w-[44ch] text-muted-foreground">{t.pickBody}</p>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
