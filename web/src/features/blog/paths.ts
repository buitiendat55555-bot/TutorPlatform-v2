/** Đường dẫn và tham số URL của blog (tiếng Việt không dấu, W18). */
export const BLOG_PATH = '/blog'
export const ADMIN_BLOG_PATH = '/quan-tri/blog'
export const TAG_PARAM = 'chu-de'
export const QUERY_PARAM = 'q'
export const PAGE_PARAM = 'trang'

export const blogPostPath = (slug: string) => `${BLOG_PATH}/${encodeURIComponent(slug)}`

export function blogListPath(next: { tag?: string; q?: string; page?: number } = {}): string {
  const p = new URLSearchParams()
  if (next.q) p.set(QUERY_PARAM, next.q)
  if (next.tag) p.set(TAG_PARAM, next.tag)
  if (next.page && next.page > 1) p.set(PAGE_PARAM, String(next.page))
  const s = p.toString()
  return s ? `${BLOG_PATH}?${s}` : BLOG_PATH
}
