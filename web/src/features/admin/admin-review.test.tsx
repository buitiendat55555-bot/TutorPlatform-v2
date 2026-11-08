import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'

import type { components } from '@/api/generated/schema'
import { DataTable } from '@/components/DataTable'
import { adminUser, paged, setDesktop, signInAdmin } from '@/test/fixtures/admin'
import { signInStudent } from '@/test/fixtures/booking'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'
import { render } from '@testing-library/react'

type TutorSummary = components['schemas']['AdminTutorSummaryDto']
type TutorDetail = components['schemas']['AdminTutorDetailDto']
type User = components['schemas']['UserSummaryDto']

const TUTOR_ID = '77777777-7777-4777-8777-777777777777'
const originalMatchMedia = window.matchMedia

function tutorSummary(overrides: Partial<TutorSummary> = {}): TutorSummary {
  return {
    id: TUTOR_ID,
    userId: 'u-tutor',
    fullName: 'Võ Đức Anh',
    email: 'ducanh.vo@demo.vn',
    status: 'Pending',
    hourlyRate: 300000,
    teachingMode: 'Online',
    subjectCount: 2,
    certificateCount: 1,
    createdAt: '2026-11-01T02:00:00Z',
    updatedAt: null,
    ...overrides,
  }
}

function tutorDetail(overrides: Partial<TutorDetail> = {}): TutorDetail {
  return {
    id: TUTOR_ID,
    userId: 'u-tutor',
    fullName: 'Võ Đức Anh',
    email: 'ducanh.vo@demo.vn',
    status: 'Pending',
    rejectionReason: null,
    hourlyRate: 300000,
    teachingMode: 'Online',
    bio: '<script>alert(1)</script> Dạy lập trình Python.',
    yearsOfExperience: 3,
    area: null,
    introVideoUrl: null,
    ratingAverage: 0,
    reviewCount: 0,
    subjects: [
      {
        subjectId: 'sub-it',
        subjectName: 'Tin học',
        gradeLevelId: 'g-thpt',
        gradeLevelName: 'THPT',
      },
    ],
    certificates: [
      {
        id: 'cert-1',
        title: 'Chứng chỉ AWS',
        fileName: 'aws.png',
        contentType: 'image/png',
        sizeBytes: 640 * 1024,
        uploadedAt: '2026-11-01T02:00:00Z',
      },
    ],
    availability: [],
    createdAt: '2026-11-01T02:00:00Z',
    updatedAt: null,
    ...overrides,
  }
}

function user(overrides: Partial<User> = {}): User {
  return {
    id: 'u-1',
    email: 'giabao.tran@demo.vn',
    fullName: 'Trần Gia Bảo',
    roles: ['Student'],
    emailConfirmed: true,
    isLocked: false,
    createdAt: '2026-11-04T02:00:00Z',
    ...overrides,
  }
}

beforeEach(() => {
  signInAdmin()
})

afterEach(() => {
  window.matchMedia = originalMatchMedia
})

describe('Phân quyền admin', () => {
  it.each(['/quan-tri/gia-su', `/quan-tri/gia-su/${TUTOR_ID}`, '/quan-tri/nguoi-dung'])(
    'học viên mở %s ⇒ 403, không gọi API admin',
    async (path) => {
      signInStudent()
      let adminCalls = 0
      server.use(
        http.all(apiUrl('/api/admin/*'), () => {
          adminCalls += 1
          return HttpResponse.json({})
        }),
      )
      renderRoute(path)
      expect(await screen.findByText('Bạn không có quyền xem trang này')).toBeInTheDocument()
      expect(adminCalls).toBe(0)
    },
  )
})

