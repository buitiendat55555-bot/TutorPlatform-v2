import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import { paged, setDesktop, signInAdmin } from '@/test/fixtures/admin'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import type { AdminBlogPost, AdminBlogPostSummary } from './queries'

const originalMatchMedia = window.matchMedia
const PAGE = '/quan-tri/blog'

function post(overrides: Partial<AdminBlogPost> = {}): AdminBlogPost {
  return {
    id: 'p-1',
    slug: 'meo-hoc-online-hieu-qua',
    title: 'Năm mẹo học online',
    summary: 'Tóm tắt ngắn.',
    bodyMarkdown: '## Mở đầu\n\nNội dung.',
    coverImageUrl: null,
    tags: ['học online'],
    status: 'Published',
    publishedAt: '2026-11-08T03:00:00Z',
    authorId: '99999999-9999-4999-8999-999999999999',
    authorName: 'Quản trị viên',
    createdAt: '2026-11-07T03:00:00Z',
    updatedAt: null,
    ...overrides,
  }
}

function toSummary(p: AdminBlogPost): AdminBlogPostSummary {
  const { bodyMarkdown: _b, authorId: _a, ...rest } = p
  void _b
  void _a
  return rest
}

function mockApi(
  items: AdminBlogPost[] = [
    post(),
    post({ id: 'p-2', slug: 'nhap', title: 'Bài nháp', status: 'Draft', publishedAt: null }),
  ],
) {
  const state = {
    lists: [] as URLSearchParams[],
    created: [] as Record<string, unknown>[],
    updated: [] as { id: string; body: Record<string, unknown> }[],
    published: [] as string[],
    unpublished: [] as string[],
    deleted: [] as string[],
  }
  server.use(
    http.get(apiUrl('/api/admin/blog'), ({ request }) => {
      state.lists.push(new URL(request.url).searchParams)
      return HttpResponse.json(paged(items.map(toSummary)))
    }),
    http.get(apiUrl('/api/admin/blog/:id'), ({ params }) => {
      const found = items.find((p) => p.id === params.id)
      return found ? HttpResponse.json(found) : problem(404, 'blog.not_found')
    }),
    http.post(apiUrl('/api/admin/blog'), async ({ request }) => {
      const body = (await request.json()) as Record<string, unknown>
      state.created.push(body)
      return HttpResponse.json(post({ ...(body as Partial<AdminBlogPost>), id: 'p-new' }), {
        status: 201,
      })
    }),
    http.put(apiUrl('/api/admin/blog/:id'), async ({ request, params }) => {
      const body = (await request.json()) as Record<string, unknown>
      state.updated.push({ id: String(params.id), body })
      return HttpResponse.json(post({ ...(body as Partial<AdminBlogPost>), id: String(params.id) }))
    }),
    http.post(apiUrl('/api/admin/blog/:id/publish'), ({ params }) => {
      state.published.push(String(params.id))
      return HttpResponse.json(post({ id: String(params.id) }))
    }),
    http.post(apiUrl('/api/admin/blog/:id/unpublish'), ({ params }) => {
      state.unpublished.push(String(params.id))
      return HttpResponse.json(post({ id: String(params.id), status: 'Draft', publishedAt: null }))
    }),
    http.delete(apiUrl('/api/admin/blog/:id'), ({ params }) => {
      state.deleted.push(String(params.id))
      return new HttpResponse(null, { status: 204 })
    }),
  )
  return state
}

beforeEach(() => {
  setDesktop(true)
  signInAdmin()
})

afterEach(() => {
  window.matchMedia = originalMatchMedia
})

async function openCreate() {
  await userEvent.click((await screen.findAllByRole('button', { name: 'Viết bài mới' }))[0]!)
  return within(await screen.findByRole('dialog', { name: 'Viết bài mới' }))
}

