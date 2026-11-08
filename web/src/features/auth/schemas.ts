import { z } from 'zod'

import { strings } from '@/lib/i18n/vi'

const v = strings.auth.validation

/** Khớp quy tắc backend (AuthValidationRules + Identity): email ≤ 256, mật khẩu 8–128 có chữ số. */
const email = z
  .string()
  .trim()
  .min(1, v.emailRequired)
  .max(256, v.emailInvalid)
  .pipe(z.email(v.emailInvalid))

const requiredPassword = z.string().min(1, v.passwordRequired).max(128, v.passwordMax)

const newPassword = z
  .string()
  .min(1, v.passwordRequired)
  .min(8, v.passwordMin)
  .max(128, v.passwordMax)
  .regex(/\d/, v.passwordDigit)

export const loginSchema = z.object({ email, password: requiredPassword })
export type LoginValues = z.infer<typeof loginSchema>

export const registerSchema = z.object({
  role: z.enum(['Student', 'Tutor']),
  fullName: z.string().trim().min(2, v.fullNameLength).max(100, v.fullNameLength),
  email,
  password: newPassword,
})
export type RegisterValues = z.infer<typeof registerSchema>

export const confirmEmailSchema = z.object({ password: requiredPassword })
export type ConfirmEmailValues = z.infer<typeof confirmEmailSchema>

export const forgotPasswordSchema = z.object({ email })
export type ForgotPasswordValues = z.infer<typeof forgotPasswordSchema>

export const resetPasswordSchema = z
  .object({ newPassword, confirmPassword: z.string().min(1, v.passwordRequired) })
  .refine((d) => d.newPassword === d.confirmPassword, {
    message: v.passwordMismatch,
    path: ['confirmPassword'],
  })
export type ResetPasswordValues = z.infer<typeof resetPasswordSchema>
