import { z } from 'zod'

import { strings } from '@/lib/i18n/vi'

const t = strings.admin.tutorDetail

/** Lý do từ chối hồ sơ gia sư: bắt buộc, ≤ 1000 ký tự (khớp `TutorProfile.RejectionReasonMaxLength`). */
export const reasonSchema = z.object({
  reason: z.string().trim().min(1, t.reasonRequired).max(1000, t.reasonTooLong),
})
export type ReasonValues = z.infer<typeof reasonSchema>