describe('Quản trị blog', () => {
  it('bảng bài: trạng thái, slug, lọc trạng thái trên URL; có mục menu Blog', async () => {
    const api = mockApi()
    const { router } = renderRoute(PAGE)
    const table = await screen.findByRole('table', { name: 'Danh sách bài blog' })
    const row = (title: string) => within(within(table).getByText(title).closest('tr')!)
    expect(row('Năm mẹo học online').getByText('Đã xuất bản')).toBeInTheDocument()
    expect(row('Năm mẹo học online').getByText('/meo-hoc-online-hieu-qua')).toBeInTheDocument()
    expect(row('Bài nháp').getByText('Bản nháp')).toBeInTheDocument()
    expect(row('Bài nháp').getByText('Chưa xuất bản')).toBeInTheDocument()
    expect(screen.getAllByRole('link', { name: 'Blog' }).length).toBeGreaterThan(0)

    await userEvent.selectOptions(screen.getByLabelText('Trạng thái'), 'Draft')
    await waitFor(() => expect(api.lists.at(-1)?.get('status')).toBe('Draft'))
    expect(router.state.location.search).toBe('?trang-thai=nhap')
  })

  it('tạo bài: chuẩn hoá chủ đề, slug rỗng ⇒ null, xem trước không render HTML thô', async () => {
    const api = mockApi([])
    renderRoute(PAGE)
    expect(await screen.findByText('Chưa có bài nào')).toBeInTheDocument()
    const d = await openCreate()
    await userEvent.type(d.getByLabelText('Tiêu đề'), 'Bài mới')
    await userEvent.type(d.getByLabelText('Tóm tắt'), 'Tóm tắt bài mới')
    await userEvent.type(
      d.getByLabelText('Nội dung (Markdown)'),
      '## Phần một{enter}{enter}<script>alert(1)</script> [[x](javascript:alert(1))',
    )
    await userEvent.click(d.getByRole('tab', { name: 'Xem trước' }))
    const preview = d.getByRole('tabpanel', { name: 'Xem trước' })
    expect(within(preview).getByRole('heading', { level: 2, name: 'Phần một' })).toBeInTheDocument()
    expect(preview.querySelector('script')).toBeNull()
    expect(preview.querySelector('a')).toBeNull()
    await userEvent.click(d.getByRole('tab', { name: 'Soạn' }))
    await userEvent.type(d.getByLabelText('Chủ đề'), 'Học Online, mẹo học tập, học online')
    await userEvent.click(d.getByLabelText('Xuất bản ngay sau khi lưu'))
    await userEvent.click(d.getByRole('button', { name: 'Lưu bài' }))

    await waitFor(() => expect(api.created).toHaveLength(1))
    expect(api.created[0]).toEqual({
      title: 'Bài mới',
      slug: null,
      summary: 'Tóm tắt bài mới',
      bodyMarkdown: '## Phần một\n\n<script>alert(1)</script> [x](javascript:alert(1))',
      coverImageUrl: null,
      tags: ['học online', 'mẹo học tập'],
      publish: true,
    })
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument())
  })

  it('form chặn dữ liệu sai trước khi gọi API', async () => {
    const api = mockApi([])
    renderRoute(PAGE)
    const d = await openCreate()
    await userEvent.type(d.getByLabelText('Đường dẫn (slug)'), 'Sai Slug!')
    await userEvent.type(d.getByLabelText('Ảnh bìa (URL https)'), 'http://anh.vn/a.jpg')
    await userEvent.type(d.getByLabelText('Chủ đề'), 'a, b, c, d, e, f')
    await userEvent.click(d.getByRole('button', { name: 'Lưu bài' }))
    expect(await d.findByText('Nhập tiêu đề (tối đa 200 ký tự).')).toBeInTheDocument()
    expect(d.getByText('Nhập tóm tắt (tối đa 500 ký tự).')).toBeInTheDocument()
    expect(d.getByText('Nhập nội dung bài (tối đa 50.000 ký tự).')).toBeInTheDocument()
    expect(d.getByText(/Slug dài 3–100 ký tự/)).toBeInTheDocument()
    expect(d.getByText(/Ảnh bìa phải là địa chỉ https/)).toBeInTheDocument()
    expect(d.getByText('Tối đa 5 chủ đề.')).toBeInTheDocument()
    expect(api.created).toHaveLength(0)
  })

  it('409 blog.slug_taken ⇒ lỗi dưới ô slug; validation_failed body.* ⇒ đúng trường', async () => {
    mockApi([])
    server.use(http.post(apiUrl('/api/admin/blog'), () => problem(409, 'blog.slug_taken')))
    renderRoute(PAGE)
    const d = await openCreate()
    await userEvent.type(d.getByLabelText('Tiêu đề'), 'Bài')
    await userEvent.type(d.getByLabelText('Đường dẫn (slug)'), 'meo-hoc')
    await userEvent.type(d.getByLabelText('Tóm tắt'), 'Tóm tắt')
    await userEvent.type(d.getByLabelText('Nội dung (Markdown)'), 'Nội dung')
    await userEvent.click(d.getByRole('button', { name: 'Lưu bài' }))
    expect(
      await d.findByText('Slug này đã được bài khác dùng. Bạn chọn slug khác nhé.'),
    ).toBeInTheDocument()
    expect(d.getByLabelText('Đường dẫn (slug)')).toHaveAttribute('aria-invalid', 'true')

    server.use(
      http.post(apiUrl('/api/admin/blog'), () =>
        problem(400, 'validation_failed', {
          errors: { 'body.summary': ['Tóm tắt quá dài (server).'] },
        }),
      ),
    )
    await userEvent.clear(d.getByLabelText('Đường dẫn (slug)'))
    await userEvent.click(d.getByRole('button', { name: 'Lưu bài' }))
    expect(await d.findByText('Tóm tắt quá dài (server).')).toBeInTheDocument()
    expect(d.getByLabelText('Tóm tắt')).toHaveAttribute('aria-invalid', 'true')
  })

  it('sửa bài: tải bài đầy đủ, PUT giữ slug, không có ô xuất bản ngay', async () => {
    const api = mockApi()
    renderRoute(PAGE)
    await userEvent.click(
      await screen.findByRole('button', { name: 'Sửa bài "Năm mẹo học online"' }),
    )
    const d = within(await screen.findByRole('dialog', { name: 'Sửa bài viết' }))
    expect(await d.findByDisplayValue('Năm mẹo học online')).toBeInTheDocument()
    expect(d.getByLabelText('Nội dung (Markdown)')).toHaveValue('## Mở đầu\n\nNội dung.')
    expect(d.queryByLabelText('Xuất bản ngay sau khi lưu')).not.toBeInTheDocument()
    await userEvent.clear(d.getByLabelText('Tiêu đề'))
    await userEvent.type(d.getByLabelText('Tiêu đề'), 'Tiêu đề mới')
    await userEvent.click(d.getByRole('button', { name: 'Lưu thay đổi' }))
    await waitFor(() => expect(api.updated).toHaveLength(1))
    expect(api.updated[0]).toEqual({
      id: 'p-1',
      body: {
        title: 'Tiêu đề mới',
        slug: 'meo-hoc-online-hieu-qua',
        summary: 'Tóm tắt ngắn.',
        bodyMarkdown: '## Mở đầu\n\nNội dung.',
        coverImageUrl: null,
        tags: ['học online'],
        publish: false,
      },
    })
  })

  it('xuất bản, gỡ xuất bản, xoá có xác nhận', async () => {
    const api = mockApi()
    renderRoute(PAGE)
    await userEvent.click(
      await screen.findByRole('button', { name: 'Gỡ xuất bản bài "Năm mẹo học online"' }),
    )
    await waitFor(() => expect(api.unpublished).toEqual(['p-1']))
    await userEvent.click(screen.getByRole('button', { name: 'Xuất bản bài "Bài nháp"' }))
    await waitFor(() => expect(api.published).toEqual(['p-2']))
    expect(
      screen.getByRole('link', { name: 'Xem bài "Năm mẹo học online" trên blog' }),
    ).toHaveAttribute('href', '/blog/meo-hoc-online-hieu-qua')

    await userEvent.click(screen.getByRole('button', { name: 'Xoá bài "Bài nháp"' }))
    const confirm = within(await screen.findByRole('alertdialog', { name: 'Xoá bài viết?' }))
    expect(confirm.getByText(/Bài "Bài nháp" sẽ bị xoá hẳn/)).toBeInTheDocument()
    expect(api.deleted).toHaveLength(0)
    await userEvent.click(confirm.getByRole('button', { name: 'Xoá bài' }))
    await waitFor(() => expect(api.deleted).toEqual(['p-2']))
    await waitFor(() => expect(screen.queryByRole('alertdialog')).not.toBeInTheDocument())
  })

  it('lỗi tải danh sách ⇒ ErrorState', async () => {
    server.use(http.get(apiUrl('/api/admin/blog'), () => problem(500)))
    renderRoute(PAGE)
    expect(await screen.findByText('Chưa tải được danh sách bài')).toBeInTheDocument()
  })

  it('học viên mở trang ⇒ 403, không gọi API admin', async () => {
    signInStudent()
    let called = false
    server.use(
      http.get(apiUrl('/api/admin/blog'), () => {
        called = true
        return HttpResponse.json(paged([]))
      }),
    )
    renderRoute(PAGE)
    expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
    expect(called).toBe(false)
  })
})
