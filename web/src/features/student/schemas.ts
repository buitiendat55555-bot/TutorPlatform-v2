import { z } from 'zod'

import { strings } from '@/lib/i18n/vi'

const s = strings.student

export const cancelSchema = z.object({
  reason: z.string().trim().max(1000, s.cancel.reasonTooLong),
})
export type CancelValues = z.infer<typeof cancelSchema>

export const reviewSchema = z.object({
  rating: z.number({ error: s.review.ratingRequired }).int().min(1, s.review.ratingRequired).max(5),
  comment: z.string().trim().max(2000, s.review.commentTooLong),
})
export type ReviewValues = z.infer<typeof reviewSchema>

export const disputeSchema = z.object({
  reason: z.string().trim().min(1, s.dispute.reasonRequired).max(2000, s.dispute.reasonTooLong),
})
export type DisputeValues = z.infer<typeof disputeSchema>
