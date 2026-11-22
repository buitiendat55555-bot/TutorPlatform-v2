import { z } from 'zod'

import { isApiError, toFieldName } from '@/api/problem'
import { strings } from '@/lib/i18n/vi'

import type { AdminBlogPost, BlogPostRequest } from './queries'

const e = strings.blog.admin.form.errors

/** Giới hạn khớp miền backend (`BlogPost`). */
export const LIMITS = {
  title: 200,
  summary: 500,
  body: 50_000,
  cover: 500,
  slugMin: 3,
  slugMax: 100,
  tags: 5,
  tag: 30,
} as const

const SLUG_RE = /^[a-z0-9]+(?:-[a-z0-9]+)*$/
const TAG_RE = /^[\p{L}\p{N}][\p{L}\p{N}_ -]*$/u

/** `"Học online, Mẹo học tập ,học online"` ⇒ `["học online", "mẹo học tập"]` (chữ thường, bỏ trùng). */
export function parseTags(value: string): string[] {
  const out: string[] = []
  for (const raw of value.split(',')) {
    const tag = raw.trim().toLowerCase()
    if (tag && !out.includes(tag)) out.push(tag)
  }
  return out
}

/** URL ảnh bìa hợp lệ: tuyệt đối, https, có host, không user:pass, không khoảng trắng, ≤ 500 ký tự. */
export function isHttpsUrl(value: string): boolean {
  if (value.length > LIMITS.cover || /\s/.test(value)) return false
  try {
    const url = new URL(value)
    return url.protocol === 'https:' && url.hostname.length > 0 && !url.username && !url.password
  } catch {
    return false
  }
}

export const blogFormSchema = z.object({
  title: z.string().trim().min(1, e.titleRequired).max(LIMITS.title, e.titleRequired),
  slug: z
    .string()
    .trim()
    .refine(
      (v) =>
        v === '' || (v.length >= LIMITS.slugMin && v.length <= LIMITS.slugMax && SLUG_RE.test(v)),
      e.slugFormat,
    ),
  summary: z.string().trim().min(1, e.summaryRequired).max(LIMITS.summary, e.summaryRequired),
  bodyMarkdown: z.string().trim().min(1, e.bodyRequired).max(LIMITS.body, e.bodyRequired),
  coverImageUrl: z
    .string()
    .trim()
    .refine((v) => v === '' || isHttpsUrl(v), e.coverHttps),
  tags: z
    .string()
    .refine((v) => parseTags(v).length <= LIMITS.tags, e.tagsCount)
    .refine(
      (v) => parseTags(v).every((t) => t.length <= LIMITS.tag && TAG_RE.test(t)),
      e.tagFormat,
    ),
  publish: z.boolean(),
})
export type BlogFormValues = z.infer<typeof blogFormSchema>

export const FIELDS = [
  'title',
  'slug',
  'summary',
  'bodyMarkdown',
  'coverImageUrl',
  'tags',
] as const satisfies readonly (keyof BlogFormValues)[]
export type BlogField = (typeof FIELDS)[number]

export function defaultFormValues(post?: AdminBlogPost): BlogFormValues {
  return {
    title: post?.title ?? '',
    slug: post?.slug ?? '',
    summary: post?.summary ?? '',
    bodyMarkdown: post?.bodyMarkdown ?? '',
    coverImageUrl: post?.coverImageUrl ?? '',
    tags: post?.tags.join(', ') ?? '',
    publish: false,
  }
}

export function toBlogRequest(v: BlogFormValues): BlogPostRequest {
  return {
    title: v.title.trim(),
    slug: v.slug.trim() || null,
    summary: v.summary.trim(),
    bodyMarkdown: v.bodyMarkdown,
    coverImageUrl: v.coverImageUrl.trim() || null,
    tags: parseTags(v.tags),
    publish: v.publish,
  }
}

/** Mã lỗi nghiệp vụ của server ⇒ trường form. */
export const SERVER_ERROR_FIELD: Record<string, BlogField> = {
  'blog.slug_taken': 'slug',
  'blog.invalid_slug': 'slug',
  'blog.invalid_title': 'title',
  'blog.invalid_summary': 'summary',
  'blog.invalid_body': 'bodyMarkdown',
  'blog.invalid_cover_image': 'coverImageUrl',
  'blog.invalid_tags': 'tags',
}

/**
 * Lỗi theo trường từ `validation_failed`: khoá dạng `body.title` (validator lồng trong command)
 * hoặc `title` ⇒ tên trường form. Trả các cặp đã khớp.
 */
export function fieldErrorsFrom(error: unknown): [BlogField, string][] {
  if (!isApiError(error) || !error.errors) return []
  const out: [BlogField, string][] = []
  for (const [key, messages] of Object.entries(error.errors)) {
    const name = toFieldName(key).replace(/^body\./, '') as BlogField
    if ((FIELDS as readonly string[]).includes(name) && messages[0]) out.push([name, messages[0]])
  }
  return out
}
