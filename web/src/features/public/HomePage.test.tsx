import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { catalogHandlers, paged, tutorSummary } from '@/test/fixtures/tutors'
import { apiUrl, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

function mockFeatured(items = [tutorSummary()]) {
  const calls: URLSearchParams[] = []
  server.use(
    ...catalogHandlers,
    http.get(apiUrl('/api/tutors'), ({ request }) => {
      calls.push(new URL(request.url).searchParams)
      return HttpResponse.json(paged(items, 1, 4))
    }),
  )
  return calls
}

describe('HomePage', () => {
  it('tiêu đề chính và đúng một nút hành động chính', async () => {
    mockFeatured()
    renderRoute('/')
    expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent(/gia sư thật/i)
    expect(screen.getAllByTestId('primary-cta')).toHaveLength(1)
  })

  it('gia sư nổi bật lấy từ API sắp theo đánh giá, 4 người', async () => {
    const calls = mockFeatured([tutorSummary(), tutorSummary({ id: 'b', fullName: 'Trần Quân' })])
    renderRoute('/')
    const section = await screen.findByRole('region', { name: 'Gia sư được đánh giá cao' })
    expect(await within(section).findByRole('link', { name: 'Trần Quân' })).toHaveAttribute(
      'href',
      '/gia-su/b',
    )
    expect(calls[0]?.get('sort')).toBe('rating')
    expect(calls[0]?.get('pageSize')).toBe('4')
  })

  it('tìm nhanh theo môn + cấp ⇒ chuyển tới /tim-gia-su với bộ lọc trên URL', async () => {
    mockFeatured()
    const { router } = renderRoute('/')
    const form = await screen.findByRole('search', { name: 'Tìm nhanh gia sư' })
    await screen.findByRole('option', { name: 'Toán' })
    await userEvent.selectOptions(within(form).getByLabelText('Môn học'), 'toan')
    await userEvent.selectOptions(within(form).getByLabelText('Cấp học'), 'thpt')
    await userEvent.click(within(form).getByRole('button', { name: 'Tìm gia sư' }))
    await waitFor(() => expect(router.state.location.pathname).toBe('/tim-gia-su'))
    expect(router.state.location.search).toBe('?mon=toan&cap=thpt')
  })

  it('chip "Phổ biến" dẫn tới tìm kiếm theo môn', async () => {
    mockFeatured()
    renderRoute('/')
    expect(await screen.findByRole('link', { name: 'IELTS' })).toHaveAttribute(
      'href',
      '/tim-gia-su?mon=ielts',
    )
  })

  it('không hiển thị số liệu thống kê bịa đặt', async () => {
    mockFeatured()
    renderRoute('/')
    await screen.findByRole('heading', { level: 1 })
    expect(document.body.textContent).not.toMatch(/\d[\d.,]*\s*\+/)
  })

  it('liên kết "bỏ qua" trỏ tới vùng nội dung chính', async () => {
    mockFeatured()
    renderRoute('/')
    const skip = await screen.findByRole('link', { name: /bỏ qua, tới nội dung chính/i })
    const targetId = skip.getAttribute('href')?.replace(/^#/, '') ?? ''
    expect(document.getElementById(targetId)).toBe(screen.getByRole('main'))
  })
})
