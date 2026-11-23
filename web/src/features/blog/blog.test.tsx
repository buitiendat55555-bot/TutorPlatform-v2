import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, describe, expect, it, vi } from 'vitest'

import { paged } from '@/test/fixtures/admin'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { SafeMarkdown } from './components/SafeMarkdown'
import type { BlogPostDetail, BlogPostSummary } from './queries'
import { safeUrl } from './safeUrl'

function summary(overrides: Partial<BlogPostSummary> = {}): BlogPostSummary {
  return {
    slug: 'meo-hoc-online-hieu-qua',
    title: 'Năm mẹo giúp buổi học online hiệu quả hơn',
    summary: 'Chuẩn bị đơn giản trước và trong buổi học trực tuyến.',
    coverImageUrl: null,
    tags: ['học online', 'mẹo học tập'],
    // 22:30 ngày 08/11 UTC ⇒ 05:30 ngày 09/11 giờ VN.
    publishedAt: '2026-11-08T22:30:00Z',
    authorName: 'Quản trị viên',
    ...overrides,
  }
}

function detail(overrides: Partial<BlogPostDetail> = {}): BlogPostDetail {
  return {
    ...summary(),
    bodyMarkdown: '## Chuẩn bị\n\nKiểm tra **mạng** trước giờ học.',
    ...overrides,
  }
}

afterEach(() => {
  document.title = 'TutorPlatform'
})

describe('SafeMarkdown: không chạy script, không chèn HTML thô', () => {
  it('<script>, <img onerror>, <iframe> trong Markdown không thành phần tử DOM', () => {
    const alertSpy = vi.spyOn(window, 'alert').mockImplementation(() => {})
    const { container } = render(
      <SafeMarkdown>
        {[
          'Đoạn đầu.',
          '<script>window.__pwned = true; alert(1)</script>',
          '<img src="x" onerror="window.__pwned = true">',
          '<iframe src="https://evil.example"></iframe>',
          'Chữ <b onclick="alert(1)">đậm thô</b> giữa câu.',
          '<a href="javascript:alert(1)">bấm</a>',
        ].join('\n\n')}
      </SafeMarkdown>,
    )
    expect(container.querySelector('script')).toBeNull()
    expect(container.querySelector('iframe')).toBeNull()
    expect(container.querySelector('img')).toBeNull()
    expect(container.querySelector('b')).toBeNull()
    expect(container.querySelector('[onerror], [onclick]')).toBeNull()
    expect(container.innerHTML).not.toMatch(/onerror|onclick|javascript:/i)
    expect(screen.getByText('Đoạn đầu.')).toBeInTheDocument()
    expect((window as unknown as { __pwned?: boolean }).__pwned).toBeUndefined()
    expect(alertSpy).not.toHaveBeenCalled()
    alertSpy.mockRestore()
  })

  it('liên kết javascript:/data:/tương đối ⇒ chỉ còn chữ; http/https/mailto giữ, có rel an toàn', () => {
    const { container } = render(
      <SafeMarkdown>
        {[
          '[xấu 1](javascript:alert(1))',
          '[xấu 2](JaVaScRiPt:alert(1))',
          '[xấu 3](data:text/html;base64,PHNjcmlwdD4=)',
          '[xấu 4](vbscript:msgbox(1))',
          '[tương đối](/dang-nhap)',
          '[ngoài](https://example.com/bai)',
          '[thư](mailto:hotro@example.com)',
        ].join(' ')}
      </SafeMarkdown>,
    )
    for (const text of ['xấu 1', 'xấu 2', 'xấu 3', 'xấu 4', 'tương đối'])
      expect(screen.getByText(text).closest('a')).toBeNull()
    const ext = screen.getByRole('link', { name: 'ngoài' })
    expect(ext).toHaveAttribute('href', 'https://example.com/bai')
    expect(ext).toHaveAttribute('target', '_blank')
    expect(ext).toHaveAttribute('rel', 'noopener noreferrer nofollow')
    const mail = screen.getByRole('link', { name: 'thư' })
    expect(mail).toHaveAttribute('href', 'mailto:hotro@example.com')
    expect(mail).not.toHaveAttribute('target')
    expect(container.querySelectorAll('a')).toHaveLength(2)
  })

  it('ảnh chỉ nhận https; http/data ⇒ ghi chú thay ảnh. Heading # hạ xuống h2', () => {
    const { container } = render(
      <SafeMarkdown>
        {[
          '# Tiêu đề trong bài',
          '![ảnh tốt](https://images.example.com/a.jpg)',
          '![ảnh http](http://images.example.com/b.jpg)',
          '![ảnh data](data:image/svg+xml;base64,PHN2Zz4=)',
        ].join('\n\n')}
      </SafeMarkdown>,
    )
    expect(container.querySelector('h1')).toBeNull()
    expect(screen.getByRole('heading', { level: 2, name: 'Tiêu đề trong bài' })).toBeInTheDocument()
    const imgs = container.querySelectorAll('img')
    expect(imgs).toHaveLength(1)
    expect(imgs[0]).toHaveAttribute('src', 'https://images.example.com/a.jpg')
    expect(imgs[0]).toHaveAttribute('referrerpolicy', 'no-referrer')
    expect(screen.getAllByText(/không dùng địa chỉ https/)).toHaveLength(2)
  })

  it('safeUrl', () => {
    expect(safeUrl(' https://a.vn/x ', 'href')).toBe('https://a.vn/x')
    expect(safeUrl('http://a.vn', 'href')).toBe('http://a.vn/')
    expect(safeUrl('http://a.vn/i.png', 'src')).toBeUndefined()
    expect(safeUrl('//evil.example/x', 'href')).toBeUndefined()
    expect(safeUrl('java\tscript:alert(1)', 'href')).toBeUndefined()
    expect(safeUrl('https://a.vn', 'poster')).toBeUndefined()
  })
})

