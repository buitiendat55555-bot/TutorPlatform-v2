import { http, HttpResponse } from 'msw'

import type { components } from '@/api/generated/schema'
import { apiUrl } from '@/test/msw'

type TutorSummary = components['schemas']['TutorSummaryDto']
type TutorProfile = components['schemas']['PublicTutorProfileDto']

export const subjects = [
  { id: 'sub-toan', name: 'Toán', slug: 'toan' },
  { id: 'sub-ielts', name: 'IELTS', slug: 'ielts' },
  { id: 'sub-ly', name: 'Vật lý', slug: 'vat-ly' },
]

export const grades = [
  { id: 'grade-thcs', name: 'THCS', slug: 'thcs', sortOrder: 2 },
  { id: 'grade-thpt', name: 'THPT', slug: 'thpt', sortOrder: 3 },
]

export const TUTOR_ID = '33333333-3333-4333-8333-333333333333'

export function tutorSummary(overrides: Partial<TutorSummary> = {}): TutorSummary {
  return {
    id: TUTOR_ID,
    fullName: 'Nguyễn Thị Lan',
    bio: 'Dạy chắc gốc, luyện đề thi vào 10.',
    hourlyRate: 250000,
    teachingMode: 'Both',
    area: 'Hà Nội',
    yearsOfExperience: 6,
    ratingAverage: 4.5,
    reviewCount: 2,
    subjects: [
      {
        subjectId: 'sub-toan',
        subjectName: 'Toán',
        gradeLevelId: 'grade-thcs',
        gradeLevelName: 'THCS',
      },
      {
        subjectId: 'sub-toan',
        subjectName: 'Toán',
        gradeLevelId: 'grade-thpt',
        gradeLevelName: 'THPT',
      },
    ],
    ...overrides,
  }
}

export function tutorProfile(overrides: Partial<TutorProfile> = {}): TutorProfile {
  const { subjects: s, ...summary } = tutorSummary()
  return {
    ...summary,
    subjects: s,
    introVideoUrl: 'https://www.youtube.com/watch?v=dQw4w9WgXcQ',
    availability: [
      { dayOfWeek: 'Monday', startTime: '18:00:00', endTime: '21:00:00' },
      { dayOfWeek: 'Wednesday', startTime: '18:00:00', endTime: '21:00:00' },
      { dayOfWeek: 'Saturday', startTime: '08:00:00', endTime: '11:00:00' },
    ],
    ...overrides,
  }
}

export function paged<T>(items: T[], page = 1, pageSize = 10, totalCount = items.length) {
  return { items, page, pageSize, totalCount, totalPages: Math.ceil(totalCount / pageSize) }
}

/** Handler danh mục môn/cấp dùng chung. */
export const catalogHandlers = [
  http.get(apiUrl('/api/catalog/subjects'), () => HttpResponse.json(subjects)),
  http.get(apiUrl('/api/catalog/grade-levels'), () => HttpResponse.json(grades)),
]
