import { NotePencilIcon, UploadSimpleIcon } from '@phosphor-icons/react'
import { useState, type DragEvent } from 'react'
import { Link } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { cn } from '@/lib/cn'
import { strings } from '@/lib/i18n/vi'

import { AiUnavailableBanner, LocalBadge } from '../components/AiStatusParts'
import { NoteDialog, UploadDialog } from '../components/DocumentDialogs'
import { DocumentList, DocumentListSkeleton } from '../components/DocumentList'
import { BooksIllustration } from '../components/Illustrations'
import { useAiStatus, useDocuments } from '../queries'
import { useBookingOptions } from '../useBookingOptions'

const t = strings.ai.documents
type Filter = 'all' | 'mine'

/** Tài liệu học `/tro-giang/tai-lieu` (thiết kế §2.3): kéo-thả, tải lên, ghi chú, trạng thái xử lý. */
export function DocumentsPage() {
  const status = useAiStatus()
  const documents = useDocuments()
  const bookings = useBookingOptions()
  const [filter, setFilter] = useState<Filter>('all')
  const [uploadOpen, setUploadOpen] = useState(false)
  const [noteOpen, setNoteOpen] = useState(false)
  const [dropped, setDropped] = useState<File | null>(null)
  const [dragging, setDragging] = useState(false)

  const items = (documents.data?.items ?? []).filter((d) => filter === 'all' || d.isMine)
  const bookingLabel = (id: string) => bookings.find((b) => b.id === id)?.label

  function openUpload(file: File | null = null) {
    setDropped(file)
    setUploadOpen(true)
  }

  const onDragOver = (e: DragEvent) => {
    if (!e.dataTransfer.types.includes('Files')) return
    e.preventDefault()
    setDragging(true)
  }
  const onDrop = (e: DragEvent) => {
    e.preventDefault()
    setDragging(false)
    const file = e.dataTransfer.files[0]
    if (file) openUpload(file)
  }

  return (
    <div
      className="relative flex flex-col gap-6"
      onDragOver={onDragOver}
      onDragLeave={(e) => e.currentTarget === e.target && setDragging(false)}
      onDrop={onDrop}
    >
      <PageHeader
        eyebrow={
          <Link
            to="/tro-giang"
            className="inline-flex min-h-11 items-center hover:text-foreground md:min-h-0"
          >
            ← {strings.ai.assistant.title}
          </Link>
        }
        title={t.title}
        description={t.description}
        actions={
          <>
            <Button variant="secondary" onClick={() => setNoteOpen(true)}>
              <NotePencilIcon aria-hidden="true" />
              {t.newNote}
            </Button>
            <Button onClick={() => openUpload()}>
              <UploadSimpleIcon aria-hidden="true" />
              {t.upload}
            </Button>
          </>
        }
      />
      <LocalBadge />

      <AiUnavailableBanner status={status.data} onRecheck={() => void status.refetch()} />

      <div role="radiogroup" aria-label={t.filterLabel} className="flex gap-1">
        {(['all', 'mine'] as const).map((f) => (
          <button
            key={f}
            type="button"
            role="radio"
            aria-checked={filter === f}
            onClick={() => setFilter(f)}
            className={cn(
              'min-h-11 rounded-control border px-3 text-sm outline-none focus-visible:ring-2 focus-visible:ring-primary/40 sm:min-h-9',
              filter === f
                ? 'border-primary bg-primary-soft font-semibold text-primary'
                : 'border-border text-muted-foreground hover:text-foreground',
            )}
          >
            {t.filters[f]}
          </button>
        ))}
      </div>

      {documents.isPending ? (
        <DocumentListSkeleton />
      ) : documents.isError ? (
        <ErrorState error={documents.error} title={t.error} onRetry={() => documents.refetch()} />
      ) : items.length === 0 ? (
        <EmptyState
          illustration={<BooksIllustration />}
          title={t.emptyTitle}
          description={t.emptyBody}
          action={<Button onClick={() => openUpload()}>{t.upload}</Button>}
        />
      ) : (
        <DocumentList documents={items} bookingLabel={bookingLabel} />
      )}

      {dragging && (
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 flex items-center justify-center rounded-card border-2 border-dashed border-primary bg-primary-soft/90 text-lg font-semibold text-primary"
        >
          {t.dropHere}
        </div>
      )}

      {uploadOpen && (
        <UploadDialog
          open
          onOpenChange={(open) => !open && setUploadOpen(false)}
          initialFile={dropped}
          bookings={bookings}
        />
      )}
      <NoteDialog open={noteOpen} onOpenChange={setNoteOpen} />
    </div>
  )
}