describe('Blog công khai /blog', () => {
  it('danh sách: tiêu đề, tóm tắt, ngày giờ VN, tác giả, chủ đề; đặt <title>', async () => {
    server.use(
      http.get(apiUrl('/api/blog'), () =>
        HttpResponse.json(
          paged([
            summary(),
            summary({
              slug: 'cach-chon-gia-su-phu-hop',
              title: 'Cách chọn gia sư phù hợp',
              tags: ['chọn gia sư'],
              coverImageUrl: 'https://images.example.com/cover.jpg',
            }),
          ]),
        ),
      ),
    )
    renderRoute('/blog')
    expect(await screen.findByRole('heading', { level: 1, name: 'Blog' })).toBeInTheDocument()
    const list = await screen.findByRole('list', { name: 'Danh sách bài viết' })
    const first = within(list).getAllByRole('article')[0]!
    expect(
      within(first).getByRole('link', { name: 'Năm mẹo giúp buổi học online hiệu quả hơn' }),
    ).toHaveAttribute('href', '/blog/meo-hoc-online-hieu-qua')
    expect(within(first).getByText('09/11/2026')).toBeInTheDocument()
    expect(within(first).getByText(/Quản trị viên/)).toBeInTheDocument()
    expect(within(first).getByRole('link', { name: 'mẹo học tập' })).toHaveAttribute(
      'href',
      '/blog?chu-de=m%E1%BA%B9o+h%E1%BB%8Dc+t%E1%BA%ADp',
    )
    expect(document.title).toBe('Blog · TutorPlatform')
  })

  it('lọc chủ đề, tìm kiếm và phân trang ⇒ query tag/q/page, giữ trên URL', async () => {
    const calls: URLSearchParams[] = []
    server.use(
      http.get(apiUrl('/api/blog'), ({ request }) => {
        const sp = new URL(request.url).searchParams
        calls.push(sp)
        const page = Number(sp.get('page') ?? 1)
        return HttpResponse.json(paged([summary({ slug: `bai-${page}` })], page, 9, 20))
      }),
    )
    const { router } = renderRoute('/blog?chu-de=h%E1%BB%8Dc+online')
    expect(await screen.findByText('Đang lọc theo chủ đề "học online"')).toBeInTheDocument()
    expect(calls.at(-1)?.get('tag')).toBe('học online')

    await userEvent.type(screen.getByLabelText('Tìm bài viết'), 'gia sư')
    await userEvent.click(screen.getByRole('button', { name: 'Tìm' }))
    await waitFor(() => expect(calls.at(-1)?.get('q')).toBe('gia sư'))
    expect(calls.at(-1)?.get('tag')).toBe('học online')

    await userEvent.click(await screen.findByRole('button', { name: /Trang 2|^2$/ }))
    await waitFor(() => expect(calls.at(-1)?.get('page')).toBe('2'))
    expect(calls.at(-1)?.get('pageSize')).toBe('9')
    expect(router.state.location.search).toContain('trang=2')

    await userEvent.click(screen.getByRole('button', { name: 'Bỏ lọc chủ đề' }))
    await waitFor(() => expect(calls.at(-1)?.get('tag')).toBeNull())
  })

  it('rỗng (chưa có bài) và không khớp tìm kiếm', async () => {
    server.use(http.get(apiUrl('/api/blog'), () => HttpResponse.json(paged([]))))
    const { router } = renderRoute('/blog')
    expect(await screen.findByText('Chưa có bài viết nào')).toBeInTheDocument()
    await router.navigate('/blog?q=xyz')
    expect(await screen.findByText('Không có bài khớp tìm kiếm')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Xem tất cả bài viết' }))
    await waitFor(() => expect(router.state.location.search).toBe(''))
  })

  it('lỗi máy chủ ⇒ thông báo + Thử lại', async () => {
    server.use(http.get(apiUrl('/api/blog'), () => problem(500)))
    renderRoute('/blog')
    expect(await screen.findByText('Chưa tải được bài viết')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: /Thử lại/ })).toBeInTheDocument()
  })
})

