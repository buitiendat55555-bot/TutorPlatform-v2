import { z } from 'zod'

import { fromVnLocal, toVnDate } from '@/lib/format'
import { format, strings } from '@/lib/i18n/vi'

import { LIMITS, isValidScore, parseScoreInput } from './rules'

const t = strings.assignments

export const submissionSchema = z.object({
  text: z
    .string()
    .trim()
    .min(1, t.submit.required)
    .max(LIMITS.submission, format(t.submit.tooLong, { max: LIMITS.submission })),
})
export type SubmissionValues = z.infer<typeof submissionSchema>

export function gradeSchema(max: number) {
  return z.object({
    score: z
      .string()
      .trim()
      .min(1, t.grade.scoreRequired)
      .refine((v) => isValidScore(parseScoreInput(v), max), format(t.grade.scoreInvalid, { max })),
    feedback: z
      .string()
      .trim()
      .max(LIMITS.feedback, format(t.grade.feedbackTooLong, { max: LIMITS.feedback })),
  })
}
export type GradeValues = z.infer<ReturnType<typeof gradeSchema>>

const DATE_RE = /^\d{4}-\d{2}-\d{2}$/
const TIME_RE = /^\d{2}:\d{2}$/

/** Ngày + giờ nhập theo giờ Việt Nam (`YYYY-MM-DD`, `HH:mm`) ⇒ thời điểm UTC. */
export function vnLocalToDate(date: string, time: string): Date | null {
  if (!DATE_RE.test(date) || !TIME_RE.test(time)) return null
  const [y, mo, d] = date.split('-').map(Number) as [number, number, number]
  const [h, mi] = time.split(':').map(Number) as [number, number]
  return fromVnLocal(y, mo, d, h, mi)
}

export function createAssignmentSchema(now: () => number = Date.now) {
  return z
    .object({
      title: z
        .string()
        .trim()
        .min(1, t.create.titleRequired)
        .max(LIMITS.title, format(t.create.titleTooLong, { max: LIMITS.title })),
      instructions: z
        .string()
        .trim()
        .min(1, t.create.instructionsRequired)
        .max(
          LIMITS.instructions,
          format(t.create.instructionsTooLong, { max: LIMITS.instructions }),
        ),
      dueDate: z.string().min(1, t.create.dueRequired),
      dueTime: z.string().min(1, t.create.dueRequired),
    })
    .superRefine((v, ctx) => {
      const due = vnLocalToDate(v.dueDate, v.dueTime)
      if (!due) {
        ctx.addIssue({ code: 'custom', path: ['dueDate'], message: t.create.dueRequired })
        return
      }
      if (due.getTime() <= now())
        ctx.addIssue({ code: 'custom', path: ['dueDate'], message: t.create.duePast })
    })
}
export type CreateAssignmentValues = z.infer<ReturnType<typeof createAssignmentSchema>>

const pad = (n: number) => String(n).padStart(2, '0')

/** Giá trị mặc định cho ô hạn nộp: 7 ngày sau, 21:00 giờ Việt Nam. */
export function defaultDue(now: number = Date.now()): { dueDate: string; dueTime: string } {
  const p = toVnDate(now + 7 * 24 * 60 * 60_000)
  return { dueDate: `${p.year}-${pad(p.month)}-${pad(p.day)}`, dueTime: '21:00' }
}
