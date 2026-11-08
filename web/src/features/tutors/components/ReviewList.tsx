import { DateTime } from '@/components/DateTime'
import { ErrorState } from '@/components/ErrorState'
import { Button } from '@/components/ui/button'
import { Skeleton } from '@/components/ui/skeleton'
import { strings } from '@/lib/i18n/vi'

import { useTutorReviews } from '../queries'
import { StarRow } from './Rating'

const t = strings.public.profile

/** Danh sách đánh giá (thiết kế §4.3): tải thêm từng trang 5 mục, nhận xét hiển thị dạng chữ. */
export function ReviewList({ tutorId }: { tutorId: string }) {
  const reviews = useTutorReviews(tutorId)

  if (reviews.isPending) {
    return (
      <div aria-hidden="true" className="flex flex-col gap-4">
        {[0, 1].map((i) => (
          <div key={i} className="flex flex-col gap-2 border-t border-border pt-4">
            <Skeleton className="h-4 w-48" />
            <Skeleton className="h-4 w-full max-w-lg" />
          </div>
        ))}
      </div>
    )
  }
  if (reviews.isError) {
    return (
      <ErrorState error={reviews.error} title={t.reviewsError} onRetry={() => reviews.refetch()} />
    )
  }

  const items = reviews.data.pages.flatMap((p) => p.items)
  if (items.length === 0) {
    return <p className="text-muted-foreground">{t.reviewsEmpty}</p>
  }

  return (
    <div className="flex flex-col gap-4">
      <ul className="flex flex-col">
        {items.map((r) => (
          <li key={r.id} className="flex flex-col gap-2 border-t border-border py-4">
            <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-sm">
              <span className="font-semibold text-foreground">{r.studentName}</span>
              <DateTime value={r.createdAt} format="date" className="text-muted-foreground" />
              <StarRow rating={Number(r.rating)} />
            </div>
            {r.comment && (
              <p className="max-w-[70ch] whitespace-pre-wrap text-foreground">{r.comment}</p>
            )}
          </li>
        ))}
      </ul>
      {reviews.hasNextPage && (
        <Button
          variant="secondary"
          className="self-start"
          disabled={reviews.isFetchingNextPage}
          onClick={() => reviews.fetchNextPage()}
        >
          {t.moreReviews}
        </Button>
      )}
    </div>
  )
}
