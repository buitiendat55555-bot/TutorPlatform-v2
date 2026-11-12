import { ArrowSquareOutIcon, XIcon } from '@phosphor-icons/react'
import { useEffect, useRef } from 'react'

import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Sheet, SheetContent, SheetDescription, SheetTitle } from '@/components/ui/sheet'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { useMediaQuery } from '@/lib/hooks'
import { format, strings } from '@/lib/i18n/vi'

import { downloadDocument } from '../api'
import { useDocumentChunk } from '../queries'
import { pageLabel, type CitationRef } from '../citations'

const t = strings.ai

/** Chip `[n]` (thiết kế §1 "Trích dẫn"): 20px, `primary` trên `primary-soft`, có focus ring. */
export function CitationChip({
  citation,
  onOpen,
  active,
}: {
  citation: CitationRef
  onOpen: (citation: CitationRef, trigger: HTMLButtonElement) => void
  active?: boolean
}) {
  return (
    <button
      type="button"
      onClick={(e) => onOpen(citation, e.currentTarget)}
      aria-label={format(t.answer.citation, { index: citation.index, title: citation.title })}
      aria-pressed={active}
      className={cn(
        'mx-0.5 inline-flex h-5 min-w-5 translate-y-[-1px] items-center justify-center rounded-control bg-primary-soft px-1 align-middle text-xs font-semibold text-primary tabular-nums transition-colors duration-150 ease-standard outline-none hover:bg-primary hover:text-primary-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:ring-offset-1 focus-visible:ring-offset-surface',
        active && 'bg-primary text-primary-foreground',
      )}
    >
      {citation.index}
    </button>
  )
}

function ChunkBody({ citation }: { citation: CitationRef }) {
  const chunk = useDocumentChunk(citation.documentId, citation.chunkId)
  const label = pageLabel(citation, 'long')
  return (
    <div className="flex min-h-0 flex-col gap-4">
      <div>
        <p className="font-serif text-base font-semibold break-words text-foreground">
          {chunk.data?.documentTitle ?? citation.title}
        </p>
        <p className="mt-1 text-sm text-muted-foreground">{label}</p>
      </div>
      <div className="h-px bg-border" />
      {chunk.isPending ? (
        <div role="status" className="flex flex-col gap-2">
          <span className="sr-only">{t.citation.loading}</span>
          <Skeleton className="h-4 w-full" />
          <Skeleton className="h-4 w-11/12" />
          <Skeleton className="h-4 w-4/5" />
        </div>
      ) : chunk.isError ? (
        <ErrorState error={chunk.error} title={t.citation.error} onRetry={() => chunk.refetch()} />
      ) : (
        <p className="text-sm leading-relaxed whitespace-pre-wrap text-foreground">
          {chunk.data.content}
        </p>
      )}
      <Button
        variant="secondary"
        size="sm"
        className="self-start"
        onClick={() => void downloadDocument(citation.documentId, citation.title)}
      >
        <ArrowSquareOutIcon aria-hidden="true" />
        {t.citation.open}
      </Button>
    </div>
  )
}

/**
 * Panel nguồn: ≥ 1024px là cột phải 320px đẩy cột giữa (không phủ); nhỏ hơn là bottom sheet 70%.
 * Đóng bằng ✕/Esc, focus trở về chip đã mở.
 */
export function CitationPanel({
  citation,
  onClose,
  returnFocus,
  asSheet = false,
}: {
  citation: CitationRef | null
  onClose: () => void
  returnFocus?: HTMLElement | null
  /** Luôn mở dạng bottom sheet (vd. trong ngăn trợ giảng hẹp của phòng học). */
  asSheet?: boolean
}) {
  const wideQuery = useMediaQuery('(min-width: 1024px)')
  const wide = wideQuery && !asSheet
  const closeRef = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!citation || !wide) return
    closeRef.current?.focus()
    const onKey = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        onClose()
        returnFocus?.focus()
      }
    }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [citation, wide, onClose, returnFocus])

  if (!citation) return null

  if (wide) {
    return (
      <aside
        aria-label={t.citation.title}
        className="flex w-80 shrink-0 flex-col gap-4 overflow-y-auto border-l border-border bg-surface p-5"
      >
        <div className="flex items-center justify-between gap-2">
          <h2 className="font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase">
            {t.citation.title}
          </h2>
          <Button
            ref={closeRef}
            variant="ghost"
            size="icon-sm"
            aria-label={t.citation.close}
            onClick={() => {
              onClose()
              returnFocus?.focus()
            }}
          >
            <XIcon aria-hidden="true" />
          </Button>
        </div>
        <ChunkBody key={citation.chunkId} citation={citation} />
      </aside>
    )
  }

  return (
    <Sheet open onOpenChange={(open) => !open && onClose()}>
      <SheetContent
        side="bottom"
        className="max-h-[70dvh] overflow-y-auto rounded-t-card px-5 pt-8 pb-[max(1.5rem,env(safe-area-inset-bottom))]"
        onCloseAutoFocus={(e) => {
          if (returnFocus) {
            e.preventDefault()
            returnFocus.focus()
          }
        }}
      >
        <SheetTitle className="font-sans text-xs font-semibold tracking-wide text-muted-foreground uppercase">
          {t.citation.title}
        </SheetTitle>
        <SheetDescription className="sr-only">{citation.title}</SheetDescription>
        <ChunkBody key={citation.chunkId} citation={citation} />
      </SheetContent>
    </Sheet>
  )
}
