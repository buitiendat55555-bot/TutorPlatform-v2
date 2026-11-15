import { screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { paged, TUTOR_ID, tutorProfile } from '@/test/fixtures/tutors'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

const review = (i: number) => ({
  id: `r${i}`,
  studentName: `Học viên ${i}`,
  rating: 5,
  comment: `Nhận xét ${i}`,
  createdAt: '2026-11-02T03:00:00Z',
})

function mockProfile(profile = tutorProfile(), totalReviews = 2) {
  server.use(
    http.get(apiUrl(`/api/tutors/${TUTOR_ID}`), () => HttpResponse.json(profile)),
    http.get(apiUrl(`/api/tutors/${TUTOR_ID}/reviews`), ({ request }) => {
      const page = Number(new URL(request.url).searchParams.get('page'))
      const start = (page - 1) * 5
      const items = Array.from({ length: Math.max(0, Math.min(5, totalReviews - start)) }, (_, i) =>
        review(start + i + 1),
      )
      return HttpResponse.json(paged(items, page, 5, totalReviews))
    }),
    http.get(apiUrl(`/api/tutors/${TUTOR_ID}/busy`), () => HttpResponse.json([])),
  )
}

describe('TutorProfilePage', () => {
  it('hiển thị hồ sơ, giá, lịch rảnh và đánh giá', async () => {
    mockProfile()
    renderRoute(`/gia-su/${TUTOR_ID}`)
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Nguyễn Thị Lan' }),
    ).toBeInTheDocument()
    expect(screen.getAllByText(/250\.000/).length).toBeGreaterThan(0)
    expect(screen.getAllByText('18:00–21:00').length).toBeGreaterThan(0)
    expect(await screen.findByText('Nhận xét 1')).toBeInTheDocument()
  })

  it('hiện khung trống gần nhất từ nextAvailableAt của API, không gọi /busy', async () => {
    let busyCalls = 0
    mockProfile(tutorProfile({ nextAvailableAt: '2026-11-20T12:00:00Z' }))
    server.use(
      http.get(apiUrl(`/api/tutors/${TUTOR_ID}/busy`), () => {
        busyCalls++
        return HttpResponse.json([])
      }),
    )
    renderRoute(`/gia-su/${TUTOR_ID}`)
    const label = await screen.findByText(/^Trống .*19:00$/)
    expect(label.closest('time')).toHaveAttribute('dateTime', '2026-11-20T12:00:00.000Z')
    expect(busyCalls).toBe(0)
  })

  it('nextAvailableAt null ⇒ không hiện "Trống …"', async () => {
    mockProfile(tutorProfile({ nextAvailableAt: null }))
    renderRoute(`/gia-su/${TUTOR_ID}`)
    await screen.findByRole('heading', { level: 1, name: 'Nguyễn Thị Lan' })
    expect(screen.queryByText(/^Trống /)).not.toBeInTheDocument()
  })

  it('bio chứa <script> hiển thị dạng chữ, không chạy', async () => {
    mockProfile(tutorProfile({ bio: '<script>window.__xss = 1</script>Xin chào' }))
    renderRoute(`/gia-su/${TUTOR_ID}`)
    expect(await screen.findByText('<script>window.__xss = 1</script>Xin chào')).toBeInTheDocument()
    expect(document.querySelector('main script')).toBeNull()
    expect((window as { __xss?: number }).__xss).toBeUndefined()
  })

  it('video YouTube hợp lệ ⇒ iframe dựng lại từ ID, có sandbox', async () => {
    mockProfile()
    renderRoute(`/gia-su/${TUTOR_ID}`)
    const frame = await screen.findByTitle('Video giới thiệu của Nguyễn Thị Lan')
    expect(frame).toHaveAttribute('src', 'https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ')
    expect(frame).toHaveAttribute('sandbox', 'allow-scripts allow-same-origin allow-presentation')
    expect(frame).toHaveAttribute('referrerpolicy', 'strict-origin-when-cross-origin')
  })

  it('video không thuộc whitelist ⇒ không nhúng', async () => {
    mockProfile(tutorProfile({ introVideoUrl: 'https://evil.example/watch?v=dQw4w9WgXcQ' }))
    renderRoute(`/gia-su/${TUTOR_ID}`)
    await screen.findByRole('heading', { level: 1 })
    expect(document.querySelector('iframe')).toBeNull()
  })

  it('404 ⇒ trang Không tìm thấy', async () => {
    server.use(http.get(apiUrl(`/api/tutors/${TUTOR_ID}`), () => problem(404, 'tutor.not_found')))
    renderRoute(`/gia-su/${TUTOR_ID}`)
    expect(await screen.findByRole('heading', { name: 'Không tìm thấy trang' })).toBeInTheDocument()
  })

  it('lỗi khác ⇒ thử lại', async () => {
    server.use(http.get(apiUrl(`/api/tutors/${TUTOR_ID}`), () => problem(400)))
    renderRoute(`/gia-su/${TUTOR_ID}`)
    expect(await screen.findByRole('alert')).toHaveTextContent('Chưa tải được hồ sơ gia sư')
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument()
  })

  it('"Đặt lịch học" khi chưa đăng nhập ⇒ trang đăng nhập với next', async () => {
    mockProfile()
    const { router } = renderRoute(`/gia-su/${TUTOR_ID}`)
    await userEvent.click(await screen.findByRole('link', { name: 'Đặt lịch học' }))
    await waitFor(() => expect(router.state.location.pathname).toBe('/dang-nhap'))
    expect(router.state.location.search).toBe(
      `?next=${encodeURIComponent(`/dat-lich/${TUTOR_ID}`)}`,
    )
  })

  it('"Xem thêm đánh giá" tải trang kế tiếp', async () => {
    mockProfile(tutorProfile(), 7)
    renderRoute(`/gia-su/${TUTOR_ID}`)
    await screen.findByText('Nhận xét 5')
    expect(screen.queryByText('Nhận xét 6')).not.toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Xem thêm đánh giá' }))
    expect(await screen.findByText('Nhận xét 7')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Xem thêm đánh giá' })).not.toBeInTheDocument()
  })
})
