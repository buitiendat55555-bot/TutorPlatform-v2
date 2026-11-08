import { z } from 'zod'

import { strings } from '@/lib/i18n/vi'

import { DURATIONS, MAX_WEEKS } from './slots'

const t = strings.booking.wizard

/** Bước 1: cặp môn–cấp (`subjectId:gradeLevelId`) + hình thức. */
export const subjectStepSchema = z.object({
  subjectKey: z.string().regex(/^[^:]+:[^:]+$/, t.subjectRequired),
  mode: z.enum(['Online', 'Offline'], { error: t.modeRequired }),
})
export type SubjectStepValues = z.infer<typeof subjectStepSchema>

/** Bước 2: thời lượng, lặp hằng tuần và giờ bắt đầu (ISO UTC). */
export const timeStepSchema = z.object({
  duration: z.number().refine((d) => (DURATIONS as readonly number[]).includes(d)),
  recurring: z.boolean(),
  weeks: z.number().int().min(2).max(MAX_WEEKS),
  startsAt: z.string().min(1, t.slotRequired),
})
export type TimeStepValues = z.infer<typeof timeStepSchema>
