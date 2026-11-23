import { z } from 'zod'

import { strings } from '@/lib/i18n/vi'

import type { AdminQuestion, QuestionRequest } from './types'

const l = strings.quizBattle.lobby
const e = strings.quizBattle.admin.form.errors

/** Mã phòng: 6 ký tự `[A-HJ-NP-Z2-9]` (không I, O, 0, 1) — như backend. */
export const CODE_RE = /^[A-HJ-NP-Z2-9]{6}$/

/** Bỏ khoảng trắng/gạch, viết hoa (người dùng hay gõ "k7m 2qx"). */
export function normalizeCode(value: string): string {
  return value.replace(/[\s-]/g, '').toUpperCase()
}

export const joinCodeSchema = z.object({
  code: z
    .string()
    .transform(normalizeCode)
    .pipe(z.string().min(1, l.codeRequired).regex(CODE_RE, l.codeFormat)),
})
export type JoinCodeInput = z.input<typeof joinCodeSchema>

export const TEXT_MAX = 500
export const OPTION_MAX = 200
export const EXPLANATION_MAX = 500

const option = z.string().trim().min(1, e.optionRequired).max(OPTION_MAX, e.optionTooLong)

export const questionFormSchema = z
  .object({
    subjectKey: z.string().min(1, e.subjectRequired),
    gradeLevelKey: z.string(),
    text: z.string().trim().min(1, e.textRequired).max(TEXT_MAX, e.textTooLong),
    options: z.tuple([option, option, option, option]),
    correctIndex: z.enum(['0', '1', '2', '3'], { error: e.correctRequired }),
    explanation: z
      .string()
      .trim()
      .min(1, e.explanationRequired)
      .max(EXPLANATION_MAX, e.explanationTooLong),
    isActive: z.boolean(),
  })
  .superRefine((v, ctx) => {
    const seen = new Map<string, number>()
    v.options.forEach((o, i) => {
      const key = o.trim().toLocaleLowerCase('vi')
      if (!key) return
      if (seen.has(key))
        ctx.addIssue({ code: 'custom', path: ['options', i], message: e.optionDuplicate })
      else seen.set(key, i)
    })
  })
export type QuestionFormInput = z.input<typeof questionFormSchema>
export type QuestionFormValues = z.output<typeof questionFormSchema>

export function defaultQuestionValues(q?: AdminQuestion, subjectKey = ''): QuestionFormInput {
  if (!q)
    return {
      subjectKey,
      gradeLevelKey: '',
      text: '',
      options: ['', '', '', ''],
      correctIndex: '' as QuestionFormInput['correctIndex'],
      explanation: '',
      isActive: true,
    }
  const o = [...q.options, '', '', '', ''].slice(0, 4) as [string, string, string, string]
  return {
    subjectKey: q.subjectKey,
    gradeLevelKey: q.gradeLevelKey ?? '',
    text: q.text,
    options: o,
    correctIndex: String(Number(q.correctIndex)) as QuestionFormInput['correctIndex'],
    explanation: q.explanation,
    isActive: q.isActive,
  }
}

export function toQuestionRequest(v: QuestionFormValues): QuestionRequest {
  return {
    subjectKey: v.subjectKey,
    gradeLevelKey: v.gradeLevelKey || null,
    text: v.text,
    options: [...v.options],
    correctIndex: Number(v.correctIndex),
    explanation: v.explanation,
    isActive: v.isActive,
  }
}

/** Mã lỗi server ⇒ trường form. */
export const QUESTION_ERROR_FIELD: Record<
  string,
  'subjectKey' | 'gradeLevelKey' | 'text' | 'options' | 'correctIndex' | 'explanation'
> = {
  'quiz_battle.invalid_subject': 'subjectKey',
  'quiz_battle.invalid_grade': 'gradeLevelKey',
  'quiz_battle.invalid_text': 'text',
  'quiz_battle.question_duplicate': 'text',
  'quiz_battle.invalid_options': 'options',
  'quiz_battle.invalid_correct_index': 'correctIndex',
  'quiz_battle.invalid_explanation': 'explanation',
}