describe('Bài blog /blog/:slug', () => {
  it('hiển thị bài đầy đủ, Markdown an toàn, title + meta description theo bài', async () => {
    server.use(
      http.get(apiUrl('/api/blog/:slug'), ({ params }) =>
        HttpResponse.json(
          detail({
            slug: String(params.slug),
            bodyMarkdown: '## Chuẩn bị\n\nKiểm tra **mạng**.\n\n<script>alert(1)</script>',
          }),
        ),
      ),
    )
    const { container } = renderRoute('/blog/meo-hoc-online-hieu-qua')
    expect(
      await screen.findByRole('heading', {
        level: 1,
        name: 'Năm mẹo giúp buổi học online hiệu quả hơn',
      }),
    ).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 2, name: 'Chuẩn bị' })).toBeInTheDocument()
    expect(screen.getByText('mạng').tagName).toBe('STRONG')
    expect(container.querySelector('main script')).toBeNull()
    expect(screen.getByText(/Thứ Hai, 9 tháng 11, 2026/)).toBeInTheDocument()
    expect(screen.getAllByRole('link', { name: 'Tất cả bài viết' })[0]).toHaveAttribute(
      'href',
      '/blog',
    )
    await waitFor(() =>
      expect(document.title).toBe('Năm mẹo giúp buổi học online hiệu quả hơn · Blog TutorPlatform'),
    )
  })

  it('404 blog.not_found (bài nháp/không có) ⇒ trang không tìm thấy thân thiện', async () => {
    server.use(http.get(apiUrl('/api/blog/:slug'), () => problem(404, 'blog.not_found')))
    renderRoute('/blog/dung-tro-giang-ai-chay-cuc-bo')
    expect(
      await screen.findByRole('heading', {
        level: 1,
        name: 'Bài viết này không còn hoặc chưa được đăng',
      }),
    ).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Tất cả bài viết' })).toHaveAttribute('href', '/blog')
  })

  it('lỗi khác ⇒ ErrorState có Thử lại', async () => {
    server.use(http.get(apiUrl('/api/blog/:slug'), () => problem(500)))
    renderRoute('/blog/abc')
    expect(await screen.findByText('Chưa tải được bài viết')).toBeInTheDocument()
  })
})
