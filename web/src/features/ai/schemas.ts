import { z } from 'zod'

import { strings } from '@/lib/i18n/vi'

const d = strings.ai.documents
const p = strings.ai.plan
const m = strings.ai.match

export const uploadSchema = z.object({
  title: z.string().trim().max(200),
  bookingId: z.string(),
})
export type UploadValues = z.infer<typeof uploadSchema>

export const noteSchema = z.object({
  title: z.string().trim().min(1, d.noteDialog.titleRequired).max(200),
  text: z.string().trim().min(1, d.noteDialog.textRequired).max(20_000, d.noteDialog.textTooLong),
})
export type NoteValues = z.infer<typeof noteSchema>

export const generateSchema = z.object({
  documentIds: z.array(z.string()),
  topic: z.string().trim().max(200),
  count: z.number().int(),
  difficulty: z.enum(['Easy', 'Medium', 'Hard']),
})
export type GenerateValues = z.infer<typeof generateSchema>

export const planSchema = z.object({
  goal: z.string().trim().min(1, p.goalRequired).max(500, p.goalTooLong),
  subjectId: z.string(),
  weeks: z.number().int().min(1).max(12),
  hoursPerWeek: z.number().int().min(1).max(20),
})
export type PlanValues = z.infer<typeof planSchema>

export const matchSchema = z.object({
  need: z.string().trim().min(1, m.needRequired).max(500, m.needTooLong),
})
export type MatchValues = z.infer<typeof matchSchema>
