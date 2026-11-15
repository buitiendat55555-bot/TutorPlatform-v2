import { fireEvent, render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { http, HttpResponse } from 'msw'
import { describe, expect, it } from 'vitest'

import { API_BASE_URL } from '@/api/client'
import { AppProviders } from '@/app/providers'
import { createQueryClient } from '@/app/queryClient'
import { Avatar } from '@/components/Avatar'
import { classifyAvatarUrl } from '@/components/avatarSource'
import { authStore } from '@/features/auth'
import { authResponse, meResponse, studentUser } from '@/test/fixtures/auth'
import { apiUrl, problem, server } from '@/test/msw'
import { renderRoute } from '@/test/render'

import { validateAvatarFile } from './queries'

const AVATAR = `/api/users/${studentUser.id}/avatar?v=abc`

function signIn(avatarUrl: string | null = null) {
  authStore.setSession(authResponse(studentUser))
  let current = avatarUrl
  server.use(
    http.get(apiUrl('/api/users/me'), () =>
      HttpResponse.json({ ...meResponse(studentUser), avatarUrl: current }),
    ),
    http.post(apiUrl('/api/auth/refresh'), () => HttpResponse.json(authResponse(studentUser))),
    http.get(apiUrl(`/api/users/${studentUser.id}/avatar`), () =>
      HttpResponse.arrayBuffer(new Uint8Array([137, 80, 78, 71]).buffer, {
        headers: { 'Content-Type': 'image/png' },
      }),
    ),
  )
  return { set: (v: string | null) => (current = v) }
}

const file = (name: string, type: string, size = 1024) =>
  new File([new Uint8Array(size)], name, { type })

function pick(f: File) {
  const input = document.querySelector('input[type="file"]') as HTMLInputElement
  fireEvent.change(input, { target: { files: [f] } })
}

describe('classifyAvatarUrl', () => {
  it('ảnh gia sư công khai ⇒ URL tuyệt đối tới API; ảnh tài khoản ⇒ tải qua client có token', () => {
    expect(classifyAvatarUrl('/api/tutors/t1/avatar?v=1')).toEqual({
      kind: 'public',
      url: `${API_BASE_URL}/api/tutors/t1/avatar?v=1`,
    })
    expect(classifyAvatarUrl(AVATAR)).toEqual({ kind: 'private', path: AVATAR })
  })

  it('null, rỗng, giao thức lạ, //host ⇒ không dùng', () => {
    expect(classifyAvatarUrl(null).kind).toBe('none')
    expect(classifyAvatarUrl('  ').kind).toBe('none')
    expect(classifyAvatarUrl('javascript:alert(1)').kind).toBe('none')
    expect(classifyAvatarUrl('//evil.example/a.png').kind).toBe('none')
    expect(classifyAvatarUrl('https://cdn.example/a.png').kind).toBe('public')
  })
})

describe('validateAvatarFile', () => {
  it('chỉ nhận PNG/JPEG/WebP ≤ 2 MB', () => {
    expect(validateAvatarFile(file('a.png', 'image/png'))).toBeNull()
    expect(validateAvatarFile(file('a.webp', 'image/webp'))).toBeNull()
    expect(validateAvatarFile(file('a.gif', 'image/gif'))).toMatch(/PNG, JPEG hoặc WebP/)
    expect(validateAvatarFile(file('a.svg', 'image/svg+xml'))).toMatch(/PNG, JPEG hoặc WebP/)
    expect(validateAvatarFile(file('a.jpg', 'image/jpeg', 2 * 1024 * 1024 + 1))).toMatch(/2 MB/)
  })
})

describe('Avatar', () => {
  const renderAvatar = (src: string | null) =>
    render(
      <AppProviders queryClient={createQueryClient()}>
        <Avatar id="t1" src={src} name="Cô Lan" />
      </AppProviders>,
    )

  it('có avatarUrl công khai ⇒ <img> trỏ tới API, lỗi tải ⇒ rơi về hình vẽ', () => {
    renderAvatar('/api/tutors/t1/avatar?v=1')
    const img = screen.getByRole('img', { name: 'Cô Lan' })
    expect(img.tagName).toBe('IMG')
    expect(img).toHaveAttribute('src', `${API_BASE_URL}/api/tutors/t1/avatar?v=1`)
    fireEvent.error(img)
    const drawn = screen.getByRole('img', { name: 'Cô Lan' })
    expect(drawn.tagName).toBe('SPAN')
    expect(drawn.querySelector('svg')).not.toBeNull()
  })

  it('null ⇒ hình vẽ tay, không <img>', () => {
    renderAvatar(null)
    expect(screen.getByRole('img', { name: 'Cô Lan' }).tagName).toBe('SPAN')
  })
})

describe('AccountPage /tai-khoan', () => {
  it('chưa có ảnh ⇒ hình vẽ + "Chọn ảnh"; tải ảnh hợp lệ ⇒ PUT multipart, hiện ảnh mới', async () => {
    const me = signIn(null)
    let uploaded: string | null = null
    server.use(
      http.put(apiUrl('/api/users/me/avatar'), async ({ request }) => {
        uploaded = request.headers.get('content-type')
        me.set(AVATAR)
        return HttpResponse.json({ avatarUrl: AVATAR })
      }),
    )
    renderRoute('/tai-khoan')
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Tài khoản của tôi' }),
    ).toBeVisible()
    expect(await screen.findByText(/Bạn chưa có ảnh/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Gỡ ảnh' })).not.toBeInTheDocument()

    pick(file('me.png', 'image/png'))
    expect(await screen.findByText('Đã cập nhật ảnh đại diện.')).toBeInTheDocument()
    expect(uploaded).toMatch(/^multipart\/form-data; boundary=/)
    await waitFor(() =>
      expect(screen.getByRole('img', { name: 'Ảnh đại diện hiện tại: Lê Minh Anh' }).tagName).toBe(
        'IMG',
      ),
    )
    expect(screen.getByRole('button', { name: 'Đổi ảnh' })).toBeInTheDocument()
  })

  it('sai loại hoặc quá 2 MB ⇒ báo lỗi ngay, không gọi API', async () => {
    signIn(null)
    let calls = 0
    server.use(
      http.put(apiUrl('/api/users/me/avatar'), () => {
        calls += 1
        return HttpResponse.json({ avatarUrl: AVATAR })
      }),
    )
    renderRoute('/tai-khoan')
    await screen.findByRole('button', { name: 'Chọn ảnh' })
    pick(file('a.gif', 'image/gif'))
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Ảnh đại diện chỉ nhận PNG, JPEG hoặc WebP.',
    )
    pick(file('big.jpg', 'image/jpeg', 3 * 1024 * 1024))
    expect(await screen.findByRole('alert')).toHaveTextContent(/vượt quá giới hạn 2 MB/)
    expect(calls).toBe(0)
  })

  it('ProblemDetails từ API ⇒ thông điệp tiếng Việt (mã lỗi và 413)', async () => {
    signIn(null)
    let status = 400
    server.use(
      http.put(apiUrl('/api/users/me/avatar'), () =>
        status === 400 ? problem(400, 'avatar.invalid_type') : problem(413),
      ),
    )
    renderRoute('/tai-khoan')
    await screen.findByRole('button', { name: 'Chọn ảnh' })
    pick(file('fake.png', 'image/png'))
    expect(await screen.findByRole('alert')).toHaveTextContent(
      'Ảnh đại diện chỉ nhận PNG, JPEG hoặc WebP.',
    )
    status = 413
    pick(file('fake.png', 'image/png'))
    await waitFor(() =>
      expect(screen.getByRole('alert')).toHaveTextContent('Ảnh đại diện tối đa 2 MB.'),
    )
  })

  it('gỡ ảnh ⇒ hỏi xác nhận, DELETE, quay về hình vẽ', async () => {
    const me = signIn(AVATAR)
    let deleted = false
    server.use(
      http.delete(apiUrl('/api/users/me/avatar'), () => {
        deleted = true
        me.set(null)
        return new HttpResponse(null, { status: 204 })
      }),
    )
    const user = userEvent.setup()
    renderRoute('/tai-khoan')
    await user.click(await screen.findByRole('button', { name: 'Gỡ ảnh' }))
    const dialog = await screen.findByRole('alertdialog', { name: 'Gỡ ảnh đại diện?' })
    await user.click(within(dialog).getByRole('button', { name: 'Gỡ ảnh' }))
    expect(await screen.findByText('Đã gỡ ảnh đại diện.')).toBeInTheDocument()
    expect(deleted).toBe(true)
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Chọn ảnh' })).toBeInTheDocument(),
    )
  })
})
