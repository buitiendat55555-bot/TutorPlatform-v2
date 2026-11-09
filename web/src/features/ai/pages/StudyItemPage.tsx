import { useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { toast } from 'sonner'

import { getErrorMessage, isApiError } from '@/api/problem'
import { EmptyState } from '@/components/EmptyState'
import { ErrorState } from '@/components/ErrorState'
import { PageHeader } from '@/components/PageHeader'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { format, strings } from '@/lib/i18n/vi'

import type { QuizAttempt } from '../api'
import { ConfirmDelete } from '../components/ConfirmDelete'
import { FlashcardDeck } from '../components/FlashcardDeck'
import { QuizPlayer, QuizResult } from '../components/Quiz'
import { StudyPlanView, SummaryView } from '../components/StudyViews'
import { useDeleteStudyItem, useDocuments, useStudyItem } from '../queries'

const t = strings.ai.study

/** Một nội dung ôn tập `/tro-giang/on-tap/:id`: quiz (làm + kết quả), flashcard, tóm tắt, kế hoạch. */
export function StudyItemPage() {
  const { id = '' } = useParams()
  const navigate = useNavigate()
  const item = useStudyItem(id)
  const documents = useDocuments()
  const remove = useDeleteStudyItem()
  const [attempt, setAttempt] = useState<QuizAttempt | null>(null)
  const [round, setRound] = useState(0)
  const [deleteOpen, setDeleteOpen] = useState(false)

  const back = (
    <Link to="/tro-giang/on-tap" className="hover:text-foreground">
      ← {t.back}
    </Link>
  )

  if (item.isPending)
    return (
      <div role="status" className="flex max-w-2xl flex-col gap-4">
        <span className="sr-only">{strings.common.states.loading}</span>
        <Skeleton className="h-9 w-80 max-w-full" />
        <Skeleton className="h-6 w-3/4" />
        {[0, 1, 2, 3].map((i) => (
          <Skeleton key={i} className="h-14 w-full" />
        ))}
      </div>
    )
  if (item.isError) {
    if (isApiError(item.error) && item.error.status === 404)
      return (
        <EmptyState
          title={t.notFound}
          action={
            <Button asChild variant="secondary">
              <Link to="/tro-giang/on-tap">{t.back}</Link>
            </Button>
          }
        />
      )
    return <ErrorState error={item.error} title={t.itemError} onRetry={() => item.refetch()} />
  }

  const data = item.data
  const titles = data.sourceDocumentIds
    .map((docId) => documents.data?.items.find((d) => d.id === docId)?.title)
    .filter(Boolean)
  const source = titles.length
    ? format(t.createdFrom, { sources: titles.join(', ') })
    : t.createdFromTopic

  return (
    <div className="flex flex-col gap-6">
      <PageHeader
        eyebrow={back}
        title={`${t.kinds[data.kind]} · ${data.title}`}
        description={
          <>
            {source}
            {!data.isMine && ` · ${t.shared}`}
          </>
        }
        actions={
          data.isMine ? (
            <Button variant="secondary" onClick={() => setDeleteOpen(true)}>
              {t.delete}
            </Button>
          ) : undefined
        }
      />

      {data.kind === 'Quiz' && data.quiz && (
        <>
          {attempt ? (
            <QuizResult
              attempt={attempt}
              questions={data.quiz.questions}
              onRetake={() => {
                setAttempt(null)
                setRound((r) => r + 1)
              }}
            />
          ) : (
            <>
              {data.lastAttempt && (
                <p className="text-sm text-muted-foreground tabular-nums">
                  {format(strings.ai.quiz.lastAttempt, {
                    score: Number(data.lastAttempt.score),
                    total: Number(data.lastAttempt.total),
                  })}
                </p>
              )}
              <QuizPlayer
                key={round}
                studyItemId={data.id}
                questions={data.quiz.questions}
                canReveal={data.isMine && data.quiz.questions.every((q) => q.correctIndex !== null)}
                onSubmitted={setAttempt}
              />
            </>
          )}
        </>
      )}
      {data.kind === 'Flashcards' && data.flashcards && (
        <FlashcardDeck deckId={data.id} cards={data.flashcards.cards} />
      )}
      {data.kind === 'Summary' && data.summary && (
        <div className="max-w-3xl">
          <SummaryView summary={data.summary} createdAt={data.createdAt} />
        </div>
      )}
      {data.kind === 'StudyPlan' && data.studyPlan && (
        <div className="max-w-3xl">
          <StudyPlanView id={data.id} plan={data.studyPlan} createdAt={data.createdAt} />
        </div>
      )}

      <ConfirmDelete
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        title={t.deleteTitle}
        body={t.deleteBody}
        confirmLabel={t.delete}
        pending={remove.isPending}
        onConfirm={() =>
          remove.mutate(data.id, {
            onSuccess: () => {
              toast(t.deleted)
              void navigate('/tro-giang/on-tap')
            },
            onError: (e) => toast.error(getErrorMessage(e)),
          })
        }
      />
    </div>
  )
}
