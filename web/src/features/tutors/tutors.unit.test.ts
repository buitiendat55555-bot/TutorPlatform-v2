import { describe, expect, it } from 'vitest'

import {
  countActiveFilters,
  parseFilters,
  toApiQuery,
  updateFilters,
  writeFilters,
} from './searchParams'
import { toVideoEmbed } from './videoEmbed'

const catalog = {
  subjects: [{ id: 'sub-toan', slug: 'toan' }],
  grades: [{ id: 'grade-thpt', slug: 'thpt' }],
}

describe('searchParams', () => {
  it('đọc và ghi lại URL đầy đủ bộ lọc', () => {
    const qs =
      'q=lan&mon=toan&cap=thpt&gia-tu=100000&gia-den=500000&sao=4&hinh-thuc=tai-nha&khu-vuc=H%C3%A0+N%E1%BB%99i&sap-xep=price_asc&trang=3'
    const f = parseFilters(new URLSearchParams(qs))
    expect(f).toEqual({
      q: 'lan',
      subject: 'toan',
      grade: 'thpt',
      minRate: 100000,
      maxRate: 500000,
      minRating: 4,
      mode: 'Offline',
      area: 'Hà Nội',
      sort: 'price_asc',
      page: 3,
    })
    expect(parseFilters(writeFilters(f))).toEqual(f)
  })

  it('giá trị lạ trên URL bị bỏ qua, mặc định sắp xếp theo đánh giá, trang 1', () => {
    const f = parseFilters(
      new URLSearchParams('gia-tu=-5&sao=9&hinh-thuc=bay&sap-xep=drop&trang=0'),
    )
    expect(f).toEqual({ sort: 'rating', page: 1 })
    expect(writeFilters(f).toString()).toBe('')
  })

  it('đổi bộ lọc ⇒ về trang 1; đổi trang thì giữ', () => {
    const f = parseFilters(new URLSearchParams('mon=toan&trang=4'))
    expect(updateFilters(f, { mode: 'Online' }).page).toBe(1)
    expect(updateFilters(f, { page: 5 }).page).toBe(5)
  })

  it('đổi slug sang id danh mục khi gọi API, slug lạ bị bỏ', () => {
    const f = parseFilters(new URLSearchParams('mon=toan&cap=khong-co&hinh-thuc=online&sao=4.5'))
    expect(toApiQuery(f, catalog)).toEqual({
      sort: 'rating',
      page: 1,
      pageSize: 10,
      subjectId: 'sub-toan',
      mode: 'Online',
      minRating: 4.5,
    })
    expect(countActiveFilters(f)).toBe(4)
  })
})

describe('toVideoEmbed', () => {
  it.each([
    [
      'https://www.youtube.com/watch?v=dQw4w9WgXcQ',
      'https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ',
    ],
    ['https://youtu.be/dQw4w9WgXcQ?t=3', 'https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ'],
    [
      'https://m.youtube.com/shorts/abc_DEF-12',
      'https://www.youtube-nocookie.com/embed/abc_DEF-12',
    ],
    ['https://vimeo.com/76979871', 'https://player.vimeo.com/video/76979871'],
    ['https://player.vimeo.com/video/76979871', 'https://player.vimeo.com/video/76979871'],
  ])('%s ⇒ dựng lại URL nhúng từ ID', (input, expected) => {
    expect(toVideoEmbed(input)?.embedUrl).toBe(expected)
  })

  it.each([
    'http://www.youtube.com/watch?v=dQw4w9WgXcQ',
    'https://evil.com/watch?v=dQw4w9WgXcQ',
    'https://www.youtube.com.evil.com/watch?v=dQw4w9WgXcQ',
    'https://www.youtube.com/watch?v="><script>',
    'javascript:alert(1)',
    'https://vimeo.com/abc',
    'không phải url',
    '',
    null,
  ])('%s ⇒ không nhúng', (input) => {
    expect(toVideoEmbed(input)).toBeNull()
  })
})