describe('DataTable', () => {
  const columns = [
    { key: 'name', header: 'Tên', cell: (r: { name: string; amount: number }) => r.name },
    {
      key: 'amount',
      header: 'Số tiền',
      numeric: true,
      mobile: 'amount' as const,
      cell: (r: { name: string; amount: number }) => String(r.amount),
    },
  ]
  const rows = [{ name: 'An', amount: 100 }]

  it('desktop: bảng có caption, cột số căn phải', () => {
    setDesktop(true)
    render(<DataTable caption="Bảng thử" columns={columns} rows={rows} rowKey={(r) => r.name} />)
    const table = screen.getByRole('table', { name: 'Bảng thử' })
    expect(within(table).getByRole('cell', { name: '100' })).toHaveClass('text-right')
  })

  it('< 768px: mỗi dòng thành thẻ, không có bảng', () => {
    setDesktop(false)
    render(<DataTable caption="Bảng thử" columns={columns} rows={rows} rowKey={(r) => r.name} />)
    expect(screen.queryByRole('table')).not.toBeInTheDocument()
    expect(screen.getByRole('list', { name: 'Bảng thử' })).toHaveTextContent('An')
  })
})

describe('TutorReviewListPage', () => {
  it('tab + trang ghi vào URL và gọi API đúng `status`/`page`', async () => {
    setDesktop(true)
    const calls: URLSearchParams[] = []
    server.use(
      http.get(apiUrl('/api/admin/tutors'), ({ request }) => {
        const q = new URL(request.url).searchParams
        calls.push(q)
        return HttpResponse.json(paged([tutorSummary()], Number(q.get('page') ?? 1), 20, 45))
      }),
    )
    const user = userEvent.setup()
    const { router } = renderRoute('/quan-tri/gia-su')
    expect(await screen.findByText('Võ Đức Anh')).toBeInTheDocument()
    expect(calls[0]!.get('status')).toBe('Pending')

    await user.click(screen.getByRole('button', { name: /Trang 2/ }))
    await waitFor(() => expect(router.state.location.search).toBe('?trang=2'))
    await waitFor(() => expect(calls.at(-1)!.get('page')).toBe('2'))

    await user.click(screen.getByRole('tab', { name: 'Đã duyệt' }))
    await waitFor(() => expect(router.state.location.search).toBe('?trang-thai=da-duyet'))
    await waitFor(() => expect(calls.at(-1)!.get('status')).toBe('Approved'))
    expect(calls.at(-1)!.get('page')).toBe('1')
  })

  it('bấm dòng ⇒ mở chi tiết; rỗng ⇒ trạng thái rỗng', async () => {
    setDesktop(true)
    server.use(
      http.get(apiUrl('/api/admin/tutors'), ({ request }) =>
        HttpResponse.json(
          new URL(request.url).searchParams.get('status') === 'Rejected'
            ? paged([])
            : paged([tutorSummary()]),
        ),
      ),
      http.get(apiUrl(`/api/admin/tutors/${TUTOR_ID}`), () => HttpResponse.json(tutorDetail())),
    )
    const user = userEvent.setup()
    const { router } = renderRoute('/quan-tri/gia-su?trang-thai=tu-choi')
    expect(await screen.findByText('Không có hồ sơ bị từ chối')).toBeInTheDocument()
    await user.click(screen.getByRole('tab', { name: 'Chờ duyệt' }))
    await user.click(await screen.findByText('Võ Đức Anh'))
    await waitFor(() => expect(router.state.location.pathname).toBe(`/quan-tri/gia-su/${TUTOR_ID}`))
  })
})

