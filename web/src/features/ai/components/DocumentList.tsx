import {
  DotsThreeIcon,
  FileDocIcon,
  FilePdfIcon,
  NoteIcon,
  QuestionIcon,
} from '@phosphor-icons/react'
import { useState } from 'react'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { StatusBadge } from '@/components/StatusBadge'
import { Button } from '@/components/ui/button'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { Skeleton } from '@/components/ui/skeleton'
import { Tooltip, TooltipContent, TooltipTrigger } from '@/components/ui/tooltip'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { downloadDocument, type LearningDocument } from '../api'
import { useDeleteDocument } from '../queries'
import { DOCUMENT_TONE, failedReason } from '../rules'
import { ConfirmDelete } from './ConfirmDelete'

const t = strings.ai.documents

function KindIcon({ doc }: { doc: LearningDocument }) {
  const Icon = doc.kind === 'Pdf' ? FilePdfIcon : doc.kind === 'Docx' ? FileDocIcon : NoteIcon
  return <Icon size={20} aria-hidden="true" className="shrink-0 text-primary" />
}

function Status({ doc }: { doc: LearningDocument }) {
  const badge = (
    <StatusBadge
      tone={DOCUMENT_TONE[doc.status]}
      className={cn(
        (doc.status === 'Pending' || doc.status === 'Processing') &&
          '[&>span:first-child]:motion-safe:animate-pulse',
      )}
    >
      {t.status[doc.status]}
    </StatusBadge>
  )
  if (doc.status !== 'Failed') return badge
  const reason = failedReason(doc)
  return (
    <span className="inline-flex items-center gap-1">
      {badge}
      <Tooltip>
        <TooltipTrigger asChild>
          <button
            type="button"
            aria-label={`${t.failedReason} ${reason}`}
            className="inline-flex size-8 items-center justify-center rounded-control text-muted-foreground hover:text-foreground focus-visible:ring-2 focus-visible:ring-primary/40 focus-visible:outline-none"
          >
            <QuestionIcon size={16} aria-hidden="true" />
          </button>
        </TooltipTrigger>
        <TooltipContent className="max-w-xs">{reason}</TooltipContent>
      </Tooltip>
    </span>
  )
}

export function DocumentListSkeleton({ rows = 3 }: { rows?: number }) {
  return (
    <div
      role="status"
      className="flex flex-col divide-y divide-border rounded-card border border-border bg-surface"
    >
      <span className="sr-only">{strings.common.states.loading}</span>
      {Array.from({ length: rows }, (_, i) => (
        <div key={i} className="flex items-center gap-3 p-4">
          <Skeleton className="size-5" />
          <Skeleton className="h-4 w-1/3" />
          <Skeleton className="ml-auto h-5 w-20" />
        </div>
      ))}
    </div>
  )
}

/**
 * Danh sách tài liệu (thiết kế §2.3): ≥ 768px là hàng (tên · nguồn · trang/đoạn · trạng thái · ⋯),
 * < 768px là thẻ xếp chồng hai dòng. Lỗi có nút (?) giải thích nguyên nhân dễ hiểu.
 */
export function DocumentList({
  documents,
  bookingLabel,
}: {
  documents: LearningDocument[]
  bookingLabel?: (bookingId: string) => string | undefined
}) {
  const remove = useDeleteDocument()
  const [deleting, setDeleting] = useState<LearningDocument | null>(null)

  return (
    <>
      <ul
        aria-label={t.listLabel}
        className="flex flex-col divide-y divide-border rounded-card border border-border bg-surface"
      >
        {documents.map((doc) => {
          const source = doc.bookingId
            ? (bookingLabel?.(doc.bookingId) ?? t.ofBooking)
            : doc.isMine
              ? t.mine
              : t.ofBooking
          const size =
            doc.status === 'Ready'
              ? [
                  doc.kind === 'Pdf' && Number(doc.pageCount) > 0
                    ? format(t.pages, { count: Number(doc.pageCount) })
                    : null,
                  format(t.chunks, { count: Number(doc.chunkCount) }),
                ]
                  .filter(Boolean)
                  .join(' · ')
              : '—'
          return (
            <li
              key={doc.id}
              className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-x-3 gap-y-1 p-4 md:grid-cols-[auto_minmax(0,2fr)_minmax(0,1.3fr)_8rem_9rem_2.75rem]"
            >
              <KindIcon doc={doc} />
              <span className="truncate font-medium text-foreground" title={doc.title}>
                {doc.title}
              </span>
              <span className="col-start-2 row-start-2 truncate text-sm text-muted-foreground md:col-start-auto md:row-start-auto">
                {source}
                <span className="md:hidden"> · {size}</span>
              </span>
              <span className="hidden text-sm text-muted-foreground tabular-nums md:block">
                {size}
              </span>
              <span className="col-start-3 row-start-1 justify-self-end md:col-start-auto md:row-start-auto">
                <Status doc={doc} />
              </span>
              <span className="col-start-3 row-start-2 justify-self-end md:col-start-auto md:row-start-auto">
                {(doc.kind !== 'Note' || doc.canDelete) && (
                  <DropdownMenu>
                    <DropdownMenuTrigger asChild>
                      <Button
                        variant="ghost"
                        size="icon-sm"
                        aria-label={format(t.actions, { title: doc.title })}
                      >
                        <DotsThreeIcon weight="bold" aria-hidden="true" />
                      </Button>
                    </DropdownMenuTrigger>
                    <DropdownMenuContent align="end">
                      {doc.kind !== 'Note' && (
                        <DropdownMenuItem
                          onSelect={() =>
                            void downloadDocument(doc.id, doc.fileName ?? doc.title).catch((e) =>
                              toast.error(getErrorMessage(e)),
                            )
                          }
                        >
                          {t.download}
                        </DropdownMenuItem>
                      )}
                      {doc.canDelete && (
                        <DropdownMenuItem className="text-danger" onSelect={() => setDeleting(doc)}>
                          {t.delete}
                        </DropdownMenuItem>
                      )}
                    </DropdownMenuContent>
                  </DropdownMenu>
                )}
              </span>
            </li>
          )
        })}
      </ul>
      <ConfirmDelete
        open={!!deleting}
        onOpenChange={(open) => !open && setDeleting(null)}
        title={t.deleteTitle}
        body={t.deleteBody}
        confirmLabel={t.delete}
        pending={remove.isPending}
        onConfirm={() =>
          deleting &&
          remove.mutate(deleting.id, {
            onSuccess: () => {
              setDeleting(null)
              toast(t.deleted)
            },
            onError: (e) => toast.error(getErrorMessage(e)),
          })
        }
      />
    </>
  )
}
