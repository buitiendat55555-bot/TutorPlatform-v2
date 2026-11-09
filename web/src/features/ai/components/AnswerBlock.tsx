import {
  ArrowBendDownRightIcon,
  ArrowClockwiseIcon,
  CardsIcon,
  CopyIcon,
  FunnelIcon,
  WarningCircleIcon,
} from '@phosphor-icons/react'
import { toast } from 'sonner'

import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatTime } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { AiMode } from '../api'
import { pageLabel, usedIndices, type CitationRef } from '../citations'
import { CitationChip } from './Citations'
import { Markdown } from './Markdown'

const t = strings.ai.answer

export type AnswerState =
  'waiting' | 'streaming' | 'done' | 'stopped' | 'timeout' | 'failed' | 'moderated'

const UNGROUNDED_PREFIX = 'Tài liệu của bạn chưa nói về điều này'

export interface AnswerBlockProps {
  mode: AiMode
  text: string
  state: AnswerState
  citations: CitationRef[]
  createdAt?: string
  /** Đang chờ token đầu và có dùng tài liệu ⇒ "Đang đọc tài liệu…". */
  usesDocuments?: boolean
  activeCitation?: CitationRef | null
  onOpenCitation: (citation: CitationRef, trigger: HTMLButtonElement) => void
  onRetry?: () => void
  onFollowUp?: () => void
  onFlashcard?: () => void
}

/**
 * Khối trả lời trên "giấy" (thiết kế §1): `bg-surface`, viền, `rounded-card`, nhãn "Trợ giảng ·
 * chế độ" + giờ; không bong bóng, không avatar. Đang stream: con trỏ `▍` chỉ nhấp nháy opacity.
 */
export function AnswerBlock({
  mode,
  text,
  state,
  citations,
  createdAt,
  usesDocuments,
  activeCitation,
  onOpenCitation,
  onRetry,
  onFollowUp,
  onFlashcard,
}: AnswerBlockProps) {
  const byIndex = new Map(citations.map((c) => [c.index, c]))
  const used = usedIndices(text)
    .map((i) => byIndex.get(i))
    .filter((c): c is CitationRef => !!c)
  const failed = state === 'timeout' || state === 'failed'
  const live = state === 'waiting' || state === 'streaming'
  const ungrounded = text.trimStart().startsWith(UNGROUNDED_PREFIX)

  return (
    <div className="flex flex-col gap-2">
      <article
        aria-busy={live}
        className={cn(
          'flex max-w-[70ch] flex-col gap-3 rounded-card border bg-surface p-4 md:p-5',
          failed ? 'border-danger' : 'border-border',
        )}
      >
        <header className="flex flex-wrap items-center justify-between gap-2 text-xs text-muted-foreground">
          <span>{format(t.heading, { mode: strings.ai.modes[mode] })}</span>
          {createdAt && <time dateTime={createdAt}>{formatTime(createdAt)}</time>}
        </header>

        {ungrounded && (
          <span className="w-fit rounded-control border border-warning px-2 py-0.5 text-xs text-foreground">
            {t.ungrounded}
          </span>
        )}

        {state === 'waiting' && !text ? (
          <div role="status" className="flex flex-col gap-2">
            <Skeleton className="h-4 w-full" />
            <Skeleton className="h-4 w-11/12" />
            <Skeleton className="h-4 w-3/5" />
            <span className="text-sm text-muted-foreground">
              {usesDocuments ? t.reading : t.composing}
            </span>
          </div>
        ) : state === 'moderated' ? (
          <>
            <p className="text-base leading-relaxed text-foreground">{text}</p>
            <p className="inline-flex items-center gap-1.5 text-xs text-muted-foreground">
              <FunnelIcon size={14} aria-hidden="true" />
              {t.moderated}
            </p>
          </>
        ) : (
          <Markdown
            text={text}
            renderCitation={(index) => {
              const c = byIndex.get(index)
              return c ? (
                <CitationChip
                  citation={c}
                  onOpen={onOpenCitation}
                  active={activeCitation?.chunkId === c.chunkId && activeCitation.index === c.index}
                />
              ) : null
            }}
            tail={
              live ? (
                <span
                  aria-hidden="true"
                  className="ml-0.5 inline-block text-primary motion-safe:animate-pulse"
                >
                  ▍
                </span>
              ) : null
            }
          />
        )}

        {state === 'stopped' && <p className="text-sm text-muted-foreground">{t.stopped}</p>}

        {failed && (
          <div className="flex flex-wrap items-center gap-3 text-sm text-foreground">
            <WarningCircleIcon size={18} aria-hidden="true" className="text-danger" />
            <span>{state === 'timeout' ? t.timeout : t.failed}</span>
            {onRetry && (
              <Button variant="secondary" size="sm" onClick={onRetry}>
                <ArrowClockwiseIcon aria-hidden="true" />
                {t.retry}
              </Button>
            )}
          </div>
        )}

        {used.length > 0 && !live && (
          <p className="border-t border-border pt-3 text-xs text-muted-foreground">
            <span className="mr-1">{t.sources}</span>
            {used.map((c, i) => (
              <span key={`${c.index}-${c.chunkId}`}>
                {i > 0 && ', '}
                <CitationChip citation={c} onOpen={onOpenCitation} />
                <span className="break-all">{c.title}</span>
                {c.page !== null && <> · {pageLabel(c, 'short')}</>}
              </span>
            ))}
          </p>
        )}
      </article>

      {!live && state !== 'moderated' && text && (
        <div className="flex gap-1 text-muted-foreground">
          <Button
            variant="ghost"
            size="icon-sm"
            aria-label={t.copy}
            title={t.copy}
            onClick={() => {
              void navigator.clipboard?.writeText(text).then(() => toast(t.copied))
            }}
          >
            <CopyIcon aria-hidden="true" />
          </Button>
          {onFlashcard && (
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={t.toFlashcard}
              title={t.toFlashcard}
              onClick={onFlashcard}
            >
              <CardsIcon aria-hidden="true" />
            </Button>
          )}
          {onFollowUp && (
            <Button
              variant="ghost"
              size="icon-sm"
              aria-label={t.followUp}
              title={t.followUp}
              onClick={onFollowUp}
            >
              <ArrowBendDownRightIcon aria-hidden="true" />
            </Button>
          )}
        </div>
      )}
    </div>
  )
}
