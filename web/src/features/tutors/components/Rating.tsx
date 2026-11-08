import { StarIcon } from '@phosphor-icons/react'

import { cn } from '@/lib/cn'
import { formatDecimal } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

const t = strings.public.card

/** Một ngôi sao `highlight` + điểm (vd. ★ 4,5) — điểm nhấn cam duy nhất của thẻ gia sư. */
export function RatingValue({
  rating,
  className,
}: {
  rating: number | string
  className?: string
}) {
  const value = formatDecimal(rating)
  return (
    <span
      role="img"
      className={cn('inline-flex items-center gap-1 font-medium text-foreground', className)}
      aria-label={format(t.ratingLabel, { rating: value })}
    >
      <StarIcon weight="fill" size={16} aria-hidden="true" className="text-highlight" />
      <span aria-hidden="true" className="tabular-nums">
        {value}
      </span>
    </span>
  )
}

/** Dãy 5 sao cho từng đánh giá (sao trống dùng viền `muted-foreground`). */
export function StarRow({ rating, className }: { rating: number; className?: string }) {
  return (
    <span
      role="img"
      aria-label={format(t.ratingLabel, { rating: formatDecimal(rating) })}
      className={cn('inline-flex items-center gap-0.5', className)}
    >
      {[1, 2, 3, 4, 5].map((i) => (
        <StarIcon
          key={i}
          size={14}
          aria-hidden="true"
          weight={i <= Math.round(rating) ? 'fill' : 'regular'}
          className={i <= Math.round(rating) ? 'text-highlight' : 'text-muted-foreground'}
        />
      ))}
    </span>
  )
}
