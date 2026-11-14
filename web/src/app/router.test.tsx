import { screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'

import { AppShell } from '@/app/layouts/AppShell'
import { PublicLayout } from '@/app/layouts/PublicLayout'
import { RouteError } from '@/app/RouteError'
import { renderRoute } from '@/test/render'

function Boom(): never {
  throw new Error('render lỗi')
}

describe('router', () => {
  it('đường dẫn lạ ⇒ trang 404 trong khung công khai', async () => {
    renderRoute('/khong-ton-tai')
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Không tìm thấy trang' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Về trang chủ' })).toHaveAttribute('href', '/')
    // header vẫn còn
    expect(screen.getAllByRole('navigation', { name: 'Điều hướng chính' }).length).toBeGreaterThan(
      0,
    )
  })

  it('lỗi render ⇒ ErrorBoundary hiện thông điệp chung, không lộ chi tiết lỗi', async () => {
    vi.spyOn(console, 'error').mockImplementation(() => {})
    renderRoute('/boom', {
      routes: [
        {
          Component: PublicLayout,
          children: [{ ErrorBoundary: RouteError, children: [{ path: '/boom', Component: Boom }] }],
        },
      ],
    })
    expect(
      await screen.findByRole('heading', { name: 'Trang gặp sự cố khi hiển thị' }),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Tải lại trang' })).toBeInTheDocument()
    expect(document.body.textContent).not.toContain('render lỗi')
  })

  it('/_design có ở môi trường DEV', async () => {
    renderRoute('/_design')
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Hệ thống thiết kế' }),
    ).toBeInTheDocument()
  })
})

describe('AppShell', () => {
  function renderShell(role: 'Student' | 'Tutor' | 'Admin') {
    return renderRoute('/hoc-vien/lich-hoc', {
      routes: [
        {
          element: <AppShell role={role} />,
          children: [{ path: '*', element: <p>nội dung trang</p> }],
        },
      ],
    })
  }

  it('sidebar hiện menu theo vai trò Học viên, mục hiện tại có aria-current', async () => {
    renderShell('Student')
    const sidebar = (await screen.findAllByRole('navigation', { name: 'Menu ứng dụng' }))[0]!
    expect(within(sidebar).getByRole('link', { name: 'Lịch học' })).toHaveAttribute(
      'aria-current',
      'page',
    )
    expect(within(sidebar).getByRole('link', { name: 'Ví' })).toBeInTheDocument()
    expect(within(sidebar).queryByRole('link', { name: 'Duyệt gia sư' })).not.toBeInTheDocument()
  })

  it('dưới 768px: nút ☰ mở Sheet chứa menu; thanh dưới có 4 mục + Thêm', async () => {
    renderShell('Student')
    const bottom = await screen.findByRole('navigation', { name: 'Điều hướng nhanh' })
    expect(within(bottom).getAllByRole('link')).toHaveLength(4)

    await userEvent.click(screen.getByRole('button', { name: 'Mở menu' }))
    const sheet = await screen.findByRole('dialog')
    expect(within(sheet).getByRole('link', { name: 'Thông báo' })).toBeInTheDocument()
    await userEvent.click(within(sheet).getByRole('link', { name: 'Ví' }))
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  })

  it('Gia sư: thanh dưới dùng nhãn ngắn "Ví" để không bị cắt ở màn hẹp', async () => {
    renderShell('Tutor')
    const bottom = await screen.findByRole('navigation', { name: 'Điều hướng nhanh' })
    expect(within(bottom).getByRole('link', { name: 'Ví' })).toHaveAttribute('href', '/vi')
    expect(within(bottom).queryByRole('link', { name: 'Ví & rút tiền' })).not.toBeInTheDocument()
  })

  it('Admin có menu quản trị và không có thanh dưới', async () => {
    renderShell('Admin')
    const sidebar = (await screen.findAllByRole('navigation', { name: 'Menu ứng dụng' }))[0]!
    expect(within(sidebar).getByRole('link', { name: 'Tài chính' })).toBeInTheDocument()
    expect(screen.queryByRole('navigation', { name: 'Điều hướng nhanh' })).not.toBeInTheDocument()
  })
})
