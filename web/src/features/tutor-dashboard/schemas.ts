import { z } from 'zod'

import { format, strings } from '@/lib/i18n/vi'

const f = strings.tutor.profile.form
const c = strings.tutor.certificates

export const MAX_HOURLY_RATE = 10_000_000
export const MAX_CERT_BYTES = 5 * 1024 * 1024
export const MAX_CERTS = 10
export const CERT_TYPES = ['application/pdf', 'image/jpeg', 'image/png'] as const
const CERT_EXT = /\.(pdf|jpe?g|png)$/i

const VIDEO_HOSTS = new Set([
  'youtube.com',
  'www.youtube.com',
  'm.youtube.com',
  'youtu.be',
  'vimeo.com',
  'www.vimeo.com',
  'player.vimeo.com',
])

/** Khớp `TutorProfile.IsAllowedIntroVideoUrl` của backend: https, không cổng/user-info, host YouTube/Vimeo. */
export function isAllowedVideoUrl(raw: string): boolean {
  if (raw.length > 500) return false
  try {
    const url = new URL(raw)
    return (
      url.protocol === 'https:' &&
      !url.port &&
      !url.username &&
      !url.password &&
      VIDEO_HOSTS.has(url.hostname.toLowerCase())
    )
  } catch {
    return false
  }
}

/** Ô nhập số tiền: bỏ dấu chấm/khoảng trắng ngăn cách (`250.000` ⇒ 250000). */
const moneyInput = z.preprocess(
  (v) => (typeof v === 'string' ? Number(v.replace(/[.\s,]/g, '') || Number.NaN) : v),
  z
    .number({ error: f.hourlyRateInvalid })
    .int(f.hourlyRateInvalid)
    .min(1, f.hourlyRateInvalid)
    .max(MAX_HOURLY_RATE, f.hourlyRateInvalid),
)

export const profileSchema = z
  .object({
    hourlyRate: moneyInput,
    teachingMode: z.enum(['Online', 'Offline', 'Both']),
    yearsOfExperience: z.preprocess(
      (v) => (v === '' ? Number.NaN : Number(v)),
      z
        .number({ error: f.experienceInvalid })
        .int(f.experienceInvalid)
        .min(0, f.experienceInvalid)
        .max(80, f.experienceInvalid),
    ),
    area: z.string().trim().max(200, f.areaTooLong),
    bio: z.string().trim().max(4000, f.bioTooLong),
    introVideoUrl: z
      .string()
      .trim()
      .refine((v) => v === '' || isAllowedVideoUrl(v), f.videoInvalid),
  })
  .refine((v) => v.teachingMode === 'Online' || v.area.length > 0, {
    path: ['area'],
    message: f.areaRequired,
  })

export type ProfileInput = z.input<typeof profileSchema>
export type ProfileValues = z.output<typeof profileSchema>

export const certificateTitleSchema = z.object({
  title: z.string().trim().min(1, c.titleRequired).max(200, c.titleTooLong),
})
export type CertificateTitleValues = z.infer<typeof certificateTitleSchema>

/**
 * Chặn sớm phía client (máy chủ vẫn kiểm nội dung tệp — nguồn sự thật): loại MIME hoặc đuôi
 * PDF/JPEG/PNG, ≤ 5 MB. Trả thông điệp lỗi hoặc `null` nếu hợp lệ.
 */
export function validateCertificateFile(file: File): string | null {
  const typeOk =
    (CERT_TYPES as readonly string[]).includes(file.type) ||
    (file.type === '' && CERT_EXT.test(file.name))
  if (!typeOk) return format(c.badType, { name: file.name })
  if (file.size > MAX_CERT_BYTES) return format(c.tooLarge, { name: file.name })
  return null
}

const d = strings.tutor.decision

/** Từ chối lịch: API cho phép bỏ trống nhưng web bắt buộc để học viên biết lý do (Task 7). */
export const rejectBookingSchema = z.object({
  reason: z.string().trim().min(1, d.reasonRequired).max(1000, d.reasonTooLong),
})
export type RejectBookingValues = z.infer<typeof rejectBookingSchema>