describe('TutorReviewDetailPage', () => {
  const path = `/quan-tri/gia-su/${TUTOR_ID}`

  it('bio có thẻ <script> hiển thị dạng chữ; từ chối bắt buộc lý do', async () => {
    server.use(
      http.get(apiUrl(`/api/admin/tutors/${TUTOR_ID}`), () => HttpResponse.json(tutorDetail())),
    )
    const bodies: unknown[] = []
    server.use(
      http.post(apiUrl(`/api/admin/tutors/${TUTOR_ID}/reject`), async ({ request }) => {
        bodies.push(await request.json())
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const user = userEvent.setup()
    renderRoute(path)
    expect(
      await screen.findByText(/<script>alert\(1\)<\/script> Dạy lập trình/),
    ).toBeInTheDocument()
    expect(document.querySelector('script[src], main script')).toBeNull()

    const bar = screen.getByRole('region', { name: 'Quyết định duyệt hồ sơ' })
    await user.click(within(bar).getByRole('button', { name: 'Từ chối…' }))
    const dialog = await screen.findByRole('dialog')
    await user.click(within(dialog).getByRole('button', { name: 'Từ chối hồ sơ' }))
    expect(await within(dialog).findByText(/Nhập lý do/)).toBeInTheDocument()
    expect(bodies).toHaveLength(0)
    await user.type(within(dialog).getByLabelText('Lý do từ chối'), 'Ảnh bằng cấp bị mờ')
    await user.click(within(dialog).getByRole('button', { name: 'Từ chối hồ sơ' }))
    await waitFor(() => expect(bodies).toEqual([{ reason: 'Ảnh bằng cấp bị mờ' }]))
  })

  it('duyệt qua hộp xác nhận ⇒ POST approve', async () => {
    let approved = 0
    server.use(
      http.get(apiUrl(`/api/admin/tutors/${TUTOR_ID}`), () => HttpResponse.json(tutorDetail())),
      http.post(apiUrl(`/api/admin/tutors/${TUTOR_ID}/approve`), () => {
        approved += 1
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const user = userEvent.setup()
    renderRoute(path)
    const bar = await screen.findByRole('region', { name: 'Quyết định duyệt hồ sơ' })
    await user.click(within(bar).getByRole('button', { name: 'Duyệt hồ sơ' }))
    const dialog = await screen.findByRole('alertdialog')
    expect(approved).toBe(0)
    await user.click(within(dialog).getByRole('button', { name: 'Duyệt hồ sơ' }))
    await waitFor(() => expect(approved).toBe(1))
  })

  it('xem bằng cấp tải blob có token rồi hiện ảnh trong hộp thoại', async () => {
    const created: Blob[] = []
    const createObjectURL = URL.createObjectURL
    const revokeObjectURL = URL.revokeObjectURL
    URL.createObjectURL = (b: Blob) => {
      created.push(b)
      return 'blob:cert-1'
    }
    URL.revokeObjectURL = () => {}
    let auth: string | null = null
    server.use(
      http.get(apiUrl(`/api/admin/tutors/${TUTOR_ID}`), () => HttpResponse.json(tutorDetail())),
      http.get(apiUrl(`/api/admin/tutors/${TUTOR_ID}/certificates/cert-1/file`), ({ request }) => {
        auth = request.headers.get('Authorization')
        return new HttpResponse(new Uint8Array([137, 80, 78, 71]), {
          headers: { 'Content-Type': 'image/png' },
        })
      }),
    )
    try {
      const user = userEvent.setup()
      renderRoute(path)
      await user.click(await screen.findByRole('button', { name: 'Xem Chứng chỉ AWS' }))
      const dialog = await screen.findByRole('dialog')
      expect(await within(dialog).findByRole('img', { name: 'Chứng chỉ AWS' })).toHaveAttribute(
        'src',
        'blob:cert-1',
      )
      expect(auth).toMatch(/^Bearer /)
      expect(created).toHaveLength(1)
    } finally {
      URL.createObjectURL = createObjectURL
      URL.revokeObjectURL = revokeObjectURL
    }
  })

  it('đã duyệt ⇒ không có thanh quyết định; 404 ⇒ NotFound', async () => {
    server.use(
      http.get(apiUrl(`/api/admin/tutors/${TUTOR_ID}`), () =>
        HttpResponse.json(tutorDetail({ status: 'Approved' })),
      ),
    )
    renderRoute(path)
    expect(await screen.findByText(/Hồ sơ này đã được xử lý/)).toBeInTheDocument()
    expect(screen.queryByRole('region', { name: 'Quyết định duyệt hồ sơ' })).not.toBeInTheDocument()
  })

  it('404 ⇒ NotFound', async () => {
    server.use(
      http.get(apiUrl(`/api/admin/tutors/${TUTOR_ID}`), () => problem(404, 'tutor.not_found')),
    )
    renderRoute(path)
    expect(await screen.findByText('Không tìm thấy trang')).toBeInTheDocument()
  })
})

describe('UsersPage', () => {
  it('tìm + lọc vai trò ghi vào URL; đổi lọc về trang 1', async () => {
    setDesktop(true)
    const calls: URLSearchParams[] = []
    server.use(
      http.get(apiUrl('/api/admin/users'), ({ request }) => {
        const q = new URL(request.url).searchParams
        calls.push(q)
        return HttpResponse.json(paged([user()]))
      }),
    )
    const u = userEvent.setup()
    const { router } = renderRoute('/quan-tri/nguoi-dung?trang=3')
    expect(await screen.findByText('Trần Gia Bảo')).toBeInTheDocument()
    expect(calls[0]!.get('page')).toBe('3')

    await u.type(screen.getByLabelText('Tìm theo tên, email'), 'bao')
    await u.click(screen.getByRole('button', { name: 'Tìm' }))
    await waitFor(() => expect(router.state.location.search).toBe('?q=bao'))
    await waitFor(() => expect(calls.at(-1)!.get('search')).toBe('bao'))

    await u.selectOptions(screen.getByLabelText('Vai trò'), 'Tutor')
    await waitFor(() => expect(router.state.location.search).toBe('?q=bao&vai-tro=Tutor'))
    await waitFor(() => expect(calls.at(-1)!.get('role')).toBe('Tutor'))
    expect(calls.at(-1)!.get('page')).toBe('1')
  })

  it('khoá qua AlertDialog; tài khoản quản trị và chính mình không có nút khoá', async () => {
    setDesktop(true)
    const locked: string[] = []
    server.use(
      http.get(apiUrl('/api/admin/users'), () =>
        HttpResponse.json(
          paged([
            user(),
            user({ id: 'u-admin2', fullName: 'Admin Hai', roles: ['Admin'] }),
            user({ id: adminUser.id, fullName: adminUser.fullName, roles: ['Admin'] }),
          ]),
        ),
      ),
      http.post(apiUrl('/api/admin/users/:id/lock'), ({ params }) => {
        locked.push(String(params.id))
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const u = userEvent.setup()
    renderRoute('/quan-tri/nguoi-dung')
    await screen.findByText('Trần Gia Bảo')
    expect(screen.getAllByRole('button', { name: /^Khoá tài khoản/ })).toHaveLength(1)

    await u.click(screen.getByRole('button', { name: 'Khoá tài khoản Trần Gia Bảo' }))
    const dialog = await screen.findByRole('alertdialog')
    expect(locked).toHaveLength(0)
    await u.click(within(dialog).getByRole('button', { name: 'Khoá' }))
    await waitFor(() => expect(locked).toEqual(['u-1']))
  })

  it('lỗi khoá từ máy chủ hiện trong hộp thoại; rỗng có nút xoá bộ lọc', async () => {
    setDesktop(true)
    server.use(
      http.get(apiUrl('/api/admin/users'), ({ request }) =>
        HttpResponse.json(
          new URL(request.url).searchParams.get('search') ? paged([]) : paged([user()]),
        ),
      ),
      http.post(apiUrl('/api/admin/users/:id/lock'), () => problem(400, 'admin.cannot_lock_admin')),
    )
    const u = userEvent.setup()
    const { router } = renderRoute('/quan-tri/nguoi-dung')
    await u.click(await screen.findByRole('button', { name: 'Khoá tài khoản Trần Gia Bảo' }))
    const dialog = await screen.findByRole('alertdialog')
    await u.click(within(dialog).getByRole('button', { name: 'Khoá' }))
    expect(
      await within(dialog).findByText('Không thể khoá tài khoản quản trị.'),
    ).toBeInTheDocument()
    await u.click(within(dialog).getByRole('button', { name: 'Huỷ' }))

    await u.type(screen.getByLabelText('Tìm theo tên, email'), 'zzz{Enter}')
    expect(await screen.findByText('Không có kết quả khớp bộ lọc')).toBeInTheDocument()
    await u.click(screen.getByRole('button', { name: 'Xoá bộ lọc' }))
    await waitFor(() => expect(router.state.location.search).toBe(''))
    expect(await screen.findByText('Trần Gia Bảo')).toBeInTheDocument()
  })
})
