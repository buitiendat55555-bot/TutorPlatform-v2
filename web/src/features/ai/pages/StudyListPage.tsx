import { CardsIcon, ExamIcon, ListBulletsIcon, PathIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'

import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { cn } from '@/lib/cn'
import { formatShortDay } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import type { StudyItemKind, StudyItemSummary } from '../api'
import { AiUnavailableBanner } from '../components/AiStatusParts'
import { GenerateDialog } from '../components/GenerateDialog'
import { useAiStatus, useStudyItems } from '../queries'

const t = strings.ai.study
const KINDS: StudyItemKind[] = ['Quiz', 'Flashcards', 'Summary', 'StudyPlan']
const ICON = {
  Quiz: ExamIcon,
  Flashcards: CardsIcon,
  Summary: ListBulletsIcon,
  StudyPlan: PathIcon,
}

function ItemRow({ item }: { item: StudyItemSummary }) {
  const Icon = ICON[item.kind]
  return (
    <li>
      <Link
        to={item.kind === 'StudyPlan' ? '/tro-giang/ke-hoach' : `/tro-giang/on-tap/${item.id}`}
        className="grid grid-cols-[auto_minmax(0,1fr)_auto] items-center gap-x-3 gap-y-0.5 p-4 outline-none hover:bg-accent focus-visible:ring-2 focus-visible:ring-primary/40"
      >
        <Icon size={20} aria-hidden="true" className="row-span-2 text-primary" />
        <span className="truncate font-medium text-foreground">{item.title}</span>
        <span className="text-sm text-muted-foreground tabular-nums">
          {formatShortDay(item.createdAt)}
        </span>
        <span className="col-start-2 text-sm text-muted-foreground">
          {t.kinds[item.kind]} · {format(t.count[item.kind], { count: Number(item.itemCount) })}
          {!item.isMine && ` · ${t.shared}`}
        </span>
      </Link>
    </li>
  )
}

/** Ôn tập `/tro-giang/on-tap`: danh sách quiz/flashcard/tóm tắt, tạo mới (`?tao=flashcard&chu-de=`). */
export function StudyListPage() {
  const [params, setParams] = useSearchParams()
  const [kind, setKind] = useState<StudyItemKind | undefined>()
  const status = useAiStatus()
  const items = useStudyItems({ kind })
  const create = params.get('tao')
  const createKind = create === 'flashcard' ? 'Flashcards' : create === 'quiz' ? 'Quiz' : null
  const topic = params.get('chu-de') ?? ''
  const openCreate = (k: 'quiz' | 'flashcard') => setParams({ tao: k }, { replace: true })
  const closeCreate = () => setParams({}, { replace: true })
  const locked = !!status.data && !status.data.available

  return (
    <div className="flex flex-col gap-6">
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
            <Button variant="secondary" disabled={locked} onClick={() => openCreate('flashcard')}>
              {t.newFlashcards}
            </Button>
            <Button disabled={locked} onClick={() => openCreate('quiz')}>
              {t.newQuiz}
            </Button>
          </>
        }
      />
      <AiUnavailableBanner status={status.data} onRecheck={() => void status.refetch()} />

      <div
        role="radiogroup"
        aria-label={t.filterLabel}
        className="flex [scrollbar-width:none] gap-1 overflow-x-auto"
      >
        {[undefined, ...KINDS].map((k) => (
          <button
            key={k ?? 'all'}
            type="button"
            role="radio"
            aria-checked={kind === k}
            onClick={() => setKind(k)}
            className={cn(
              'min-h-11 shrink-0 rounded-control border px-3 text-sm outline-none focus-visible:ring-2 focus-visible:ring-primary/40 sm:min-h-9',
              kind === k
                ? 'border-primary bg-primary-soft font-semibold text-primary'
                : 'border-border text-muted-foreground hover:text-foreground',
            )}
          >
            {k ? t.kinds[k] : t.all}
          </button>
        ))}
      </div>

      {items.isPending ? (
        <div role="status" className="flex flex-col gap-3">
          <span className="sr-only">{strings.common.states.loading}</span>
          {[0, 1, 2].map((i) => (
            <Skeleton key={i} className="h-16 w-full rounded-card" />
          ))}
        </div>
      ) : items.isError ? (
        <ErrorState error={items.error} title={t.error} onRetry={() => items.refetch()} />
      ) : items.data.items.length === 0 ? (
        <EmptyState
          title={t.emptyTitle}
          description={t.emptyBody}
          action={
            <Button disabled={locked} onClick={() => openCreate('quiz')}>
              {t.newQuiz}
            </Button>
          }
        />
      ) : (
        <ul className="flex flex-col divide-y divide-border overflow-hidden rounded-card border border-border bg-surface">
          {items.data.items.map((item) => (
            <ItemRow key={item.id} item={item} />
          ))}
        </ul>
      )}

      {createKind && (
        <GenerateDialog
          key={`${createKind}-${topic}`}
          kind={createKind}
          open
          onOpenChange={(open) => !open && closeCreate()}
          initialTopic={topic}
        />
      )}
    </div>
  )
}
