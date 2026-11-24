import { screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { authResponse, meResponse, studentUser, tutorUser } from '@/test/fixtures/auth'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { authStore, REFRESH_TOKEN_KEY } from './authStore'

function mockMe(user = studentUser) {
  server.use(http.get(apiUrl('/api/users/me'), () => HttpResponse.json(meResponse(user))))
}

async function fillLogin(email = 'minhanh@vidu.vn', password = 'matkhau123') {
  await userEvent.type(await screen.findByLabelText('Email'), email)
  await userEvent.type(screen.getByLabelText('Mật khẩu'), password)
  await userEvent.click(screen.getByRole('button', { name: 'Đăng nhập' }))
}

describe('Đăng nhập', () => {
  it('thành công ⇒ lưu tp.rt và chuyển tới `next`', async () => {
    const auth = authResponse()
    let body: unknown
    server.use(
      http.post(apiUrl('/api/auth/login'), async ({ request }) => {
        body = await request.json()
        return HttpResponse.json(auth)
      }),
    )
    mockMe()
    const { router } = renderRoute('/dang-nhap?next=%2Fhoc-vien%2Flich-hoc%3Ftab%3D2')
    await fillLogin()

    await waitFor(() => expect(router.state.location.pathname).toBe('/hoc-vien/lich-hoc'))
    expect(router.state.location.search).toBe('?tab=2')
    expect(body).toEqual({ email: 'minhanh@vidu.vn', password: 'matkhau123' })
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBe(auth.refreshToken)
    expect(await screen.findByRole('heading', { level: 1, name: 'Lịch học' })).toBeInTheDocument()
  })

  it.each(['//evil.com', 'https://evil.com/x'])(
    '`next` ngoài domain (%s) bị bỏ qua, về trang chủ vai trò',
    async (next) => {
      server.use(http.post(apiUrl('/api/auth/login'), () => HttpResponse.json(authResponse())))
      mockMe()
      const { router } = renderRoute(`/dang-nhap?next=${encodeURIComponent(next)}`)
      await fillLogin()
      await waitFor(() => expect(router.state.location.pathname).toBe('/hoc-vien/lich-hoc'))
    },
  )

  it('sai mật khẩu ⇒ thông điệp auth.invalid_credentials, giữ email đã nhập', async () => {
    server.use(http.post(apiUrl('/api/auth/login'), () => problem(401, 'auth.invalid_credentials')))
    renderRoute('/dang-nhap')
    await fillLogin()
    expect(await screen.findByRole('alert')).toHaveTextContent('Email hoặc mật khẩu không đúng.')
    expect(screen.getByLabelText('Email')).toHaveValue('minhanh@vidu.vn')
  })

  it('email chưa xác nhận ⇒ nút gửi lại email xác nhận', async () => {
    let resentTo: unknown
    server.use(
      http.post(apiUrl('/api/auth/login'), () => problem(403, 'auth.email_not_confirmed')),
      http.post(apiUrl('/api/auth/resend-confirmation'), async ({ request }) => {
        resentTo = await request.json()
        return new HttpResponse(null, { status: 202 })
      }),
    )
    renderRoute('/dang-nhap')
    await fillLogin()
    const alert = await screen.findByRole('alert')
    expect(alert).toHaveTextContent('Email của bạn chưa được xác nhận.')
    await userEvent.click(within(alert).getByRole('button', { name: 'Gửi lại email xác nhận' }))
    expect(await within(alert).findByText(/đã gửi lại email xác nhận/i)).toBeInTheDocument()
    expect(resentTo).toEqual({ email: 'minhanh@vidu.vn' })
  })

  it('validate phía client trước khi gọi API', async () => {
    renderRoute('/dang-nhap')
    await userEvent.click(await screen.findByRole('button', { name: 'Đăng nhập' }))
    expect(await screen.findByText('Vui lòng nhập email.')).toBeInTheDocument()
    expect(screen.getByText('Vui lòng nhập mật khẩu.')).toBeInTheDocument()
    expect(screen.getByLabelText('Email')).toHaveAttribute('aria-invalid', 'true')
  })
})

describe('Đăng ký', () => {
  it('chọn "Tôi muốn dạy" ⇒ gửi role Tutor ⇒ màn "Kiểm tra email"', async () => {
    let body: Record<string, unknown> = {}
    server.use(
      http.post(apiUrl('/api/auth/register'), async ({ request }) => {
        body = (await request.json()) as Record<string, unknown>
        return HttpResponse.json(
          { ...tutorUser, email: body.email, emailConfirmed: false },
          { status: 201 },
        )
      }),
    )
    renderRoute('/dang-ky')
    await userEvent.click(await screen.findByRole('radio', { name: /tôi muốn dạy/i }))
    await userEvent.type(screen.getByLabelText('Họ và tên'), 'Nguyễn Thị Lan')
    await userEvent.type(screen.getByLabelText('Email'), 'lan@vidu.vn')
    await userEvent.type(screen.getByLabelText('Mật khẩu'), 'matkhau123')
    await userEvent.click(screen.getByRole('button', { name: 'Tạo tài khoản' }))

    expect(
      await screen.findByRole('heading', { name: 'Kiểm tra email của bạn' }),
    ).toBeInTheDocument()
    expect(screen.getByText(/lan@vidu\.vn/)).toBeInTheDocument()
    expect(body).toMatchObject({ role: 'Tutor', fullName: 'Nguyễn Thị Lan', email: 'lan@vidu.vn' })
  })

  it('máy chủ tự xác nhận email ⇒ màn "Tài khoản đã sẵn sàng", không bảo kiểm tra email', async () => {
    server.use(
      http.post(apiUrl('/api/auth/register'), async ({ request }) => {
        const body = (await request.json()) as Record<string, unknown>
        return HttpResponse.json(
          { ...tutorUser, email: body.email, emailConfirmed: true },
          { status: 201 },
        )
      }),
    )
    renderRoute('/dang-ky')
    await userEvent.type(await screen.findByLabelText('Họ và tên'), 'Nguyễn Thị Lan')
    await userEvent.type(screen.getByLabelText('Email'), 'lan@vidu.vn')
    await userEvent.type(screen.getByLabelText('Mật khẩu'), 'matkhau123')
    await userEvent.click(screen.getByRole('button', { name: 'Tạo tài khoản' }))

    expect(
      await screen.findByRole('heading', { name: 'Tài khoản đã sẵn sàng' }),
    ).toBeInTheDocument()
    expect(screen.queryByText('Kiểm tra email của bạn')).not.toBeInTheDocument()
    expect(
      within(screen.getByRole('main')).getByRole('link', { name: 'Đăng nhập' }),
    ).toHaveAttribute('href', '/dang-nhap')
  })

  it('form đăng ký có link tới điều khoản và chính sách', async () => {
    renderRoute('/dang-ky')
    await screen.findByLabelText('Họ và tên')
    const hrefs = screen.getAllByRole('link').map((l) => l.getAttribute('href'))
    expect(hrefs).toContain('/terms')
    expect(hrefs).toContain('/privacy')
  })

  it('?vai-tro=gia-su chọn sẵn vai trò gia sư', async () => {
    renderRoute('/dang-ky?vai-tro=gia-su')
    expect(await screen.findByRole('radio', { name: /tôi muốn dạy/i })).toBeChecked()
  })

  it('mật khẩu thiếu chữ số bị chặn; email đã dùng hiện dưới trường email', async () => {
    server.use(http.post(apiUrl('/api/auth/register'), () => problem(409, 'auth.email_taken')))
    renderRoute('/dang-ky')
    await userEvent.type(await screen.findByLabelText('Họ và tên'), 'Lê Minh Anh')
    await userEvent.type(screen.getByLabelText('Email'), 'minhanh@vidu.vn')
    await userEvent.type(screen.getByLabelText('Mật khẩu'), 'matkhaudai')
    await userEvent.click(screen.getByRole('button', { name: 'Tạo tài khoản' }))
    expect(await screen.findByText('Mật khẩu cần có ít nhất một chữ số.')).toBeInTheDocument()

    await userEvent.type(screen.getByLabelText('Mật khẩu'), '1')
    await userEvent.click(screen.getByRole('button', { name: 'Tạo tài khoản' }))
    expect(await screen.findByText('Email này đã được dùng để đăng ký.')).toBeInTheDocument()
    expect(screen.getByLabelText('Email')).toHaveAttribute('aria-invalid', 'true')
  })
})

describe('Xác nhận email', () => {
  const userId = '33333333-3333-4333-8333-333333333333'

  it('hỏi mật khẩu rồi gửi userId + token + password (ADR 0002)', async () => {
    let body: unknown
    server.use(
      http.post(apiUrl('/api/auth/confirm-email'), async ({ request }) => {
        body = await request.json()
        return new HttpResponse(null, { status: 204 })
      }),
    )
    renderRoute(`/confirm-email?userId=${userId}&token=abc%2B123`)
    await userEvent.type(await screen.findByLabelText('Mật khẩu'), 'matkhau123')
    await userEvent.click(screen.getByRole('button', { name: 'Xác nhận email' }))
    expect(
      await screen.findByRole('heading', { name: 'Email đã được xác nhận' }),
    ).toBeInTheDocument()
    expect(body).toEqual({ userId, token: 'abc+123', password: 'matkhau123' })
  })

  it('link thiếu tham số ⇒ báo liên kết không hợp lệ', async () => {
    renderRoute('/confirm-email?token=abc')
    expect(
      await screen.findByRole('heading', { name: 'Liên kết không hợp lệ' }),
    ).toBeInTheDocument()
  })
})

describe('Quên / đặt lại mật khẩu', () => {
  it('quên mật khẩu ⇒ thông báo đã gửi (không lộ email có tồn tại)', async () => {
    server.use(
      http.post(apiUrl('/api/auth/forgot-password'), () => new HttpResponse(null, { status: 202 })),
    )
    renderRoute('/quen-mat-khau')
    await userEvent.type(await screen.findByLabelText('Email'), 'ai@vidu.vn')
    await userEvent.click(screen.getByRole('button', { name: 'Gửi liên kết' }))
    expect(await screen.findByRole('heading', { name: 'Đã gửi hướng dẫn' })).toBeInTheDocument()
  })

  it('đặt lại: hai mật khẩu phải khớp', async () => {
    renderRoute('/reset-password?userId=33333333-3333-4333-8333-333333333333&token=t')
    await userEvent.type(await screen.findByLabelText('Mật khẩu mới'), 'matkhau123')
    await userEvent.type(screen.getByLabelText('Nhập lại mật khẩu'), 'matkhau124')
    await userEvent.click(screen.getByRole('button', { name: 'Đặt lại mật khẩu' }))
    expect(await screen.findByText('Hai mật khẩu chưa khớp.')).toBeInTheDocument()
  })
})

describe('Bảo vệ route', () => {
  it('chưa đăng nhập ⇒ /dang-nhap?next=<đường dẫn>', async () => {
    const { router } = renderRoute('/hoc-vien/lich-hoc?tab=2')
    await screen.findByRole('heading', { level: 1, name: 'Đăng nhập' })
    expect(router.state.location.pathname).toBe('/dang-nhap')
    expect(new URLSearchParams(router.state.location.search).get('next')).toBe(
      '/hoc-vien/lich-hoc?tab=2',
    )
  })

  it('có tp.rt lúc khởi động ⇒ refresh rồi vào thẳng trang bảo vệ', async () => {
    localStorage.setItem(REFRESH_TOKEN_KEY, 'refresh-cu')
    server.use(http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse())))
    mockMe()
    renderRoute('/hoc-vien/lich-hoc')
    expect(await screen.findByRole('heading', { level: 1, name: 'Lịch học' })).toBeInTheDocument()
  })

  it('sai vai trò ⇒ trang 403', async () => {
    authStore.setSession(authResponse(studentUser))
    mockMe()
    renderRoute('/quan-tri')
    expect(
      await screen.findByRole('heading', { name: 'Bạn không có quyền xem trang này' }),
    ).toBeInTheDocument()
  })

  it('người có 2 vai trò vào trang gia sư ⇒ tự đổi vai trò, menu gia sư', async () => {
    const both = { ...tutorUser, roles: ['Student', 'Tutor'] }
    localStorage.setItem('tp.role', 'Student')
    authStore.setSession(authResponse(both))
    mockMe(both)
    server.use(
      http.get(apiUrl('/api/bookings'), () =>
        HttpResponse.json({ items: [], page: 1, pageSize: 5, totalCount: 0 }),
      ),
      http.get(apiUrl('/api/wallet'), () =>
        HttpResponse.json({ available: 0, escrow: 0, withdrawalHold: 0 }),
      ),
      http.get(apiUrl('/api/tutors/me/profile'), () => problem(404, 'tutor.profile_not_found')),
    )
    renderRoute('/gia-su-cua-toi')
    expect(await screen.findByRole('heading', { level: 1, name: /^Chào thầy/ })).toBeInTheDocument()
    expect(screen.getAllByRole('link', { name: 'Lịch dạy' }).length).toBeGreaterThan(0)
    await waitFor(() => expect(authStore.getState().activeRole).toBe('Tutor'))
    expect(localStorage.getItem('tp.role')).toBe('Tutor')
  })
})

describe('Đăng xuất', () => {
  it('gọi /logout, xoá tp.rt và cache, về trang chủ', async () => {
    const auth = authResponse(studentUser)
    authStore.setSession(auth)
    mockMe()
    let loggedOut: unknown
    server.use(
      http.post(apiUrl('/api/auth/logout'), async ({ request }) => {
        loggedOut = await request.json()
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const { router, queryClient } = renderRoute('/hoc-vien/lich-hoc')
    await screen.findByRole('heading', { level: 1, name: 'Lịch học' })
    await waitFor(() => expect(queryClient.getQueryData(['me'])).toBeTruthy())

    const menus = screen.getAllByRole('button', { name: /^Tài khoản/ })
    await userEvent.click(menus[0]!)
    await userEvent.click(await screen.findByRole('menuitem', { name: 'Đăng xuất' }))

    await waitFor(() => expect(router.state.location.pathname).toBe('/'))
    expect(loggedOut).toEqual({ refreshToken: auth.refreshToken })
    expect(localStorage.getItem(REFRESH_TOKEN_KEY)).toBeNull()
    expect(queryClient.getQueryData(['me'])).toBeUndefined()
    expect(authStore.getState().status).toBe('anonymous')
  })
})
