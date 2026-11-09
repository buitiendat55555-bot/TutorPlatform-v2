import { ChatTeardropTextIcon, NotePencilIcon, UploadSimpleIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { ErrorState } from '@/components/ErrorState'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import { NativeSelect } from '@/components/ui/native-select'
import { Skeleton } from '@/components/ui/skeleton'
import { formatShortDay, formatTime } from '@/lib/format'
import { strings } from '@/lib/i18n/vi'

import type { StudyItemSummary } from '../api'
import {
  useAiStatus,
  useDocuments,
  useShareStudyItem,
  useStudyItem,
  useStudyItems,
  useSummarizeSession,
} from '../queries'
import { AiUnavailableBanner } from './AiStatusParts'
import { NoteDialog, UploadDialog } from './DocumentDialogs'
import { DocumentList, DocumentListSkeleton } from './DocumentList'
import { GenerateDialog } from './GenerateDialog'
import { SummaryView } from './StudyViews'

const s = strings.ai.summary
const b = strings.ai.booking

interface SessionOption {
  id: string
  startsAt: string
}

function SummaryBody({ id, isTutor }: { id: string; isTutor: boolean }) {
  const item = useStudyItem(id)
  const share = useShareStudyItem()
  if (item.isPending) return <Skeleton className="h-48 w-full rounded-card" />
  if (item.isError) return <ErrorState error={item.error} onRetry={() => item.refetch()} />
  const data = item.data
  if (!data.summary) return null
  const footer =
    isTutor && data.isMine ? (
      data.sharedWithBooking ? (
        <span className="inline-flex items-center gap-2 text-sm text-muted-foreground">
          {s.shared}
          <Button
            variant="link"
            size="sm"
            onClick={() => share.mutate({ id: data.id, shared: false })}
            disabled={share.isPending}
          >
            {s.unshare}
          </Button>
        </span>
      ) : (
        <Button
          variant="secondary"
          size="sm"
          disabled={share.isPending}
          onClick={() =>
            share.mutate(
              { id: data.id, shared: true },
              {
                onSuccess: () => toast(s.sharedToast),
                onError: (e) => toast.error(getErrorMessage(e)),
              },
            )
          }
        >
          {s.share}
        </Button>
      )
    ) : null
  return <SummaryView summary={data.summary} createdAt={data.createdAt} footer={footer} />
}

function StudyLinks({ items }: { items: StudyItemSummary[] }) {
  if (items.length === 0) return <p className="text-sm text-muted-foreground">{b.noStudyItems}</p>
  return (
    <ul className="flex flex-col divide-y divide-border rounded-card border border-border bg-surface">
      {items.map((i) => (
        <li key={i.id}>
          <Link
            to={`/tro-giang/on-tap/${i.id}`}
            className="flex items-center justify-between gap-3 p-3 text-sm outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40"
          >
            <span className="truncate text-foreground">
              {strings.ai.study.kinds[i.kind]} · {i.title}
            </span>
            <span className="shrink-0 text-muted-foreground tabular-nums">
              {formatShortDay(i.createdAt)}
            </span>
          </Link>
        </li>
      ))}
    </ul>
  )
}

/**
 * Tab "Tài liệu & trợ giảng" của chi tiết buổi học (thiết kế §2.6): tóm tắt buổi (gia sư chia sẻ
 * được cho học viên), tài liệu của buổi, lối vào hỏi trợ giảng / tạo quiz / flashcard.
 */
export function BookingAiPanel({
  bookingId,
  sessions,
  isTutor,
}: {
  bookingId: string
  sessions: SessionOption[]
  isTutor: boolean
}) {
  const status = useAiStatus()
  const documents = useDocuments(bookingId)
  const summaries = useStudyItems({ kind: 'Summary', bookingId })
  const others = useStudyItems({ bookingId })
  const summarize = useSummarizeSession()
  const [sessionId, setSessionId] = useState('')
  const [uploadOpen, setUploadOpen] = useState(false)
  const [noteOpen, setNoteOpen] = useState(false)
  const [generate, setGenerate] = useState<'Quiz' | 'Flashcards' | null>(null)
  const locked = !!status.data && !status.data.available

  const latest = summarize.data?.id ?? summaries.data?.items[0]?.id
  const docs = documents.data?.items ?? []
  const noSource = isApiError(summarize.error) && summarize.error.code === 'ai.study_no_source'
  const studyItems = (others.data?.items ?? []).filter(
    (i) => i.kind === 'Quiz' || i.kind === 'Flashcards',
  )

  function runSummary() {
    summarize.mutate({
      input: { bookingId, sessionId: sessionId || undefined },
      signal: new AbortController().signal,
    })
  }

  return (
    <div className="flex flex-col gap-8">
      <AiUnavailableBanner status={status.data} onRecheck={() => void status.refetch()} />

      <section aria-labelledby="ai-summary-title" className="flex flex-col gap-4">
        <div className="flex flex-wrap items-end justify-between gap-3">
          <h2
            id="ai-summary-title"
            className="font-sans text-sm font-semibold tracking-wide text-muted-foreground uppercase"
          >
            {s.title}
          </h2>
          <div className="flex flex-wrap items-center gap-2">
            {sessions.length > 1 && (
              <label className="flex items-center gap-2 text-sm text-muted-foreground">
                {s.session}
                <NativeSelect
                  value={sessionId}
                  onChange={(e) => setSessionId(e.target.value)}
                  className="w-auto"
                >
                  <option value="">{s.allSessions}</option>
                  {sessions.map((x) => (
                    <option key={x.id} value={x.id}>
                      {formatShortDay(x.startsAt)} {formatTime(x.startsAt)}
                    </option>
                  ))}
                </NativeSelect>
              </label>
            )}
            {latest && (
              <Button
                variant="secondary"
                size="sm"
                onClick={runSummary}
                disabled={locked || summarize.isPending}
              >
                {s.regenerate}
              </Button>
            )}
          </div>
        </div>

        {summarize.isPending ? (
          <div
            role="status"
            className="flex flex-col gap-3 rounded-card border border-border bg-surface p-5"
          >
            <Skeleton className="h-5 w-32" />
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-4 w-5/6" />
            <Skeleton className="h-4 w-2/3" />
            <p className="text-sm text-muted-foreground">{s.working}</p>
          </div>
        ) : latest ? (
          <SummaryBody key={latest} id={latest} isTutor={isTutor} />
        ) : summaries.isPending ? (
          <Skeleton className="h-24 w-full rounded-card" />
        ) : (
          <div className="flex flex-col items-start gap-3 rounded-card border border-border bg-surface p-5">
            <p className="max-w-[60ch] text-sm text-muted-foreground">{s.none}</p>
            <Button onClick={runSummary} disabled={locked}>
              {s.generate}
            </Button>
          </div>
        )}
        {summarize.isError && (
          <InlineAlert>{noSource ? s.noSource : getErrorMessage(summarize.error)}</InlineAlert>
        )}
      </section>

      <section aria-labelledby="ai-docs-title" className="flex flex-col gap-4">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2
            id="ai-docs-title"
            className="font-sans text-sm font-semibold tracking-wide text-muted-foreground uppercase"
          >
            {b.documents}
          </h2>
          <div className="flex gap-2">
            <Button variant="ghost" size="sm" onClick={() => setNoteOpen(true)}>
              <NotePencilIcon aria-hidden="true" />
              {strings.ai.documents.newNote}
            </Button>
            <Button variant="secondary" size="sm" onClick={() => setUploadOpen(true)}>
              <UploadSimpleIcon aria-hidden="true" />
              {strings.ai.documents.uploadShort}
            </Button>
          </div>
        </div>
        {documents.isPending ? (
          <DocumentListSkeleton rows={2} />
        ) : documents.isError ? (
          <ErrorState error={documents.error} onRetry={() => documents.refetch()} />
        ) : docs.length === 0 ? (
          <p className="text-sm text-muted-foreground">{strings.ai.documents.emptyTitle}</p>
        ) : (
          <DocumentList documents={docs} />
        )}
      </section>

      <section aria-labelledby="ai-study-title" className="flex flex-col gap-4">
        <h2
          id="ai-study-title"
          className="font-sans text-sm font-semibold tracking-wide text-muted-foreground uppercase"
        >
          {b.studyItems}
        </h2>
        <StudyLinks items={studyItems} />
        <div className="flex flex-col gap-2 sm:flex-row sm:flex-wrap">
          <Button asChild>
            <Link to={`/tro-giang/moi?buoi=${bookingId}`}>
              <ChatTeardropTextIcon aria-hidden="true" />
              {b.ask}
            </Link>
          </Button>
          <Button variant="secondary" disabled={locked} onClick={() => setGenerate('Quiz')}>
            {strings.ai.study.newQuiz}
          </Button>
          <Button variant="secondary" disabled={locked} onClick={() => setGenerate('Flashcards')}>
            {strings.ai.study.newFlashcards}
          </Button>
        </div>
      </section>

      {uploadOpen && (
        <UploadDialog open onOpenChange={(o) => !o && setUploadOpen(false)} bookingId={bookingId} />
      )}
      <NoteDialog open={noteOpen} onOpenChange={setNoteOpen} bookingId={bookingId} />
      {generate && (
        <GenerateDialog
          key={generate}
          kind={generate}
          open
          bookingId={bookingId}
          onOpenChange={(o) => !o && setGenerate(null)}
        />
      )}
    </div>
  )
}
