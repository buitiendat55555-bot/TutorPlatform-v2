import type { operations } from '@/api/generated/schema'

/**
 * Bộ lọc tìm gia sư đồng bộ với URL (W12). Khoá URL tiếng Việt không dấu cho link dễ đọc
 * (`/tim-gia-su?mon=toan&cap=thpt&hinh-thuc=online&trang=2`); môn/cấp dùng `slug` của danh mục,
 * đổi sang id khi gọi API.
 */
export const SORTS = ['rating', 'price_asc', 'price_desc', 'experience', 'newest'] as const
export type TutorSort = (typeof SORTS)[number]

export type ModeFilter = 'Online' | 'Offline'

export interface TutorFilters {
  subject?: string
  grade?: string
  minRate?: number
  maxRate?: number
  minRating?: number
  mode?: ModeFilter
  area?: string
  q?: string
  sort: TutorSort
  page: number
}

export const PAGE_SIZE = 10
export const RATING_OPTIONS = [3, 4, 4.5] as const

const KEYS = {
  subject: 'mon',
  grade: 'cap',
  minRate: 'gia-tu',
  maxRate: 'gia-den',
  minRating: 'sao',
  mode: 'hinh-thuc',
  area: 'khu-vuc',
  q: 'q',
  sort: 'sap-xep',
  page: 'trang',
} as const

const MODE_TO_URL: Record<ModeFilter, string> = { Online: 'online', Offline: 'tai-nha' }

function text(value: string | null, max = 100): string | undefined {
  const v = value?.trim()
  return v ? v.slice(0, max) : undefined
}

function nonNegativeInt(value: string | null): number | undefined {
  if (!value || !/^\d{1,9}$/.test(value)) return undefined
  return Number(value)
}

export function parseFilters(params: URLSearchParams): TutorFilters {
  const sort = params.get(KEYS.sort)
  const mode = params.get(KEYS.mode)
  const rating = Number(params.get(KEYS.minRating))
  const page = nonNegativeInt(params.get(KEYS.page))
  return {
    subject: text(params.get(KEYS.subject), 60),
    grade: text(params.get(KEYS.grade), 60),
    minRate: nonNegativeInt(params.get(KEYS.minRate)),
    maxRate: nonNegativeInt(params.get(KEYS.maxRate)),
    minRating: rating >= 1 && rating <= 5 ? rating : undefined,
    mode: mode === 'online' ? 'Online' : mode === 'tai-nha' ? 'Offline' : undefined,
    area: text(params.get(KEYS.area)),
    q: text(params.get(KEYS.q)),
    sort: (SORTS as readonly string[]).includes(sort ?? '') ? (sort as TutorSort) : 'rating',
    page: page && page >= 1 ? page : 1,
  }
}

/** Bộ lọc ⇒ query string (bỏ giá trị mặc định để link gọn). */
export function writeFilters(filters: TutorFilters): URLSearchParams {
  const out = new URLSearchParams()
  const set = (key: string, value: string | number | undefined) => {
    if (value !== undefined && value !== '') out.set(key, String(value))
  }
  set(KEYS.q, filters.q)
  set(KEYS.subject, filters.subject)
  set(KEYS.grade, filters.grade)
  set(KEYS.minRate, filters.minRate)
  set(KEYS.maxRate, filters.maxRate)
  set(KEYS.minRating, filters.minRating)
  set(KEYS.mode, filters.mode && MODE_TO_URL[filters.mode])
  set(KEYS.area, filters.area)
  if (filters.sort !== 'rating') set(KEYS.sort, filters.sort)
  if (filters.page > 1) set(KEYS.page, filters.page)
  return out
}

/** Đổi bộ lọc (không phải trang) ⇒ luôn về trang 1. */
export function updateFilters(current: TutorFilters, patch: Partial<TutorFilters>): TutorFilters {
  return { ...current, ...patch, page: 'page' in patch ? (patch.page ?? 1) : 1 }
}

export function clearFilters(current: TutorFilters): TutorFilters {
  return { sort: current.sort, page: 1, q: current.q }
}

/** Số bộ lọc đang bật (không tính từ khoá và sắp xếp) — nhãn nút "Bộ lọc · 2" trên mobile. */
export function countActiveFilters(f: TutorFilters): number {
  return [f.subject, f.grade, f.minRate ?? f.maxRate, f.minRating, f.mode, f.area].filter(
    (v) => v !== undefined,
  ).length
}

export type SearchQuery = NonNullable<operations['SearchTutors']['parameters']['query']>

interface CatalogLookup {
  subjects?: readonly { id: string; slug: string }[]
  grades?: readonly { id: string; slug: string }[]
}

/** Bộ lọc ⇒ tham số `GET /api/tutors`. Slug không có trong danh mục bị bỏ qua. */
export function toApiQuery(f: TutorFilters, catalog: CatalogLookup): SearchQuery {
  const query: SearchQuery = { sort: f.sort, page: f.page, pageSize: PAGE_SIZE }
  const subjectId = catalog.subjects?.find((s) => s.slug === f.subject)?.id
  const gradeId = catalog.grades?.find((g) => g.slug === f.grade)?.id
  if (subjectId) query.subjectId = subjectId
  if (gradeId) query.gradeLevelId = gradeId
  if (f.minRate !== undefined) query.minRate = f.minRate
  if (f.maxRate !== undefined) query.maxRate = f.maxRate
  if (f.minRating !== undefined) query.minRating = f.minRating
  if (f.mode) query.mode = f.mode
  if (f.area) query.area = f.area
  if (f.q) query.q = f.q
  return query
}
