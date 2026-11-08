import { z } from 'zod'

import { strings } from '@/lib/i18n/vi'

const t = strings.admin.tutorDetail

/** Lý do từ chối hồ sơ gia sư: bắt buộc, ≤ 1000 ký tự (khớp `TutorProfile.RejectionReasonMaxLength`). */
export const reasonSchema = z.object({
  reason: z.string().trim().min(1, t.reasonRequired).max(1000, t.reasonTooLong),
})
export type ReasonValues = z.infer<typeof reasonSchema>

const dd = strings.admin.disputes.dialog
const w = strings.admin.withdrawals

/** Giải quyết khiếu nại: chọn giải ngân/hoàn tiền + ghi chú bắt buộc (≤ 2000, `SessionDispute.NoteMaxLength`). */
export const resolveSchema = z.object({
  action: z.enum(['release', 'refund'], { error: dd.actionRequired }),
  note: z.string().trim().min(1, dd.noteRequired).max(2000, dd.noteTooLong),
})
export type ResolveInput = z.input<typeof resolveSchema>
export type ResolveValues = z.output<typeof resolveSchema>

export const approveWithdrawalSchema = z.object({
  reference: z.string().trim().max(100, w.referenceTooLong),
})
export type ApproveWithdrawalValues = z.infer<typeof approveWithdrawalSchema>

export const rejectWithdrawalSchema = z.object({
  reason: z.string().trim().min(1, w.reasonRequired).max(1000, w.reasonTooLong),
})
export type RejectWithdrawalValues = z.infer<typeof rejectWithdrawalSchema>
