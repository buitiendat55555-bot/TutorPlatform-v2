import { zodResolver } from '@hookform/resolvers/zod'
import { StarIcon } from '@phosphor-icons/react'
import { useState } from 'react'
import { Controller, useForm } from 'react-hook-form'
import { toast } from 'sonner'

import { getErrorMessage } from '@/api/problem'
import { FormField } from '@/components/FormField'
import { InlineAlert } from '@/components/InlineAlert'
import { Button } from '@/components/ui/button'
import {
  Dialog,
  DialogClose,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from '@/components/ui/dialog'
import { Textarea } from '@/components/ui/textarea'
import { useCreateReview } from '@/features/booking/queries'
import { cn } from '@/lib/cn'
import { format, strings } from '@/lib/i18n/vi'

import { reviewSchema, type ReviewValues } from '../schemas'

const t = strings.student.review

/** Chọn 1–5 sao bằng nhóm radio gốc (bàn phím: mũi tên), sao màu `highlight`. */
function StarPicker({
  value,
  onChange,
  invalid,
  describedBy,
}: {
  value: number
  onChange: (v: number) => void
  invalid: boolean
  describedBy?: string
}) {
  const [hover, setHover] = useState(0)
  const shown = hover || value
  return (
    <fieldset aria-describedby={describedBy} aria-invalid={invalid || undefined}>
      <legend className="mb-2 text-sm font-medium text-foreground">{t.rating}</legend>
      <div className="flex gap-1" onMouseLeave={() => setHover(0)}>
        {[1, 2, 3, 4, 5].map((n) => (
          <label
            key={n}
            onMouseEnter={() => setHover(n)}
            className="relative inline-flex size-11 cursor-pointer items-center justify-center rounded-control has-[:focus-visible]:ring-2 has-[:focus-visible]:ring-primary/40"
          >
            <input
              type="radio"
              name="rating"
              value={n}
              checked={value === n}
              onChange={() => onChange(n)}
              className="sr-only"
            />
            <span className="sr-only">{format(t.stars, { count: n })}</span>
            <StarIcon
              size={28}
              aria-hidden="true"
              weight={n <= shown ? 'fill' : 'regular'}
              className={cn(n <= shown ? 'text-highlight' : 'text-muted-foreground')}
            />
          </label>
        ))}
      </div>
    </fieldset>
  )
}

export function ReviewDialog({
  bookingId,
  tutorName,
  open,
  onOpenChange,
}: {
  bookingId: string
  tutorName: string
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const review = useCreateReview(bookingId)
  const {
    control,
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<ReviewValues>({
    resolver: zodResolver(reviewSchema),
    defaultValues: { rating: 0, comment: '' },
  })

  const change = (next: boolean) => {
    if (!next) {
      reset()
      review.reset()
    }
    onOpenChange(next)
  }

  const submit = handleSubmit((values) =>
    review.mutate(
      { rating: values.rating, comment: values.comment || null },
      {
        onSuccess: () => {
          toast.success(t.success)
          change(false)
        },
      },
    ),
  )

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent>
        <form noValidate onSubmit={submit} className="grid gap-5">
          <DialogHeader>
            <DialogTitle>{t.title}</DialogTitle>
            <DialogDescription>{format(t.description, { name: tutorName })}</DialogDescription>
          </DialogHeader>
          {review.isError && <InlineAlert>{getErrorMessage(review.error)}</InlineAlert>}
          <div>
            <Controller
              control={control}
              name="rating"
              render={({ field }) => (
                <StarPicker
                  value={field.value}
                  onChange={field.onChange}
                  invalid={Boolean(errors.rating)}
                  describedBy={errors.rating ? 'review-rating-error' : undefined}
                />
              )}
            />
            {errors.rating && (
              <p id="review-rating-error" className="mt-2 text-sm text-danger">
                {errors.rating.message}
              </p>
            )}
          </div>
          <FormField label={t.comment} error={errors.comment?.message}>
            <Textarea rows={4} placeholder={t.commentPlaceholder} {...register('comment')} />
          </FormField>
          <DialogFooter>
            <DialogClose asChild>
              <Button type="button" variant="secondary">
                {strings.common.actions.cancel}
              </Button>
            </DialogClose>
            <Button type="submit" disabled={review.isPending}>
              {review.isPending ? t.submitting : t.submit}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  )
}
