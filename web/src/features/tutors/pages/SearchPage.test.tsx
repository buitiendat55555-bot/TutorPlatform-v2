import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { catalogHandlers, paged, tutorSummary } from '@/test/fixtures/tutors'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

/** Ghi lại query của mọi lần gọi `GET /api/tutors`. */
function mockSearch(
  respond: (q: URLSearchParams) => Response | ReturnType<typeof HttpResponse.json>,
) {
  const calls: URLSearchParams[] = []
  server.use(
    ...catalogHandlers,
    http.get(apiUrl('/api/tutors'), ({ request }) => {
      const q = new URL(request.url).searchParams
      calls.push(q)
      return respond(q)
    }),
  )
  return calls
}

const last = (calls: URLSearchParams[]) => Object.fromEntries(calls.at(-1) ?? [])

async function filters() {
  // Bộ lọc desktop nằm trong <aside> (jsdom không áp CSS nên cả hai bố cục đều có mặt).
  const aside = await screen.findByRole('complementary', { name: 'Bộ lọc' })
  await within(aside).findByRole('option', { name: 'Toán' })
  return within(aside)
}

describe('SearchPage', () => {
  it('bộ lọc trên URL ⇒ gọi API đúng tham số (slug đổi sang id)', async () => {
    const calls = mockSearch(() => HttpResponse.json(paged([tutorSummary()])))
    renderRoute(
      '/tim-gia-su?mon=toan&cap=thpt&gia-tu=100000&gia-den=500000&sao=4&hinh-thuc=tai-nha&khu-vuc=H%C3%A0+N%E1%BB%99i&q=lan&sap-xep=price_asc&trang=2',
    )
    expect(await screen.findByRole('link', { name: 'Nguyễn Thị Lan' })).toBeInTheDocument()
    expect(last(calls)).toEqual({
      sort: 'price_asc',
      page: '2',
      pageSize: '10',
      subjectId: 'sub-toan',
      gradeLevelId: 'grade-thpt',
      minRate: '100000',
      maxRate: '500000',
      minRating: '4',
      mode: 'Offline',
      area: 'Hà Nội',
      q: 'lan',
    })
  })

  it('đổi môn/hình thức/sắp xếp ⇒ ghi vào URL và về trang 1', async () => {
    const calls = mockSearch(() => HttpResponse.json(paged([tutorSummary()], 3, 10, 40)))
    const { router } = renderRoute('/tim-gia-su?trang=3')
    const panel = await filters()

    await userEvent.selectOptions(panel.getByLabelText('Môn học'), 'toan')
    await waitFor(() => expect(router.state.location.search).toBe('?mon=toan'))

    await userEvent.click(panel.getByRole('radio', { name: 'Online' }))
    await waitFor(() => expect(router.state.location.search).toBe('?mon=toan&hinh-thuc=online'))

    const sort = screen.getAllByLabelText('Sắp xếp')[0]!
    await userEvent.selectOptions(sort, 'experience')
    await waitFor(() =>
      expect(router.state.location.search).toBe('?mon=toan&hinh-thuc=online&sap-xep=experience'),
    )
    await waitFor(() =>
      expect(last(calls)).toMatchObject({
        subjectId: 'sub-toan',
        mode: 'Online',
        sort: 'experience',
        page: '1',
      }),
    )
  })

  it('giá chỉ áp dụng khi rời ô nhập; giá min > max báo lỗi', async () => {
    mockSearch(() => HttpResponse.json(paged([tutorSummary()])))
    const { router } = renderRoute('/tim-gia-su')
    const panel = await filters()
    await userEvent.type(panel.getByLabelText('Từ'), '300000')
    expect(router.state.location.search).toBe('')
    await userEvent.type(panel.getByLabelText('Đến'), '200000')
    await userEvent.tab()
    await waitFor(() => expect(router.state.location.search).toBe('?gia-tu=300000&gia-den=200000'))
    expect(panel.getByText('Giá tối thiểu phải nhỏ hơn giá tối đa.')).toBeInTheDocument()
  })

  it('tìm theo từ khoá ⇒ q trên URL', async () => {
    const calls = mockSearch(() => HttpResponse.json(paged([tutorSummary()])))
    const { router } = renderRoute('/tim-gia-su')
    await screen.findByRole('link', { name: 'Nguyễn Thị Lan' })
    const form = screen.getAllByRole('search')[0]!
    await userEvent.type(within(form).getByRole('searchbox'), 'luyện đề')
    await userEvent.click(within(form).getByRole('button', { name: 'Tìm' }))
    await waitFor(() =>
      expect(router.state.location.search).toBe('?q=luy%E1%BB%87n+%C4%91%E1%BB%81'),
    )
    await waitFor(() => expect(last(calls).q).toBe('luyện đề'))
  })

  it('chip bộ lọc bỏ được từng điều kiện', async () => {
    mockSearch(() => HttpResponse.json(paged([tutorSummary()])))
    const { router } = renderRoute('/tim-gia-su?mon=toan&hinh-thuc=online')
    await userEvent.click(await screen.findByRole('button', { name: 'Bỏ lọc Toán' }))
    await waitFor(() => expect(router.state.location.search).toBe('?hinh-thuc=online'))
  })

  it('phân trang ⇒ trang trên URL', async () => {
    mockSearch((q) => HttpResponse.json(paged([tutorSummary()], Number(q.get('page')), 10, 25)))
    const { router } = renderRoute('/tim-gia-su?mon=toan')
    await screen.findByText('Hiển thị 1–10 trên 25')
    await userEvent.click(screen.getByRole('button', { name: 'Sau' }))
    await waitFor(() => expect(router.state.location.search).toBe('?mon=toan&trang=2'))
    expect(await screen.findByText('Hiển thị 11–20 trên 25')).toBeInTheDocument()
  })

  it('thẻ gia sư hiện "Trống …" từ nextAvailableAt, ẩn khi null', async () => {
    const soon = new Date(Date.now() + 30 * 24 * 60 * 60_000).toISOString()
    mockSearch(() =>
      HttpResponse.json(
        paged([
          tutorSummary({ nextAvailableAt: soon }),
          tutorSummary({ id: 'other', fullName: 'Trần Văn Minh', nextAvailableAt: null }),
        ]),
      ),
    )
    renderRoute('/tim-gia-su')
    const lan = (await screen.findByRole('article', { name: 'Nguyễn Thị Lan' })) as HTMLElement
    expect(within(lan).getByText(/^Trống /)).toHaveAttribute('dateTime', soon)
    const minh = screen.getByRole('article', { name: 'Trần Văn Minh' })
    expect(within(minh).queryByText(/^Trống /)).not.toBeInTheDocument()
  })

  it('rỗng ⇒ "Chưa có gia sư khớp bộ lọc" + nút xoá lọc', async () => {
    mockSearch(() => HttpResponse.json(paged([])))
    const { router } = renderRoute('/tim-gia-su?mon=toan&sao=4.5&q=abc')
    expect(await screen.findByText('Chưa có gia sư khớp bộ lọc')).toBeInTheDocument()
    const empty = screen.getByText('Chưa có gia sư khớp bộ lọc').closest('div')!.parentElement!
    await userEvent.click(within(empty).getByRole('button', { name: 'Xoá lọc' }))
    await waitFor(() => expect(router.state.location.search).toBe(''))
  })

  it('lỗi ⇒ thông điệp dễ hiểu và Thử lại tải lại được', async () => {
    let fail = true
    mockSearch(() => (fail ? problem(503) : HttpResponse.json(paged([tutorSummary()]))))
    renderRoute('/tim-gia-su')
    const alert = await screen.findByRole('alert', {}, { timeout: 3000 })
    expect(alert).toHaveTextContent('Chưa tải được danh sách gia sư')
    fail = false
    await userEvent.click(within(alert).getByRole('button', { name: 'Thử lại' }))
    expect(await screen.findByRole('link', { name: 'Nguyễn Thị Lan' })).toBeInTheDocument()
  })

  it('đang tải ⇒ skeleton có trạng thái cho trình đọc màn hình', async () => {
    mockSearch(() => new Promise(() => {}) as never)
    renderRoute('/tim-gia-su')
    expect(await screen.findByText('Đang tải danh sách gia sư…')).toBeInTheDocument()
  })
})
